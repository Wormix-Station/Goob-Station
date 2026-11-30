using Content.Client.Eui;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Eui;
using JetBrains.Annotations;

namespace Content.Client._Wormix.Administration.CharacterWhitelist;

[UsedImplicitly]
public sealed class PlayerCharacterListEui : BaseEui
{
    private UI.PlayersCharactersListWindow CharactersWindow { get; }

    public PlayerCharacterListEui()
    {
        CharactersWindow = new UI.PlayersCharactersListWindow();
        CharactersWindow.CharacterSelected += characterId =>
            SendMessage(new OpenCharacterWhitelistMessage(characterId));
        CharactersWindow.SpecializationsReset += characterId =>
            SendMessage(new ResetCharacterSpecializationsMessage(characterId));
        CharactersWindow.OnClose += OnClosed;
    }

    private void OnClosed()
    {
        SendMessage(new CloseEuiMessage());
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is not PlayerCharactersListEuiState s)
            return;

        CharactersWindow.SetTitlePlayer(s.PlayerNameCharacterList);
        CharactersWindow.SetCharacters(s.PlayerCharacters, s.ModerationCounts);

        // Открываем при первом состоянии, чтобы не мигало пустым списком.
        if (!CharactersWindow.IsOpen)
            CharactersWindow.OpenCentered();
    }

    public override void Closed()
    {
        base.Closed();
        CharactersWindow.Close();
    }

    public override void Opened()
    {
        // Показ окна отложен до прихода состояния (см. HandleState).
    }
}
