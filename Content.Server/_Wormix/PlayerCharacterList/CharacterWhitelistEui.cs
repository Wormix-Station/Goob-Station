using Content.Server.Administration;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Server.EUI;
using System.Threading.Tasks;
using Content.Server._Wormix.Players;
using Content.Shared._Wormix;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Administration;
using Content.Shared.Eui;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.PlayerCharacterList;

public sealed class CharacterWhitelistEui : BaseEui
{
    [Dependency] private readonly IAdminManager _admins = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly JobCharacterWhitelistManager _manager = default!;

    public CharacterWhitelistEui(SharedCharacter character)
    {
        IoCManager.InjectDependencies(this);

        Character = character;
    }

    private SharedCharacter Character { get; }

    private int CharacterId => Character.Id ?? 0;

    public override EuiStateBase GetNewState()
    {
        var restrictions = new List<(string, bool)>();

        foreach (var role in _manager.GetAllCharacterRestrictions(CharacterId))
        {
            restrictions.Add((role.job, role.isRestricted));
        }

        return new CharacterRoleWhitelistEuiState(Character, restrictions);
    }

    public override void Opened()
    {
        base.Opened();
        StateDirty();
        _admins.OnPermsChanged += OnPermsChanged;
    }

    public override void Closed()
    {
        base.Closed();
        _admins.OnPermsChanged -= OnPermsChanged;
    }

    private void OnPermsChanged(AdminPermsChangedEventArgs args)
    {
        if (args.Player != Player)
        {
            return;
        }

        StateDirty();
    }

    public override void HandleMessage(EuiMessageBase msg)
    {
        base.HandleMessage(msg);

        if (!_admins.HasAdminFlag(Player, AdminFlags.Ban))
            return;

        if (msg is not SetCharacterJobWhitelistMessage message)
            return;

        if (!_prototypes.TryIndex(new ProtoId<JobPrototype>(message.Job), out var job))
            return;

        _ = ApplyWhitelist(job, message.IsRestricted);
    }

    private async Task ApplyWhitelist(JobPrototype job, bool? isRestricted)
    {
        if (!await _manager.TrySetCharacterWhitelist(CharacterId, job.ID, isRestricted))
            return;

        StateDirty();
    }
}
