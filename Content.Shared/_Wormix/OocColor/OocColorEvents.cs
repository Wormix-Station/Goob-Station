// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.OocColor;

/// <summary>
/// One condition of a reward as shown in the client tooltip.
/// </summary>
[Serializable, NetSerializable]
public sealed record OocColorConditionInfo(bool Met, string Text);

/// <summary>
/// One reward entry in the client color window.
/// </summary>
[Serializable, NetSerializable]
public sealed record OocColorRewardInfo(
    string Id,
    string Name,
    string Color,
    bool Unlocked,
    List<OocColorConditionInfo> Conditions,
    /// <summary>Edis rent price; 0 = not rentable.</summary>
    int Price,
    double? RentMinutes);

/// <summary>
/// Client asks the server for the OOC color rewards list.
/// </summary>
[Serializable, NetSerializable]
public sealed class OocColorsRequestEvent : EntityEventArgs
{
}

/// <summary>
/// Server replies with all rewards and the player's currently selected color.
/// </summary>
[Serializable, NetSerializable]
public sealed class OocColorsResponseEvent : EntityEventArgs
{
    public List<OocColorRewardInfo> Rewards = [];

    /// <summary>Currently selected color hex, if any.</summary>
    public string? SelectedColor;

    /// <summary>Sequence of the select request this reply answers; 0 for unsolicited replies.</summary>
    public int Sequence;

    /// <summary>Player's current Edis balance, for the rent buttons.</summary>
    public int Balance;

    /// <summary>Reward id of the player's active rent, if any.</summary>
    public string? RentedRewardId;

    /// <summary>Remaining rent time in minutes of in-round play, when RentedRewardId is set.</summary>
    public double? RentRemainingMinutes;
}

/// <summary>
/// Client selects an unlocked reward. Server validates before saving.
/// </summary>
[Serializable, NetSerializable]
public sealed class OocColorSelectEvent : EntityEventArgs
{
    public string RewardId = "";

    /// <summary>Client-side counter so stale replies to older clicks can be dropped.</summary>
    public int Sequence;
}

/// <summary>
/// Client pays Edis to rent the reward's color for its RentDuration.
/// Server validates price and balance before charging.
/// </summary>
[Serializable, NetSerializable]
public sealed class OocColorRentEvent : EntityEventArgs
{
    public string RewardId = "";

    /// <summary>Client-side counter so stale replies to older clicks can be dropped.</summary>
    public int Sequence;
}
