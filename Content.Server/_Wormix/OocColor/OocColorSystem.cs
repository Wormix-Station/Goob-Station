// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Server.Players.PlayTimeTracking;
using Content.Server.Preferences.Managers;
using Content.Server._RMC14.LinkAccount;
using Content.Shared._Wormix.OocColor;
using Content.Shared.Players.PlayTimeTracking;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Server._Wormix.OocColor;

/// <summary>
/// Evaluates OOC color reward unlock conditions and stores the player's selection.
/// Unlocks are computed on the fly from playtime / admin rank / nickname lists —
/// nothing about rewards is persisted.
/// </summary>
public sealed class OocColorSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IServerPreferencesManager _prefs = default!;
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly ISharedPlaytimeManager _playtime = default!;
    [Dependency] private readonly IAdminManager _admin = default!;
    [Dependency] private readonly PlayTimeTrackingManager _playtimeManager = default!;
    [Dependency] private readonly LinkAccountManager _linkAccount = default!;

    public override void Initialize()
    {
        SubscribeNetworkEvent<OocColorsRequestEvent>(OnRequest);
        SubscribeNetworkEvent<OocColorSelectEvent>(OnSelect);
        _playtimeManager.SessionPlayTimeUpdated += OnSessionPlayTimeUpdated;
    }

    public override void Shutdown()
    {
        _playtimeManager.SessionPlayTimeUpdated -= OnSessionPlayTimeUpdated;
    }

    private void OnSessionPlayTimeUpdated(ICommonSession session)
    {
        // Fires right after the player's trackers load from the DB on connect,
        // and on every later refresh — the reliable moment to re-check unlocks.
        Validate(session);
    }

    /// <summary>
    /// Revokes the selected OOC color if the player no longer meets the reward's
    /// unlock conditions (e.g. admin rank or special nickname was removed).
    /// </summary>
    private async void Validate(ICommonSession session)
    {
        if (!_prefs.TryGetCachedPreferences(session.UserId, out var prefs)
            || prefs.OocColor is not { } color)
            return;

        var hex = color.ToHex();
        OocColorRewardPrototype? reward = null;
        foreach (var proto in _proto.EnumeratePrototypes<OocColorRewardPrototype>())
        {
            // shortcut: rewards are matched by color hex, first match wins —
            // split identical colors into distinct rewards if that ever matters.
            if (string.Equals(proto.Color.ToHex(), hex, StringComparison.OrdinalIgnoreCase))
            {
                reward = proto;
                break;
            }
        }

        // Color not tied to a known reward (set by sponsors etc.) — leave it alone.
        if (reward == null || IsUnlocked(reward, session))
            return;

        prefs.OocColor = null;
        await _db.SaveOocColorAsync(session.UserId, null);
        RaiseNetworkEvent(BuildResponse(session), session.Channel);
    }

    private void OnRequest(OocColorsRequestEvent msg, EntitySessionEventArgs args)
    {
        RaiseNetworkEvent(BuildResponse(args.SenderSession), args.SenderSession.Channel);
    }

    private async void OnSelect(OocColorSelectEvent msg, EntitySessionEventArgs args)
    {
        await SelectAsync(args.SenderSession, msg.RewardId, msg.Sequence);
    }

    /// <summary>
    /// Validates and stores the player's OOC color selection. An empty reward id clears it.
    /// </summary>
    public async Task SelectAsync(ICommonSession session, string rewardId, int sequence = 0)
    {
        if (!_prefs.TryGetCachedPreferences(session.UserId, out var prefs))
            return;

        // Empty id = clear the color.
        Color? color = null;
        if (!string.IsNullOrWhiteSpace(rewardId))
        {
            if (!_proto.TryIndex<OocColorRewardPrototype>(rewardId, out var reward))
                return;

            if (!IsUnlocked(reward, session))
                return;

            color = reward.Color;
        }

        // Mutating the cached object keeps every consumer (chat, ghost spawn) in sync.
        prefs.OocColor = color;
        await _db.SaveOocColorAsync(session.UserId, color);

        var response = BuildResponse(session);
        response.Sequence = sequence;
        RaiseNetworkEvent(response, session.Channel);
    }

    private OocColorsResponseEvent BuildResponse(ICommonSession session)
    {
        var ev = new OocColorsResponseEvent();
        var ctx = BuildContext(session);
        _prefs.TryGetCachedPreferences(session.UserId, out var prefs);

        foreach (var reward in _proto.EnumeratePrototypes<OocColorRewardPrototype>())
        {
            var conditions = reward.Conditions
                .Select(c => c.GetStatus(EntityManager, _proto, ctx))
                .Select(s => new OocColorConditionInfo(s.Met, s.Text))
                .ToList();

            ev.Rewards.Add(new OocColorRewardInfo(
                reward.ID,
                reward.Name,
                reward.Color.ToHex(),
                conditions.All(c => c.Met),
                conditions));
        }

        ev.SelectedColor = prefs?.OocColor?.ToHex();
        return ev;
    }

    private bool IsUnlocked(OocColorRewardPrototype reward, ICommonSession session)
    {
        var ctx = BuildContext(session);
        return reward.Conditions.All(c => c.GetStatus(EntityManager, _proto, ctx).Met);
    }

    private OocColorConditionContext BuildContext(ICommonSession session)
    {
        return new OocColorConditionContext(
            _playtime.GetPlayTimes(session),
            session.Name,
            _admin.GetAdminData(session)?.Title,
            _linkAccount.GetPatron(session.UserId)?.Linked ?? false);
    }
}
