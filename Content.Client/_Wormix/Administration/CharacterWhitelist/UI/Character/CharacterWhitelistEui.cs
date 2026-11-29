using Content.Client.Eui;
using Content.Shared._Wormix.PlayerCharactersList;
using Content.Shared.Eui;
using JetBrains.Annotations;


namespace Content.Client._Wormix.Administration.CharacterWhitelist.UI.Character;

[UsedImplicitly]
public sealed class CharacterWhitelistEui: BaseEui
{
    private CharacterWhitelistWindow CharacterWindow { get; }

    public CharacterWhitelistEui()
    {
        CharacterWindow = new CharacterWhitelistWindow();
        CharacterWindow.RoleChanged += (job, state) =>
            SendMessage(new SetCharacterJobWhitelistMessage(job, state));
        CharacterWindow.OnClose += OnClosed;
    }

    private void OnClosed()
    {
        SendMessage(new CloseEuiMessage());
    }

    public override void HandleState(EuiStateBase state)
    {
        if (state is not CharacterRoleWhitelistEuiState s)
            return;

        CharacterWindow.SetCharacter(s.Character.Id, s.Character.Name);
        CharacterWindow.SetWhitelists(s.WhitelistRoles);

        // Открываем при первом состоянии, чтобы не мигало пустыми дропдаунами.
        if (!CharacterWindow.IsOpen)
            CharacterWindow.OpenCentered();
    }

    public override void Closed()
    {
        base.Closed();
        CharacterWindow.Close();
    }

    public override void Opened()
    {
        // Показ окна отложен до прихода состояния (см. HandleState).
    }

}
