// SPDX-License-Identifier: MIT

using Content.Shared._Wormix.Economy;
using Content.Shared.Containers.ItemSlots;

namespace Content.Client._Wormix.Economy;

public sealed class EdisSalaryConsoleBoundUserInterface : BoundUserInterface
{
    private EdisSalaryConsoleWindow? _window;

    public EdisSalaryConsoleBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = new EdisSalaryConsoleWindow(this)
        {
            Title = Loc.GetString("edis-salary-console-ui-title"),
        };

        _window.OnClose += Close;
        _window.OpenCentered();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;

        _window?.Dispose();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        var castState = (EdisSalaryConsoleBoundUserInterfaceState) state;
        _window?.UpdateState(castState);
    }

    public void ClaimSalary()
    {
        SendMessage(new EdisClaimMessage());
    }

    public void ToggleIdCard()
    {
        SendMessage(new ItemSlotButtonPressedEvent(EdisSalaryConsoleComponent.IdCardSlotId));
    }
}
