// SPDX-License-Identifier: MIT

using Robust.Shared.Network;

namespace Content.Server._Wormix.Economy;

public sealed class EdisBalanceChangedEvent(NetUserId userId, int balance)
{
    public readonly NetUserId UserId = userId;
    public readonly int Balance = balance;
}
