// SPDX-License-Identifier: MIT

using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Shared._Wormix.Economy;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using System.Threading.Tasks;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Log;

namespace Content.Server._Wormix.Economy;

public sealed class EdisSystem : EntitySystem
{
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly ISharedPlayerManager _player = default!;
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly ILogManager _log = default!;

    private ISawmill _sawmill = default!;

    private readonly Dictionary<NetUserId, int> _balances = new();

    public override void Initialize()
    {
        base.Initialize();

        _sawmill = _log.GetSawmill("edis");
        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawned);
        SubscribeLocalEvent<PlayerJoinedLobbyEvent>(OnPlayerJoinedLobby);
    }

    private void OnPlayerSpawned(PlayerSpawnCompleteEvent ev)
    {
        var wallet = EntityManager.EnsureComponent<EdisWalletComponent>(ev.Mob);
        // Load even when the wallet already exists, otherwise a respawned body keeps Balance = 0.
        LoadBalance(ev.Player.UserId, ev.Mob, wallet);
    }

    private void OnPlayerJoinedLobby(PlayerJoinedLobbyEvent ev)
    {
        if (!_balances.ContainsKey(ev.PlayerSession.UserId))
            LoadBalance(ev.PlayerSession.UserId);
    }

    private async void LoadBalance(NetUserId userId, EntityUid? mob = null, EdisWalletComponent? wallet = null)
    {
        try
        {
            if (!_balances.TryGetValue(userId, out var balance))
            {
                var dbBalance = await _db.GetEdisBalanceAsync(userId);
                // A claim may have landed while awaiting; don't clobber it with the older DB value.
                if (!_balances.TryGetValue(userId, out balance))
                    balance = _balances[userId] = dbBalance;
            }

            if (wallet != null && EntityManager.EntityExists(mob) && EntityManager.GetComponent<EdisWalletComponent>(mob!.Value) == wallet)
            {
                wallet.Balance = balance;
                Dirty(mob.Value, wallet);
            }

            NotifyBalanceChanged(userId, balance);
        }
        catch (Exception e)
        {
            _sawmill.Log(LogLevel.Error, e, $"Failed to load Edis balance for {userId}");
        }
    }

    private void NotifyBalanceChanged(NetUserId userId, int balance)
    {
        RaiseLocalEvent(new EdisBalanceChangedEvent(userId, balance));

        // Push to the client too: the wallet component only exists on the spawned mob,
        // so lobby UI would otherwise never learn the balance.
        if (_player.TryGetSessionById(userId, out var session))
            RaiseNetworkEvent(new EdisBalanceStateEvent(balance), session.Channel);
    }

    public int GetBalance(NetUserId userId)
    {
        return _balances.GetValueOrDefault(userId, 0);
    }

    /// <summary>
    /// False while the balance is still being loaded from the DB (cache miss);
    /// protects external callers from computing off a fake zero.
    /// </summary>
    public bool TryGetBalance(NetUserId userId, out int balance)
    {
        return _balances.TryGetValue(userId, out balance);
    }

    public bool TryClaimSalary(EntityUid player, int salary, int bonusPercent, out int paid, out bool alreadyClaimed)
    {
        paid = 0;
        alreadyClaimed = false;
        if (!_player.TryGetSessionByEntity(player, out var session))
            return false;

        var userId = session.UserId;
        var wallet = EntityManager.EnsureComponent<EdisWalletComponent>(player);

        if (!_mind.TryGetMind(player, out var mindId, out _))
            return false;

        if (HasComp<EdisSalaryClaimedComponent>(mindId))
        {
            alreadyClaimed = true;
            return false;
        }

        // Salary + bonus from it
        paid = ProjectSalary(salary, bonusPercent);

        var balance = GetBalance(userId) + paid; // base on the authoritative cache, not the wallet: load may not have landed yet
        wallet.Balance = balance;
        Dirty(player, wallet);
        _balances[userId] = balance;
        _ = SetDbBalanceLogged(userId, balance); // fire-and-forget: claim is rare, write path must not block the interaction handler
        NotifyBalanceChanged(userId, balance);

        AddComp<EdisSalaryClaimedComponent>(mindId);
        return true;
    }

    /// <summary>
    /// Atomically spends Edis from the player's balance. Returns false when the
    /// balance is insufficient; then nothing is deducted.
    /// </summary>
    public bool TrySpend(NetUserId userId, int amount)
    {
        if (amount <= 0)
            return false;

        var balance = GetBalance(userId);
        if (balance < amount)
            return false;

        balance -= amount;
        _balances[userId] = balance;
        _ = SetDbBalanceLogged(userId, balance);
        UpdateWallet(userId, balance);
        NotifyBalanceChanged(userId, balance);
        return true;
    }

    /// <summary>
    /// Sets the player's Edis balance to an exact value and persists it (host commands).
    /// </summary>
    public void SetBalance(NetUserId userId, int balance)
    {
        _balances[userId] = balance;
        _ = SetDbBalanceLogged(userId, balance);
        UpdateWallet(userId, balance);
        NotifyBalanceChanged(userId, balance);
    }

    private void UpdateWallet(NetUserId userId, int balance)
    {
        // Mirror TryClaimSalary: a stale wallet would be replayed to the client on PVS re-entry.
        if (_player.TryGetSessionById(userId, out var session) &&
            session.AttachedEntity is { } mob &&
            EntityManager.TryGetComponent(mob, out EdisWalletComponent? wallet))
        {
            wallet.Balance = balance;
            Dirty(mob, wallet);
        }
    }

    private async Task SetDbBalanceLogged(NetUserId userId, int balance)
    {
        try
        {
            await _db.SetEdisBalanceAsync(userId, balance);
        }
        catch (Exception e)
        {
            _sawmill.Log(LogLevel.Error, e, $"Failed to persist Edis balance for {userId}, retrying once");
            try
            {
                await _db.SetEdisBalanceAsync(userId, balance);
            }
            catch (Exception e2)
            {
                // The in-memory cache stays authoritative for this server process; a failed write loses this balance on restart.
                _sawmill.Log(LogLevel.Error, e2, $"Retry failed to persist Edis balance for {userId}");
            }
        }
    }

    public int ProjectSalary(int salary, int bonusPercent)
    {
        return salary + salary * bonusPercent / 100;
    }
}
