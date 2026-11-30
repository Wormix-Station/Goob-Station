using System.Threading;
using System.Threading.Tasks;
using System.Linq;
using Content.Server.Administration;
using Content.Server._Wormix.Players;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Server.EUI;
using Content.Server._Wormix.Players;
using Content.Shared._Wormix;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Administration;
using Content.Shared.Eui;
using Robust.Shared.Network;

namespace Content.Server._Wormix.PlayerCharacterList;

public sealed class PlayerCharacterListEui : BaseEui
{
    [Dependency] private readonly ILogManager _log = default!;
    [Dependency] private readonly IAdminManager _admins = default!;
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly EuiManager _euis = default!;
    [Dependency] private readonly JobCharacterWhitelistManager _manager = default!;


    private readonly ISawmill _sawmill;

    private NetUserId PlayerId { get; set; }
    private string PlayerName { get; set; } = string.Empty;

    private List<SharedCharacter> playerCharacters { get; set; } = new List<SharedCharacter>();

    private List<CharacterModerationCounts> moderationCounts { get; set; } = new();


    public PlayerCharacterListEui()
    {
        IoCManager.InjectDependencies(this);

        _sawmill = _log.GetSawmill("admin.player_characters_eui");
    }

    public override EuiStateBase GetNewState()
    {
        return new PlayerCharactersListEuiState(PlayerName, playerCharacters, moderationCounts);
    }

    private async Task LoadFromDb()
    {
        playerCharacters.Clear();
        moderationCounts.Clear();

        var dbChars = await _db.GetPlayerCharacters(PlayerId, CancellationToken.None);

        foreach (var character in dbChars)
        {
            playerCharacters.Add(new SharedCharacter(character.Id, character.CharacterName));

            var allowed = 0;
            var denied = 0;

            foreach (var restriction in _manager.GetAllCharacterRestrictions(character.Id))
            {
                if (restriction.isRestricted)
                    denied++;
                else
                    allowed++;
            }

            moderationCounts.Add(new CharacterModerationCounts(character.Id, allowed, denied));
        }

        StateDirty();
    }


    public async void SetPlayer(NetUserId playerId, string playerName)
    {
        PlayerId = playerId;
        PlayerName = playerName;

        await LoadFromDb();
    }

    public override async void Opened()
    {
        base.Opened();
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

        if (msg is not OpenCharacterWhitelistMessage message)
        {
            if (msg is ResetCharacterSpecializationsMessage reset)
            {
                if (!_admins.HasAdminFlag(Player, AdminFlags.Ban))
                    return;

                // Персонаж должен принадлежать игроку из состояния EUI.
                if (playerCharacters.All(x => x.Id != reset.CharacterId))
                    return;

                _ = _db.ResetCharacterSpecializations(reset.CharacterId);
            }

            return;
        }

        if (!_admins.HasAdminFlag(Player, AdminFlags.Ban))
            return;

        var character = playerCharacters.Find(x => x.Id == message.CharacterId);
        if (character is null)
            return;

        _euis.OpenEui(new CharacterWhitelistEui(character), Player);
    }

}
