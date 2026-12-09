// SPDX-License-Identifier: MIT

using Content.Server._Wormix.Economy;
using NUnit.Framework;

namespace Content.Tests.Server._Wormix.Economy
{
    [Parallelizable]
    [TestFixture]
    [TestOf(typeof(EdisSystem))]
    public sealed class EdisSystemTests
    {
        [TestCase(1000, 0, ExpectedResult = 1000)]
        [TestCase(1000, 15, ExpectedResult = 1150)]
        [TestCase(1000, 40, ExpectedResult = 1400)]
        [TestCase(1000, -10, ExpectedResult = 900)]
        [TestCase(150, 17, ExpectedResult = 175)] // 150*17/100 = 25.5, integer division rounds down
        [TestCase(0, 25, ExpectedResult = 0)]
        public int ProjectSalary(int salary, int bonusPercent)
        {
            var system = new EdisSystem();
            return system.ProjectSalary(salary, bonusPercent);
        }
    }
}
