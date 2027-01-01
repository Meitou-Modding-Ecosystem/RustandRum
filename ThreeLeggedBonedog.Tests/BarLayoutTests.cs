using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// Where the bar's pieces stand and what its panel offers, for everything the ledger can sell.
/// </summary>
public sealed class BarLayoutTests
{
    /// <summary>
    /// The sets of upgrades a bar can have: every choice of counter, seating and outside, with the rest bought or not.
    /// </summary>
    static IEnumerable<(bool House, HashSet<string> Done)> Bars()
    {
        string[] rest = [.. Upgrades.All.Where(u => u.Slot.Length == 0).Select(u => u.Id)];
        foreach (bool house in new[] { false, true })
            foreach (string[] others in new[] { [], rest })
                foreach (string counter in new[] { "", Upgrades.Scrap, Upgrades.Polished })
                    foreach (string seating in new[] { "", Upgrades.Benches, Upgrades.Booths })
                        foreach (string[] outside in new string[][] { [], [Upgrades.LampPosts], [Upgrades.Canopy], [Upgrades.LampPosts, Upgrades.Canopy] })
                            yield return (house, [.. others, .. new[] { counter, seating }.Concat(outside).Where(c => c.Length > 0)]);
    }

    [Fact]
    public void Each_piece_has_its_own_place_inside_its_room()
    {
        foreach (var (house, done) in Bars())
        {
            var pieces = BarLayout.Of(house, done);
            Assert.Equal(pieces.Count, pieces.Select(p => p.Key).Distinct().Count());
            foreach (var p in pieces.Where(p => p.On == Rests.Floor))
            {
                float x = !house ? 52 : p.Floor == 0 ? 54.5f : 74, z = !house ? 44 : p.Floor == 0 ? 48 : 52;
                // The walls lean out, and the portrait hangs on them.
                if (p.Key == "portrait") (x, z) = house ? (57, 48) : (52, 47);
                Assert.True(MathF.Abs(p.X) <= x && MathF.Abs(p.Z) <= z, $"{p.Key} is outside the walls");
                // The House's stairs.
                Assert.False(house && p.Floor == 0 && p.X is > -36 and < 22 && p.Z < -26, $"{p.Key} is on the stairs");
                Assert.False(house && p.Floor == 0 && p.X < -26 && p.Z < -20, $"{p.Key} is in the way of the stairs");
            }
        }
    }

    [Fact]
    public void There_is_a_seat_for_every_guest_the_bar_draws()
    {
        foreach (var (house, done) in Bars())
            Assert.True(BarLayout.Of(house, done).Count(p => p.Seat) >= BarPeople.Draws(house, done), $"{house} {string.Join(", ", done)}");
    }

    [Fact]
    public void Everything_the_ledger_sells_can_be_seen()
    {
        foreach (var upgrade in Upgrades.All.Where(u => new BarState().Sells(u.Id)))
        {
            bool house = upgrade.Page != Upgrades.FirstPage;
            HashSet<string> before = upgrade.After is { Length: > 0 } after ? [after] : [];
            HashSet<string> with = [.. before, upgrade.Id];
            Assert.False(BarLayout.Of(house, before).SequenceEqual(BarLayout.Of(house, with)), upgrade.Id);
        }
    }

    /// <summary>
    /// The watch post stands through every change of the bar, the crossbow after the tower that bears it.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_watch_post_stands_by_the_swamps_bar(bool second)
    {
        var shape = BarPlace.Rot.Shape;
        var watch = shape.Watch!.Value;
        Piece[] post = [watch.Tower, watch.Crossbow];
        Assert.Equal(post, shape.Of(second, new HashSet<string> { Upgrades.Watch }).Where(p => p.Key.StartsWith("post-watch", StringComparison.Ordinal)));
        Assert.DoesNotContain(shape.Of(second, new HashSet<string>()), p => post.Contains(p));
        Assert.Equal((Rests.Ground, Rests.Tower, watch.Crossbow.Lift), (watch.Tower.On, watch.Crossbow.On, watch.Behind.Y));
        // The better one stands in the first one's place.
        Assert.Equal([watch.Tower, watch.Crossbow with { Record = BarRecords.BetterCrossbow }],
            shape.Of(second, new HashSet<string> { Upgrades.Watch, Upgrades.WatchCrossbow }).Where(p => p.Key.StartsWith("post-watch", StringComparison.Ordinal)));
        // Nothing else stands on the ground where its legs and stairs come down.
        string[] all = [.. Upgrades.Listed.Concat(Upgrades.Choices).Select(u => u.Id)];
        Assert.DoesNotContain(shape.Of(second, all.ToHashSet()), p => p.On == Rests.Ground && p != watch.Tower && MathF.Abs(p.X - watch.Tower.X) < 62 && MathF.Abs(p.Z - watch.Tower.Z) < 62);
        Assert.Null(BarPlace.Hub.Shape.Watch);
        Assert.Null(BarPlace.Hub.Lookout);
    }

    [Fact]
    public void The_panel_offers_what_comes_next()
    {
        static BarOrder?[] Orders(LedgerView view, bool dead = false) => [.. BarPanel.Lines(view, dead).Select(l => l.Order)];
        var books = new BarState();
        long cats = 100_000;
        Assert.Empty(Orders(LedgerView.Of(books, cats, 0)));
        Assert.Equal([BarOrder.Wreck], Orders(LedgerView.Of(books, cats, 0), dead: true));
        books.Buy(ref cats);
        Assert.Equal([BarOrder.Dive], Orders(LedgerView.Of(books, cats, 0)));
        books.StartDive(ref cats, 0);
        Assert.Equal([null, BarOrder.Rush], Orders(LedgerView.Of(books, cats, 1)));
        books.Advance(25);
        Assert.Equal([null], Orders(LedgerView.Of(books, cats, 25)));
    }
}
