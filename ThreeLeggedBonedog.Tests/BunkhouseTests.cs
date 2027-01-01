using ThreeLeggedBonedog.Bar;
using ThreeLeggedBonedog.Ledger;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The bunkhouse beside each bar: its rooms, its prices, what it takes and when its guests sleep.
/// </summary>
public sealed class BunkhouseTests
{
    static readonly HashSet<string> Everything = [.. Upgrades.Bunks.Select(u => u.Id)];

    static List<Piece> Hub(IReadOnlySet<string> done) { var to = new List<Piece>(); Bunkhouse.AtHub(to, done); return to; }
    static List<Piece> Swamp(IReadOnlySet<string> done) { var to = new List<Piece>(); Bunkhouse.AtSwamp(to, done); return to; }
    static int Beds(List<Piece> of) => of.Count(p => p.Key.StartsWith(Bunkhouse.Bed, StringComparison.Ordinal));

    [Fact]
    public void It_has_four_beds_and_then_six_or_eight()
    {
        Assert.Empty(Hub(new HashSet<string>()));
        Assert.Empty(Swamp(new HashSet<string>()));
        Assert.Equal((4, 4), (Beds(Hub(new HashSet<string> { Upgrades.Bunk })), Beds(Swamp(new HashSet<string> { Upgrades.Bunk }))));
        Assert.Equal((6, 8), (Beds(Hub(Everything)), Beds(Swamp(Everything))));
        foreach (var all in new[] { Hub(Everything), Swamp(Everything) }) Assert.Equal(all.Count, all.Select(p => p.Key).Distinct().Count());
    }

    [Fact]
    public void Everything_in_it_is_inside_its_walls_and_no_drinker_is_sent_there()
    {
        Assert.All(Hub(Everything).Where(p => p.On == Rests.Bunk), p => Assert.True(MathF.Abs(p.X) < 56 && MathF.Abs(p.Z) < 47, p.Key));
        Assert.All(Swamp(Everything).Where(p => p.On == Rests.Bunk), p =>
        {
            // The right part turns to the front from x 2.
            float along = (p.X - 2) * 0.9056f + (p.Z + 32) * 0.4242f, off = -(p.X - 2) * 0.4242f + (p.Z + 32) * 0.9056f;
            Assert.True(p.X is > -122 and < 2 && p.Z is > -32 and < 32 || along is > 0 and < 120 && off is > 0 and < 64, p.Key);
        });
        Assert.DoesNotContain(Hub(Everything).Concat(Swamp(Everything)), p => p.Seat);
    }

    [Fact]
    public void Each_upgrade_of_it_can_be_seen()
    {
        foreach (var u in Upgrades.Bunks.Where(u => u.Id != Upgrades.Bunk))
        {
            Assert.True(Hub(new HashSet<string> { Upgrades.Bunk, u.Id }).Count > Hub(new HashSet<string> { Upgrades.Bunk }).Count, u.Id);
            Assert.True(Swamp(new HashSet<string> { Upgrades.Bunk, u.Id }).Count > Swamp(new HashSet<string> { Upgrades.Bunk }).Count, u.Id);
        }
    }

    [Fact]
    public void The_swamps_costs_more()
    {
        var bunk = Upgrades.Find(Upgrades.Bunk)!;
        Assert.Equal((20_000, 25_000), (new BarState().PriceOf(bunk), new BarState { Favours = 0 }.PriceOf(bunk)));
        var stove = Upgrades.Find(Upgrades.BunkStove)!;
        Assert.Equal(stove.Price, new BarState { Favours = 0 }.PriceOf(stove));
    }

    [Theory]
    [InlineData(21.9, false), InlineData(22, true), InlineData(23.9, true), InlineData(26.5, true), InlineData(27, false), InlineData(36, false)]
    public void Guests_turn_in_late(double hour, bool late) => Assert.Equal(late, Bunkhouse.Bedtime(240 + hour));

    [Fact]
    public void They_get_up_the_next_morning()
    {
        Assert.Equal(54, Bunkhouse.Next(46, Bunkhouse.Dawn));   // at ten in the evening of the second day: six on the third
        Assert.Equal(54, Bunkhouse.Next(50, Bunkhouse.Dawn));   // at two in the night: the same morning
    }

    [Fact]
    public void The_ledger_draws_it_by_itself()
    {
        var view = LedgerView.Of(new BarState(), 0, 0);
        Assert.DoesNotContain(view.Layers(""), l => l.Contains("bunk"));
        if (!Bunkhouse.Ready) { Assert.Empty(view.On(Upgrades.BunkPage)); return; }

        Assert.Equal(["bar-bunk-next"], view.Layers(Upgrades.Bunk));
        Assert.False(view.CanTurnTo(Upgrades.BunkPage));
        var whole = view with { Rows = [.. view.Rows.Select(r => r.Upgrade.Page == Upgrades.BunkPage ? r with { Answer = BarAnswer.AlreadyDone } : r)] };
        Assert.Equal(Upgrades.Bunks.Select(u => $"bar-{u.Id}"), whole.Layers(Upgrades.Bunk));   // nothing of it is next any more
    }
}
