// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared._Wormix.Fireworks;

/// <summary>
/// Sent by the server to clients whose PVS overlaps the launch point.
/// Timing and seed are shared so every nearby client renders the same show.
/// </summary>
[Serializable, NetSerializable]
public sealed class WormixFireworkLaunchedEvent : EntityEventArgs
{
    public MapCoordinates Coordinates { get; }
    public WormixFireworkStyle Style { get; }
    public float FuseDuration { get; }
    public int Seed { get; }

    public WormixFireworkLaunchedEvent(
        MapCoordinates coordinates,
        WormixFireworkStyle style,
        float fuseDuration,
        int seed)
    {
        Coordinates = coordinates;
        Style = style;
        FuseDuration = fuseDuration;
        Seed = seed;
    }
}
