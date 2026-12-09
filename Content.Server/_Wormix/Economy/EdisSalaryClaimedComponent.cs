// SPDX-License-Identifier: MIT

namespace Content.Server._Wormix.Economy;

/// <summary>
/// Marks the player's mind as having claimed their Edis salary this round.
/// Lives on the mind, so it resets naturally when a new round starts.
/// </summary>
[RegisterComponent]
public sealed partial class EdisSalaryClaimedComponent : Component;
