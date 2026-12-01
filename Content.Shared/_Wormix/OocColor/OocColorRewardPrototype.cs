// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.OocColor;

/// <summary>
/// Unlockable OOC (and ghost) color reward. A player can pick the color once
/// every <see cref="Conditions"/> of the reward is met.
/// </summary>
[Prototype("oocColorReward")]
public sealed partial class OocColorRewardPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    /// <summary>
    /// Player-facing reward name.
    /// </summary>
    [DataField(required: true)]
    public LocId Name = default!;

    /// <summary>
    /// The color applied to OOC chat name and the ghost sprite.
    /// </summary>
    [DataField(required: true)]
    public Color Color;

    /// <summary>
    /// All conditions must be met to unlock the reward.
    /// </summary>
    [DataField]
    public List<OocColorCondition> Conditions = [];
}
