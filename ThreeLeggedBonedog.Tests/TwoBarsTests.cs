using Meitou.Simulation;
using Meitou.Simulation.Movement;
using Meitou.Simulation.Player;
using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// Two bars in one world: each has its own books, orders and save, and the one ledger shows the one it was opened at.
/// </summary>
public sealed class TwoBarsTests
{
    static readonly BarPlace Other = BarPlace.Hub with { Key = "other", System = "bar-other", Tags = "threeleggedbonedog.other.", TownName = "Elsewhere", Name = "The Other", Called = "the Other" };

    readonly LedgerWindow _ledger = new(Path.Combine(AppContext.BaseDirectory, "items", "ledger"));
    readonly BarSystem _first, _second;
    readonly World _world;

    public TwoBarsTests()
    {
        _first = new BarSystem(_ledger, _ => { });
        _second = new BarSystem(_ledger, _ => { }, place: Other);
        _world = new World(new WorldSettings { Seed = 3, Threads = 1, PublishSnapshots = false, MinPartitionSize = 1 },
            new OpenGroundWalkability((_, _) => 0), [new PlayerSystem(), _first, _second]);
        _world.Player.Money = 100_000;
    }

    void Order(BarOrder order, string bar, string upgrade = "")
    {
        _world.Commands.Enqueue(new BarCommand(order, upgrade, bar) { Tick = 0 });
        _world.RunTicks(2);
    }

    static byte[] Saved(BarSystem bar)
    {
        var stream = new MemoryStream();
        bar.Write(stream);
        return stream.ToArray();
    }

    [Fact]
    public void An_order_reaches_only_its_own_bar()
    {
        byte[] before = Saved(_first);
        Order(BarOrder.OpenDive, "other");
        Assert.Equal((BarStage.ForSale, BarStage.Dive), (_first.Books.Stage, _second.Books.Stage));

        Order(BarOrder.Buy, "other", Upgrades.Junk);
        Assert.Equal(99_500, _world.Player.Money);
        Assert.Equal(before, Saved(_first));

        Order(BarOrder.OpenDive, "hub");
        Assert.Equal((BarStage.Dive, ""), (_first.Books.Stage, _first.Books.Work));
        Assert.Equal(Upgrades.Junk, _second.Books.Work);
    }

    [Fact]
    public void Each_till_is_its_own_and_pays_the_one_purse()
    {
        Order(BarOrder.OpenDive, "hub");
        _world.GameHours += 24;
        Order(BarOrder.OpenDive, "other");
        _world.GameHours += 24.1;
        _world.RunTicks(31);
        Assert.Equal((200, 100), (_first.Books.Till, _second.Books.Till));

        Order(BarOrder.EmptyTill, "other");
        Assert.Equal((200, 0, 100_100L), (_first.Books.Till, _second.Books.Till, _world.Player.Money));
    }

    [Fact]
    public void The_ledger_shows_the_bar_it_was_opened_at()
    {
        Order(BarOrder.OpenDive, "other");
        Assert.Equal(("hub", BarStage.ForSale), (_ledger.Bar, _ledger.View!.Stage));

        _ledger.Open("other");
        Assert.Equal(("other", BarStage.Dive, true), (_ledger.Bar, _ledger.View!.Stage, _ledger.IsOpen));

        _ledger.Open("hub");
        Assert.Equal(("hub", BarStage.ForSale), (_ledger.Bar, _ledger.View!.Stage));
    }

    [Fact]
    public void Each_bar_loads_its_own_save()
    {
        Order(BarOrder.OpenDive, "other");
        var ledger = new LedgerWindow(Path.Combine(AppContext.BaseDirectory, "items", "ledger"));
        var first = new BarSystem(ledger, _ => { });
        var second = new BarSystem(ledger, _ => { }, place: Other);
        first.Read(new MemoryStream(Saved(_first)));
        second.Read(new MemoryStream(Saved(_second)));
        Assert.Equal((BarStage.ForSale, BarStage.Dive), (first.Books.Stage, second.Books.Stage));
    }

    /// <summary>
    /// Saves are kept under these: a released one never changes.
    /// </summary>
    [Fact]
    public void The_first_bar_keeps_the_names_its_saves_know()
    {
        var hub = BarPlace.All[0];
        Assert.Equal(("hub", "bar"), (hub.Key, hub.System));
        Assert.Equal(["threeleggedbonedog.halen", "threeleggedbonedog.keeper.", "threeleggedbonedog.guests.", "threeleggedbonedog.mercenaries.", "threeleggedbonedog.dealer.", "threeleggedbonedog.wrestler.", "threeleggedbonedog.bouncer."],
            [hub.OwnersTag, hub.KeeperTag, hub.GuestTag, hub.CrewTag, hub.DealerTag, hub.WrestlerTag, hub.BouncerTag]);
    }

    [Fact]
    public void No_bar_takes_anothers_people_for_its_own()
    {
        BarPlace[] places = [.. BarPlace.All, Other];
        foreach (var place in places)
            foreach (string tag in (string[])[place.OwnersTag, place.KeeperTag + 1, place.GuestTag + 12, place.CrewTag + 0, place.DealerTag + 0, place.WrestlerTag + 0, place.BouncerTag + 1])
                Assert.Equal([place], places.Where(p => p.Has(tag)));
        Assert.Equal(places.Length, places.Select(p => p.Key).Distinct().Count());
        Assert.Equal(places.Length, places.Select(p => p.System).Distinct().Count());
    }
}
