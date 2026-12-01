// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Wormix.OocColor;

namespace Content.Client._Wormix.OocColor;

/// <summary>
/// Client side of the OOC color rewards window: requests the reward list
/// from the server and keeps the latest response for the UI.
/// </summary>
public sealed class OocColorClientSystem : EntitySystem
{
    public List<OocColorRewardInfo>? Rewards;
    public string? SelectedColor;

    private int _selectSeq;

    /// <summary>Raised whenever a fresh reward list arrives from the server.</summary>
    public event Action? Updated;

    public override void Initialize()
    {
        SubscribeNetworkEvent<OocColorsResponseEvent>(OnResponse);
    }

    public void Request()
    {
        RaiseNetworkEvent(new OocColorsRequestEvent());
    }

    public void Select(string rewardId)
    {
        RaiseNetworkEvent(new OocColorSelectEvent { RewardId = rewardId, Sequence = ++_selectSeq });
    }

    private void OnResponse(OocColorsResponseEvent msg, EntitySessionEventArgs args)
    {
        // A reply to an older click is stale — the user already selected something else
        // and the optimistic UI shows it; applying this would flash the old color back.
        if (msg.Sequence != 0 && msg.Sequence < _selectSeq)
            return;

        Rewards = msg.Rewards;
        SelectedColor = msg.SelectedColor;
        Updated?.Invoke();
    }
}
