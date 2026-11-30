// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using JetBrains.Annotations;
using System.Diagnostics.CodeAnalysis;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared.Roles;

/// <summary>
/// Requires the character to hold a specialization as main or additional.
/// Heads (mainOnly) reject additional specializations, brigmedic-style roles
/// (additionalOnly) reject main ones.
/// </summary>
[UsedImplicitly]
[Serializable, NetSerializable]
public sealed partial class SpecializationRequirement : JobRequirement
{
    /// <summary>
    /// Age at which an additional specialization grants access to jobs.
    /// </summary>
    public const int AdditionalMinAge = HumanoidCharacterProfile.AdditionalSpecializationMinAge;

    [DataField(required: true)]
    public ProtoId<SpecializationPrototype> Specialization;

    /// <summary>Only the main specialization counts (department head jobs).</summary>
    [DataField]
    public bool MainOnly;

    /// <summary>Only the additional specialization counts (e.g. brigmedic).</summary>
    [DataField]
    public bool AdditionalOnly;

    /// <summary>
    /// Species exempt from the inverted (ban) requirement.
    /// </summary>
    [DataField]
    public HashSet<ProtoId<SpeciesPrototype>> SpeciesExceptions = new();

    public override bool Check(IEntityManager entManager,
        IPrototypeManager protoManager,
        HumanoidCharacterProfile? profile,
        IReadOnlyDictionary<string, TimeSpan> playTimes,
        [NotNullWhen(false)] out FormattedMessage? reason)
    {
        reason = null;

        // The profile is null for ghost roles, in which case we don't block role selection.
        if (profile is null)
            return true;

        // Excepted species bypass the whole requirement (both ban and "spec required").
        if (SpeciesExceptions.Contains(profile.Species))
            return true;

        var specName = protoManager.TryIndex(Specialization, out var spec)
            ? Loc.GetString(spec.Name)
            : Specialization.Id;

        var mainMatch = profile.MainSpecialization == Specialization;
        var additionalMatch = !MainOnly
            && profile.Age >= AdditionalMinAge
            && profile.AdditionalSpecialization == Specialization;

        var matched = MainOnly ? mainMatch : AdditionalOnly ? additionalMatch : mainMatch || additionalMatch;

        if (Inverted)
        {
            if (!matched)
                return true;

            reason = FormattedMessage.FromMarkup(
                Loc.GetString("role-specialization-blocked", ("spec", specName)));
            return false;
        }

        if (matched)
            return true;

        reason = FormattedMessage.FromMarkup(Loc.GetString(
            MainOnly ? "role-specialization-main-required" : "role-specialization-required",
            ("spec", specName)));
        return false;
    }
}
