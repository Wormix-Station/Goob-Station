// SPDX-License-Identifier: MIT

using Robust.Shared.Serialization;

namespace Content.Shared._Wormix.Economy;

[Serializable, NetSerializable]
public sealed class EdisSalaryConsoleBoundUserInterfaceState : BoundUserInterfaceState
{
    public readonly bool HasCard;
    public readonly string? CardName;
    public readonly string? JobTitle;
    public readonly int Salary;
    public readonly int Balance;
    public readonly List<EdisSalaryBonusInfo> Bonuses;
    public readonly string? JobIcon;

    public EdisSalaryConsoleBoundUserInterfaceState(
        bool hasCard,
        string? cardName,
        string? jobTitle,
        int salary,
        int balance,
        List<EdisSalaryBonusInfo> bonuses,
        string? jobIcon)
    {
        HasCard = hasCard;
        CardName = cardName;
        JobTitle = jobTitle;
        Salary = salary;
        Balance = balance;
        Bonuses = bonuses;
        JobIcon = jobIcon;
    }
}

[Serializable, NetSerializable]
public sealed class EdisSalaryBonusInfo
{
    public readonly string Name;   // LocId of the bonus line; localized on the client
    public readonly int Percent;

    public EdisSalaryBonusInfo(string name, int percent)
    {
        Name = name;
        Percent = percent;
    }
}
