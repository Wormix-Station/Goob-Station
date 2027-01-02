// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared._Wormix.Fireworks;

/// <summary>
/// Sent by the server to clients whose PVS overlaps the launch point.
/// The map coordinates are included directly, so the launch item can be consumed
/// without clients needing to resolve a temporary networked entity.
/// </summary>
[Serializable, NetSerializable]
public sealed class WormixFireworkLaunchedEvent : EntityEventArgs
{
    public MapCoordinates Coordinates { get; }
    public WormixFireworkStyle Style { get; }

    public WormixFireworkLaunchedEvent(MapCoordinates coordinates, WormixFireworkStyle style)
    {
        Coordinates = coordinates;
        Style = style;
    }
}
