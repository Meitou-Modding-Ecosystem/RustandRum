using System.Numerics;
using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The bar's books in a running world: orders from the ledger, the player's money, the game's clock and the save.
/// </summary>
public sealed class BarSystemTests
{
    sealed class Rig
    {
        public LedgerWindow Ledger { get; } = new(Path.Combine(AppContext.BaseDirectory, "items", "ledger"));
        public BarSystem Bar { get; }
        public World World { get; }
        public List<string> Log { get; } = [];
        public int Times { get; set; } = 1;

        public Rig()
        {
            Bar = new BarSystem(Ledger, Log.Add) { Times = () => Times };
            World = new World(new WorldSettings { Seed = 3, Threads = 1, PublishSnapshots = false, MinPartitionSize = 1 },
                new OpenGroundWalkability((_, _) => 0), [new PlayerSystem(), Bar]);
            World.Player.Money = 0;
        }

        public void Order(BarOrder order, string upgrade = "")
        {
            World.Commands.Enqueue(new BarCommand(order, upgrade) { Tick = 0 });
            World.RunTicks(2);
        }

        /// <summary>
        /// Moves the clock on and lets the bar notice.
        /// </summary>
        public void Pass(double hours)
        {
            World.GameHours += hours;
            World.RunTicks(31);
        }
    }

    [Fact]
    public void An_upgrade_is_bought_built_and_paid_for_once()
    {
        var rig = new Rig();
        rig.Order(BarOrder.OpenDive);
        Assert.Equal((BarStage.Dive, 0L), (rig.Bar.Books.Stage, rig.World.Player.Money));

        rig.Order(BarOrder.Buy, Upgrades.Junk);
        Assert.False(rig.Bar.Books.Working);

        rig.Order(BarOrder.Cats);
        rig.Order(BarOrder.Buy, Upgrades.Junk);
        rig.Order(BarOrder.Buy, Upgrades.Junk);
        Assert.Equal(99_500, rig.World.Player.Money);
        Assert.Equal(Upgrades.Junk, rig.Ledger.View!.Work);

        rig.Pass(12.1);
        Assert.True(rig.Ledger.View.Has(Upgrades.Junk));
        Assert.Equal(1, rig.Ledger.View.Renown);

        rig.Order(BarOrder.Buy, Upgrades.Table);
        rig.Order(BarOrder.Rush);
        Assert.Equal(99_500 - 1_600, rig.World.Player.Money);
        Assert.True(rig.Ledger.View.Has(Upgrades.Table));
    }

    [Fact]
    public void The_house_is_bought_shuts_the_bar_for_two_days_and_opens()
    {
        var rig = new Rig();
        rig.Order(BarOrder.OpenDive);
        rig.Order(BarOrder.Cats);
        rig.Order(BarOrder.House);
        Assert.Equal((false, 100_000L), (rig.Bar.Books.Working, rig.World.Player.Money));

        rig.Order(BarOrder.Renown);
        rig.Order(BarOrder.House);
        Assert.Equal((true, 25_000L), (rig.Ledger.View!.Raising, rig.World.Player.Money));
        rig.Pass(47);
        Assert.Equal((BarStage.Dive, 0), (rig.Ledger.View.Stage, rig.Ledger.View.Till));
        rig.Pass(1.1);
        Assert.Equal((BarStage.House, "leather"), (rig.Ledger.View.Stage, rig.Ledger.View.Book));
        rig.Order(BarOrder.Buy, Upgrades.Room);
        Assert.Equal(20_000, rig.World.Player.Money);
    }

    [Fact]
    public void The_till_goes_into_the_purse()
    {
        var rig = new Rig();
        rig.Order(BarOrder.OpenDive);
        rig.Pass(24 * 2 + 0.1);
        Assert.Equal((200, 0L), (rig.Ledger.View!.Till, rig.Ledger.View.Cats));
        rig.Order(BarOrder.EmptyTill);
        Assert.Equal((0, 200L), (rig.Ledger.View.Till, rig.World.Player.Money));
    }

    [Fact]
    public void The_takings_follow_the_setting_as_it_changes()
    {
        var rig = new Rig();
        rig.Order(BarOrder.OpenDive);
        rig.Pass(24.1);
        Assert.Equal(100, rig.Ledger.View!.Till);
        rig.Times = 3;
        rig.Pass(24);
        Assert.Equal(400, rig.Ledger.View.Till);
        rig.Times = 1;
        rig.Pass(24);
        Assert.Equal(500, rig.Ledger.View.Till);
    }

    [Fact]
    public void A_loaded_game_goes_on_where_it_was()
    {
        var first = new Rig();
        first.Order(BarOrder.OpenDive);
        first.Order(BarOrder.Cats);
        first.Order(BarOrder.Buy, Upgrades.Lamps);
        var save = new MemoryStream();
        first.Bar.Write(save);

        var second = new Rig();
        second.World.GameHours = first.World.GameHours;
        save.Position = 0;
        second.Bar.Read(save);
        second.Pass(6);
        Assert.Equal((Upgrades.Lamps, 3.0), (second.Ledger.View!.Work, second.Ledger.View.HoursLeft));
        second.Pass(3.1);
        Assert.True(second.Ledger.View.Has(Upgrades.Lamps));
    }

    [Fact]
    public void The_ledger_gets_a_new_copy_only_when_something_changed()
    {
        var rig = new Rig();
        rig.Order(BarOrder.OpenDive);
        rig.World.RunTicks(31);
        var shown = rig.Ledger.View;
        rig.World.RunTicks(62);
        Assert.Same(shown, rig.Ledger.View);
    }
}
