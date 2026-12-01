// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using System.Linq;
using Content.Shared.Localizations;
using Content.Shared.Players.PlayTimeTracking;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using JetBrains.Annotations;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Wormix.OocColor;

/// <summary>
/// Data the server collects once and passes to every condition.
/// </summary>
[Serializable]
public sealed record OocColorConditionContext(
    IReadOnlyDictionary<string, TimeSpan> PlayTimes,
    string UserName,
    string? AdminTitle,
    bool DiscordLinked = false)
{
    public static readonly string OverallTrackerId = "Overall";
}

/// <summary>
/// Abstract base for OOC color reward unlock conditions.
/// Evaluated server-side only; the client receives ready localized texts.
/// </summary>
[ImplicitDataDefinitionForInheritors]
[Serializable, NetSerializable]
public abstract partial class OocColorCondition
{
    /// <summary>
    /// Whether the condition is met and its localized description (with current progress).
    /// </summary>
    public abstract (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx);
}

/// <summary>
/// Requires a total playtime across all roles.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class OocColorTotalHours : OocColorCondition
{
    [DataField(required: true)]
    public TimeSpan Hours;

    public override (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx)
    {
        ctx.PlayTimes.TryGetValue(OocColorConditionContext.OverallTrackerId, out var current);
        return (
            current >= Hours,
            Loc.GetString("ooc-color-condition-total-hours",
                ("current", ContentLocalizationManager.FormatPlaytime(current)),
                ("required", ContentLocalizationManager.FormatPlaytime(Hours))));
    }
}

/// <summary>
/// Requires playtime in a specific role tracker.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class OocColorRoleHours : OocColorCondition
{
    [DataField(required: true)]
    public ProtoId<PlayTimeTrackerPrototype> Role;

    [DataField(required: true)]
    public TimeSpan Hours;

    public override (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx)
    {
        ctx.PlayTimes.TryGetValue(Role, out var current);

        // Resolve the localized job name so players see "Уборщик", not the tracker id.
        var roleName = Role;
        if (entManager.EntitySysManager.TryGetEntitySystem(out SharedJobSystem? jobSystem))
        {
            var jobProto = jobSystem.GetJobPrototype(Role);
            if (protoManager.TryIndex<JobPrototype>(jobProto, out var indexedJob))
                roleName = indexedJob.LocalizedName;
        }

        return (
            current >= Hours,
            Loc.GetString("ooc-color-condition-role-hours",
                ("role", roleName),
                ("current", ContentLocalizationManager.FormatPlaytime(current)),
                ("required", ContentLocalizationManager.FormatPlaytime(Hours))));
    }
}

/// <summary>
/// Requires one of the given admin rank titles (OR).
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class OocColorAdminRole : OocColorCondition
{
    [DataField(required: true)]
    public List<string> Roles = [];

    public override (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx)
    {
        var met = Roles.Any(r => string.Equals(ctx.AdminTitle, r, StringComparison.OrdinalIgnoreCase));
        return (met, Loc.GetString("ooc-color-condition-admin-role", ("role", string.Join(", ", Roles))));
    }
}

/// <summary>
/// Requires the player's username to be on a hand-maintained list
/// (sponsor-style perks). The list itself is never shown to players.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class OocColorNicknameList : OocColorCondition
{
    [DataField(required: true)]
    public List<string> Names = [];

    public override (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx)
    {
        var met = Names.Any(n => string.Equals(n, ctx.UserName, StringComparison.OrdinalIgnoreCase));
        return (met, Loc.GetString("ooc-color-condition-nickname"));
    }
}

/// <summary>
/// Requires the player's account to be linked to Discord.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class OocColorDiscordLinked : OocColorCondition
{
    public override (bool Met, string Text) GetStatus(
        IEntityManager entManager,
        IPrototypeManager protoManager,
        OocColorConditionContext ctx)
    {
        return (ctx.DiscordLinked, Loc.GetString("ooc-color-condition-discord-linked"));
    }
}
