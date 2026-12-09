// SPDX-License-Identifier: MIT

using Robust.Client.UserInterface.Controls;
using Robust.Shared.Localization;

namespace Content.Client._Wormix.Economy;

/// <summary>
/// HUD widget showing the player's Edis balance. Keeps the last known balance
/// until a new value is pushed (e.g. when the player has no wallet, like a ghost).
/// </summary>
public sealed class EdisBalanceWidget : UIWidget
{
    private readonly Label _label;

    public EdisBalanceWidget()
    {
        _label = new Label();
        AddChild(_label);
        Visible = false;
    }

    public void SetBalance(int balance)
    {
        _label.Text = Loc.GetString("edis-hud-balance", ("balance", balance));
        Visible = true;
    }
}
