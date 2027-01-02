// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared._Wormix.Fireworks;

/// <summary>
/// Visual style used by a single-use decorative firework.
/// </summary>
[Serializable, NetSerializable]
public enum WormixFireworkStyle : byte
{
    RedPeony,
    BlueChrysanthemum,
    GoldenWillow,
}

/// <summary>
/// A one-use handheld firework. The server consumes the item and asks nearby clients
/// to render the selected decorative particle effect.
/// </summary>
[RegisterComponent]
public sealed partial class WormixFireworkComponent : Component
{
    [DataField(required: true)]
    public WormixFireworkStyle Style = WormixFireworkStyle.RedPeony;
}
