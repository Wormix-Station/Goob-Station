// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.Players.PlayTimeTracking;
using Content.Server.Preferences.Managers;
using Content.Server._RMC14.LinkAccount;
using Content.Server._Wormix.Economy;
using Content.Shared._Wormix.OocColor;
using Content.Shared.GameTicking;
using Content.Shared.Players.PlayTimeTracking;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.OocColor;

/// <summary>
/// Evaluates OOC color reward unlock conditions and stores the player's selection.
/// Unlocks are computed on the fly from playtime / admin rank / nickname lists —
/// nothing about rewards is persisted.
/// </summary>
public sealed class OocColorSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IServerPreferencesManager _prefs = default!;
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly ISharedPlaytimeManager _playtime = default!;
    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly PlayTimeTrackingManager _playtimeManager = default!;
    [Dependency] private readonly LinkAccountManager _linkAccount = default!;
    [Dependency] private readonly EdisSystem _edis = default!;
    [Dependency] private readonly GameTicker _gameTicker = default!;
    [Dependency] private readonly ISharedPlayerManager _playerManager = default!;

    private sealed record RentState(string RewardId, double RemainingSeconds);

    private readonly Dictionary<NetUserId, RentState> _rents = new();

    private double _flushTimer;
    private const double FlushIntervalSeconds = 30;

    public override void Initialize()
    {
        SubscribeNetworkEvent<OocColorsRequestEvent>(OnRequest);
        SubscribeNetworkEvent<OocColorSelectEvent>(OnSelect);
        SubscribeNetworkEvent<OocColorRentEvent>(OnRent);
        _playtimeManager.SessionPlayTimeUpdated += OnSessionPlayTimeUpdated;
        _playerManager.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    public override void Shutdown()
    {
        _playtimeManager.SessionPlayTimeUpdated -= OnSessionPlayTimeUpdated;
        _playerManager.PlayerStatusChanged -= OnPlayerStatusChanged;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        // Rent time only burns while a round is actually running.
        if (_rents.Count == 0 || _gameTicker.RunLevel != GameRunLevel.InRound)
            return;

        _flushTimer += frameTime;
        var flush = _flushTimer >= FlushIntervalSeconds;
        if (flush)
            _flushTimer = 0;

        List<(NetUserId, RentState)>? expired = null;
        foreach (var (userId, lease) in _rents)
        {
            var rent = lease with { RemainingSeconds = lease.RemainingSeconds - frameTime };
            _rents[userId] = rent; // value replacement of an existing key is safe during enumeration

            if (rent.RemainingSeconds <= 0)
            {
                expired ??= [];
                expired.Add((userId, rent));
                continue;
            }

            if (flush)
                _ = FlushRentAsync(userId, rent);
        }

        if (expired == null)
            return;

        foreach (var (userId, _) in expired)
        {
            if (_playerManager.TryGetSessionById(userId, out var session))
                _ = ExpireRentAsync(session, userId);
            else
            {
                // Nobody to notify — just drop the lease and clear the DB row.
                _rents.Remove(userId);
                _ = ClearRentDbAsync(userId);
            }
        }
    }

    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs e)
    {
        // Persist the remaining time on disconnect so the lease survives relogs,
        // and stop ticking it — rent only burns while the player is online.
        if (e.NewStatus != SessionStatus.Disconnected
            || !_rents.Remove(e.Session.UserId, out var rent))
            return;

        _ = FlushRentAsync(e.Session.UserId, rent);
    }

    private async void OnSessionPlayTimeUpdated(ICommonSession session)
    {
        // Fires right after the player's trackers load from the DB on connect,
        // and on every later refresh — the reliable moment to re-check unlocks.
        await LoadRentAsync(session); // restores an in-progress rent from the DB, or clears it if it expired while offline
        Validate(session);
    }

    private async Task LoadRentAsync(ICommonSession session)
    {
        var userId = session.UserId;
        if (_rents.ContainsKey(userId))
            return;

        try
        {
            if (await _db.GetOocColorRentAsync(userId) is not { } rent)
                return;

            // OnRent may have replaced the lease while we were awaiting the DB.
            if (_rents.ContainsKey(userId))
                return;

            if (rent.RemainingSeconds <= 0)
            {
                await ClearRentDbAsync(userId);
                return;
            }

            _rents[userId] = new RentState(rent.RewardId, rent.RemainingSeconds);
        }
        catch (Exception)
        {
            // DB failure: skipping the load just means no lease this session; nothing else breaks.
        }
    }

    /// <summary>
    /// Revokes the selected OOC color if the player no longer meets the reward's
    /// unlock conditions (e.g. admin rank or special nickname was removed).
    /// </summary>
    private async void Validate(ICommonSession session)
    {
        if (!_prefs.TryGetCachedPreferences(session.UserId, out var prefs)
            || prefs.OocColor is not { } color)
            return;

        var hex = color.ToHex();
        OocColorRewardPrototype? reward = null;
        foreach (var proto in _proto.EnumeratePrototypes<OocColorRewardPrototype>())
        {
            // shortcut: rewards are matched by color hex, first match wins —
            // split identical colors into distinct rewards if that ever matters.
            if (string.Equals(proto.Color.ToHex(), hex, StringComparison.OrdinalIgnoreCase))
            {
                reward = proto;
                break;
            }
        }

        // Color not tied to a known reward (set by sponsors etc.) — leave it alone.
        if (reward == null || IsUnlocked(reward, session))
            return;

        prefs.OocColor = null;
        await _db.SaveOocColorAsync(session.UserId, null);
        RaiseNetworkEvent(BuildResponse(session), session.Channel);
    }

    private void OnRequest(OocColorsRequestEvent msg, EntitySessionEventArgs args)
    {
        RaiseNetworkEvent(BuildResponse(args.SenderSession), args.SenderSession.Channel);
    }

    private async void OnSelect(OocColorSelectEvent msg, EntitySessionEventArgs args)
    {
        await SelectAsync(args.SenderSession, msg.RewardId, msg.Sequence);
    }

    private async void OnRent(OocColorRentEvent msg, EntitySessionEventArgs args)
    {
        var session = args.SenderSession;
        if (!_proto.TryIndex<OocColorRewardPrototype>(msg.RewardId, out var reward)
            || reward.Price <= 0
            || reward.RentDuration is not { } duration)
            return;

        // Charge first: a failed charge means nothing changes client-side except the balance.
        if (!_edis.TrySpend(session.UserId, reward.Price))
            return;

        _rents[session.UserId] = new RentState(reward.ID, duration.TotalSeconds);
        await _db.SaveOocColorRentAsync(session.UserId, reward.ID, duration.TotalSeconds);

        if (_prefs.TryGetCachedPreferences(session.UserId, out var prefs))
        {
            prefs.OocColor = reward.Color;
            await _db.SaveOocColorAsync(session.UserId, reward.Color);
        }

        var response = BuildResponse(session);
        response.Sequence = msg.Sequence;
        RaiseNetworkEvent(response, session.Channel);
    }

    /// <summary>
    /// Validates and stores the player's OOC color selection. An empty reward id clears it.
    /// </summary>
    public async Task SelectAsync(ICommonSession session, string rewardId, int sequence = 0)
    {
        if (!_prefs.TryGetCachedPreferences(session.UserId, out var prefs))
            return;

        // Empty id = clear the color.
        Color? color = null;
        if (!string.IsNullOrWhiteSpace(rewardId))
        {
            if (!_proto.TryIndex<OocColorRewardPrototype>(rewardId, out var reward))
                return;

            // Rentable rewards are never free-selectable — they need an active lease.
            if (reward.Price > 0
                && (!_rents.TryGetValue(session.UserId, out var activeRent) || activeRent.RewardId != reward.ID))
                return;

            if (!IsUnlocked(reward, session))
                return;

            color = reward.Color;
        }

        // Mutating the cached object keeps every consumer (chat, ghost spawn) in sync.
        prefs.OocColor = color;
        await _db.SaveOocColorAsync(session.UserId, color);

        var response = BuildResponse(session);
        response.Sequence = sequence;
        RaiseNetworkEvent(response, session.Channel);
    }

    private async Task FlushRentAsync(NetUserId userId, RentState rent)
    {
        try
        {
            await _db.SaveOocColorRentAsync(userId, rent.RewardId, rent.RemainingSeconds);
        }
        catch (Exception)
        {
            // DB failure: the next flush retries with fresher data.
        }
    }

    /// <summary>
    /// Ends an expired lease: drops it, clears the DB row, and resets the rented
    /// color — but only if the player has not switched to something else meanwhile.
    /// </summary>
    private async Task ExpireRentAsync(ICommonSession session, NetUserId userId)
    {
        if (!_rents.Remove(userId, out var rent))
            return;

        try
        {
            await ClearRentDbAsync(userId);

            if (_prefs.TryGetCachedPreferences(userId, out var prefs)
                && _proto.TryIndex<OocColorRewardPrototype>(rent.RewardId, out var reward)
                && string.Equals(prefs.OocColor?.ToHex(), reward.Color.ToHex(), StringComparison.OrdinalIgnoreCase))
            {
                prefs.OocColor = null;
                await _db.SaveOocColorAsync(userId, null);
            }
        }
        catch (Exception)
        {
            // DB failure: a stale rent row is harmless — the connect-time check clears expired rents.
        }

        RaiseNetworkEvent(BuildResponse(session), session.Channel);
    }

    private async Task ClearRentDbAsync(NetUserId userId)
    {
        try
        {
            await _db.SaveOocColorRentAsync(userId, null, null);
        }
        catch (Exception)
        {
            // DB failure: the connect-time check will still clean up a stale row later.
        }
    }

    private OocColorsResponseEvent BuildResponse(ICommonSession session)
    {
        var ev = new OocColorsResponseEvent();
        var ctx = BuildContext(session);
        _prefs.TryGetCachedPreferences(session.UserId, out var prefs);

        foreach (var reward in _proto.EnumeratePrototypes<OocColorRewardPrototype>())
        {
            var conditions = reward.Conditions
                .Select(c => c.GetStatus(EntityManager, _proto, ctx))
                .Select(s => new OocColorConditionInfo(s.Met, s.Text))
                .ToList();

            ev.Rewards.Add(new OocColorRewardInfo(
                reward.ID,
                reward.Name,
                reward.Color.ToHex(),
                conditions.All(c => c.Met),
                conditions,
                reward.Price,
                reward.RentDuration?.TotalMinutes));
        }

        ev.SelectedColor = prefs?.OocColor?.ToHex();
        ev.Balance = _edis.GetBalance(session.UserId);
        if (_rents.TryGetValue(session.UserId, out var rentState))
        {
            ev.RentedRewardId = rentState.RewardId;
            ev.RentRemainingMinutes = Math.Max(0, rentState.RemainingSeconds) / 60;
        }

        return ev;
    }

    private bool IsUnlocked(OocColorRewardPrototype reward, ICommonSession session)
    {
        var ctx = BuildContext(session);
        return reward.Conditions.All(c => c.GetStatus(EntityManager, _proto, ctx).Met);
    }

    private OocColorConditionContext BuildContext(ICommonSession session)
    {
        return new OocColorConditionContext(
            _playtime.GetPlayTimes(session),
            session.Name,
            _admin.GetAdminData(session)?.Title,
            _linkAccount.GetPatron(session.UserId)?.Linked ?? false);
    }
}
