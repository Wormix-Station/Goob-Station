// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.Prototypes;

namespace Content.Shared.Roles;

/// <summary>
/// Character specialization that gates access to jobs via
/// <see cref="SpecializationRequirement"/>.
/// </summary>
[Prototype("specialization")]
public sealed partial class SpecializationPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Name;

    [DataField]
    public LocId? Description;
}
