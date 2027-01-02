// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameObjects;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared._Wormix.Fireworks;

/// <summary>
/// Sent by the server to clients in the launch point's PVS.
/// The anchor entity remains alive briefly so each client can resolve its world position.
/// </summary>
[Serializable, NetSerializable]
public sealed class WormixFireworkLaunchedEvent(NetEntity anchor, WormixFireworkStyle style) : EntityEventArgs
{
    public NetEntity Anchor = anchor;
    public WormixFireworkStyle Style = style;
}
