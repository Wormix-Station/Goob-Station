// SPDX-License-Identifier: MIT

using Robust.Shared.GameStates;

namespace Content.Shared._Wormix.Economy;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(raiseAfterAutoHandleState: true)]
public sealed partial class EdisWalletComponent : Component
{
    [DataField, AutoNetworkedField]
    public int Balance;
}
