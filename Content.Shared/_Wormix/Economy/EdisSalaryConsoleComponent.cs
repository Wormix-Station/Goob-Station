// SPDX-License-Identifier: MIT

using Content.Shared.Containers.ItemSlots;
using Content.Shared._Wormix.Economy;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Localization;

namespace Content.Shared._Wormix.Economy;

[RegisterComponent]
[Access(typeof(SharedEdisSalaryConsoleSystem))]
public sealed partial class EdisSalaryConsoleComponent : Component
{
    public static string IdCardSlotId = "EdisSalaryConsole-idCard";

    [DataField]
    public ItemSlot IdSlot = new();

    [DataField]
    public int Salary = 10;

    [DataField]
    public List<EdisSalaryBonus> Bonuses = new();
}

[DataDefinition]
public sealed partial class EdisSalaryBonus
{
    [DataField(required: true)]
    public LocId Name;

    [DataField(required: true)]
    public ProtoId<DepartmentPrototype> Department;

    [DataField]
    public ProtoId<JobPrototype>? Job;

    [DataField(required: true)]
    public int Percent;
}

[Serializable, NetSerializable]
public enum EdisSalaryConsoleUiKey
{
    Key,
}
