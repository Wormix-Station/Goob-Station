// SPDX-License-Identifier: MIT

using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.Economy;

/// <summary>
/// Server-to-client notification of the player's Edis balance, so lobby UI and HUD
/// can show it before the wallet component exists on any client entity.
/// </summary>
[Serializable, NetSerializable]
public sealed class EdisBalanceStateEvent(int balance) : EntityEventArgs
{
    public readonly int Balance = balance;
}
