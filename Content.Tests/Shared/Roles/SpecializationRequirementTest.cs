// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

#nullable enable

using System;
using System.Collections.Generic;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using NUnit.Framework;
using Robust.Shared.GameObjects;
using Robust.Shared.IoC;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization.Manager;
using Robust.Shared.Utility;

namespace Content.Tests.Shared.Roles;

// Tests of the specialization requirement branches: main / additional (age 30+) /
// either, the inverted exclusion case, and the ghost-role bypass.
[TestFixture]
[TestOf(typeof(SpecializationRequirement))]
public sealed class SpecializationRequirementTest : ContentUnitTest
{
    private static readonly ProtoId<SpecializationPrototype> TestSpec = "Test";

    private IPrototypeManager _prototypeManager = default!;
    private IEntityManager _entManager = default!;

    private static readonly IReadOnlyDictionary<string, TimeSpan> NoPlaytimes =
        new Dictionary<string, TimeSpan>();

    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        IoCManager.Resolve<ISerializationManager>().Initialize();
        _prototypeManager = IoCManager.Resolve<IPrototypeManager>();
        _prototypeManager.Initialize();
        _prototypeManager.LoadString(@"
- type: specialization
  id: Test
  name: specialization-Test
");
        _prototypeManager.ResolveResults();
        _entManager = IoCManager.Resolve<IEntityManager>();
    }

    private static SpecializationRequirement MakeRequirement(
        bool mainOnly = false,
        bool additionalOnly = false,
        bool inverted = false)
    {
        return new SpecializationRequirement
        {
            Specialization = TestSpec,
            MainOnly = mainOnly,
            AdditionalOnly = additionalOnly,
            Inverted = inverted,
        };
    }

    private static HumanoidCharacterProfile MakeProfile(
        int age = 18,
        ProtoId<SpecializationPrototype>? main = null,
        ProtoId<SpecializationPrototype>? additional = null)
    {
        var profile = new HumanoidCharacterProfile().WithAge(age);
        if (main is { } m)
            profile = profile.WithMainSpecialization(m);
        if (additional is { } a)
            profile = profile.WithAdditionalSpecialization(a);
        return profile;
    }

    private bool Check(SpecializationRequirement req, HumanoidCharacterProfile? profile)
    {
        return req.Check(_entManager, _prototypeManager, profile, NoPlaytimes, out _);
    }

    [Test]
    public void MainSpecSatisfiesPlainRequirement()
    {
        Assert.That(Check(MakeRequirement(), MakeProfile(main: TestSpec)), Is.True);
    }

    [Test]
    public void AdultAdditionalSpecSatisfiesPlainRequirement()
    {
        Assert.That(Check(MakeRequirement(), MakeProfile(age: 30, additional: TestSpec)), Is.True);
    }

    [Test]
    public void UnderageAdditionalSpecIsRejected()
    {
        // 29-year-old with the spec as additional: not allowed.
        Assert.That(Check(MakeRequirement(), MakeProfile(age: 29, additional: TestSpec)), Is.False);
    }

    [Test]
    public void NoSpecIsRejected()
    {
        Assert.That(Check(MakeRequirement(), MakeProfile()), Is.False);
    }

    [Test]
    public void AdditionalSpecDoesNotSatisfyMainOnlyRequirement()
    {
        Assert.That(Check(MakeRequirement(mainOnly: true), MakeProfile(age: 30, additional: TestSpec)), Is.False);
    }

    [Test]
    public void MainSpecDoesNotSatisfyAdditionalOnlyRequirement()
    {
        Assert.That(Check(MakeRequirement(additionalOnly: true), MakeProfile(main: TestSpec)), Is.False);
    }

    [Test]
    public void AdditionalOnlyRequirementNeedsAdultAge()
    {
        Assert.That(Check(MakeRequirement(additionalOnly: true), MakeProfile(age: 30, additional: TestSpec)), Is.True);
        Assert.That(Check(MakeRequirement(additionalOnly: true), MakeProfile(age: 29, additional: TestSpec)), Is.False);
    }

    [Test]
    public void InvertedRequirementBlocksHolder()
    {
        Assert.That(Check(MakeRequirement(inverted: true), MakeProfile(main: TestSpec)), Is.False);
        Assert.That(Check(MakeRequirement(inverted: true), MakeProfile(age: 30, additional: TestSpec)), Is.False);
        Assert.That(Check(MakeRequirement(inverted: true), MakeProfile()), Is.True);
    }

    [Test]
    public void NullProfileIsAllowedForGhostRoles()
    {
        Assert.That(Check(MakeRequirement(), null), Is.True);
        Assert.That(Check(MakeRequirement(mainOnly: true), null), Is.True);
        Assert.That(Check(MakeRequirement(inverted: true), null), Is.True);
    }

    [Test]
    public void RejectionProducesReason()
    {
        Assert.That(
            MakeRequirement().Check(_entManager, _prototypeManager, MakeProfile(), NoPlaytimes, out var reason),
            Is.False);
        Assert.That(reason, Is.Not.Null);
    }
}
