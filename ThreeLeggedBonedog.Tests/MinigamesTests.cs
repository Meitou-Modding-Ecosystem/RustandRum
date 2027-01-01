using System.Reflection;
using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace PZA.CatCrawlers
{
    /// <summary>
    /// Stands in for the part of PZA's Minigames the bar asks, by the same name.
    /// </summary>
    public static class BarGamesApi
    {
        public static List<(string Record, string Game)> Asked { get; } = [];
        public static bool RegisterHost(string characterRecordId, string game)
        {
            Asked.Add((characterRecordId, game));
            return characterRecordId switch { "taken" => false, "broken" => throw new InvalidOperationException("no table"), _ => true };
        }
    }
}

namespace ThreeLeggedBonedog.Tests
{
    /// <summary>
    /// The arm wrestling needs PZA's Minigames: without it the ledger doesn't sell the table, and nothing breaks.
    /// </summary>
    public sealed class MinigamesTests
    {
        static readonly Assembly With = typeof(PZA.CatCrawlers.BarGamesApi).Assembly, Without = typeof(BarState).Assembly;

        [Fact]
        public void The_wrestler_is_named_to_PZAs_Minigames_when_it_is_there()
        {
            var said = new List<string>();
            Assert.True(Minigames.Host([Without, With], "24-ThreeLeggedBonedog.mod", said.Add));
            Assert.Contains(("24-ThreeLeggedBonedog.mod", "ArmWrestling"), PZA.CatCrawlers.BarGamesApi.Asked);
            Assert.False(Minigames.Host([Without], "24-ThreeLeggedBonedog.mod", said.Add));
            Assert.False(Minigames.Host([With], "taken", said.Add));
            Assert.False(Minigames.Host([With], "broken", said.Add));
            Assert.Equal(["arm wrestling: with PZA's Minigames", "arm wrestling: needs PZA's Minigames", "arm wrestling: PZA's Minigames refused our wrestler", "arm wrestling: off (no table)"], said);
        }

        [Fact]
        public void The_table_is_listed_only_with_it_or_once_bought()
        {
            static bool Listed(BarState bar, bool wrestles) => LedgerView.Of(bar, 0, 0, wrestles).On(Upgrades.HousePage).Any(r => r.Upgrade.Id == Upgrades.Wrestling);
            var bar = new BarState();
            Assert.True(Listed(bar, true));
            Assert.False(Listed(bar, false));
            Assert.Equal(BarStateTests.HubsHouse.Length - 1, LedgerView.Of(bar, 0, 0).On(Upgrades.HousePage).Count());
            Assert.Equal(BarStateTests.HubsHouse.Length, LedgerView.Of(bar, 0, 0, true).On(Upgrades.HousePage).Count());
        }
    }
}
