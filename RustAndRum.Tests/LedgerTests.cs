using System.Globalization;
using System.Numerics;
using System.Text.Json;
using Meitou.Data.Ui;
using Meitou.Game.Ui;
using RustAndRum.Bar;
using RustAndRum.Ledger;

namespace RustAndRum.Tests;

/// <summary>
/// The ledger as the game's own interface host lays it out: what it says, what its buttons ask for, and that everything stays on the page.
/// </summary>
public sealed class LedgerTests : IDisposable
{
    static readonly string Art = Path.Combine(AppContext.BaseDirectory, "items", "ledger");

    readonly UiHost _host = new();
    readonly LedgerWindow _ledger = new(Art);
    readonly IDisposable _registered;
    readonly List<(LedgerAsk Ask, string Upgrade)> _asked = [];

    public LedgerTests()
    {
        _registered = _host.Register(_ledger);
        _ledger.Ask = (ask, upgrade) => _asked.Add((ask, upgrade));
        _ledger.Open();
    }

    public void Dispose() => _registered.Dispose();

    /// <summary>
    /// The books of a Dive five days old with those upgrades done.
    /// </summary>
    static LedgerView Books(long cats, double now = 24 * 6.5, string start = "", params string[] done)
    {
        var bar = new BarState();
        long free = 1_000_000;
        bar.Buy(ref free);
        bar.StartDive(ref free, 0);
        bar.Advance(24);
        foreach (string id in done)
        {
            Assert.Equal(BarAnswer.Done, bar.Start(id, ref free, 24));
            bar.Rush(ref free, 24);
        }

        bar.Advance(now);
        if (start.Length > 0) Assert.Equal(BarAnswer.Done, bar.Start(start, ref free, now));
        return LedgerView.Of(bar, cats, now);
    }

    IReadOnlyList<UiControl> Arrange(int width = 1920, int height = 1080) =>
        _host.Arrange(UiMode.Faithful, width, height, new UiBindings(), new Dictionary<string, UiRect> { [UiSlots.Overlay] = new(0, 0, width, height) });

    void Click(string name) => Assert.True(_host.Dispatch(Assert.Single(Arrange(), c => c.Name == name)));

    [Fact]
    public void Closed_it_shows_nothing()
    {
        _ledger.View = Books(5_000);
        _ledger.Close();
        Assert.Empty(Arrange());
    }

    [Fact]
    public void The_buttons_ask_for_what_they_say()
    {
        _ledger.View = Books(5_000, done: Upgrades.Junk);
        Click("row-" + Upgrades.Sign);
        Click("button-buy-" + Upgrades.Sign);
        Click("button-till");
        Assert.Equal([(LedgerAsk.Buy, Upgrades.Sign), (LedgerAsk.EmptyTill, "")], _asked);
        Click("button-close");
        Assert.False(_ledger.IsOpen);
    }

    [Fact]
    public void What_cannot_be_paid_cannot_be_pressed()
    {
        _ledger.View = Books(499);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-buy-" + Upgrades.Junk).Enabled);
        Assert.Equal("You are 1 cat short.", _ledger.View.Note(_ledger.View.Picked("")));

        _ledger.View = Books(100_000);
        Assert.Equal("Clear out the junk first.", _ledger.View.Note(_ledger.View.Picked(Upgrades.Table)));
        Click("row-" + Upgrades.Table);
        Assert.False(Assert.Single(Arrange(), c => c.Name == "button-buy-" + Upgrades.Table).Enabled);
    }

    [Fact]
    public void The_drawing_follows_the_books()
    {
        string[] Layers() => [.. Arrange().Select(c => c.Name).Where(n => n.StartsWith("bar-", StringComparison.Ordinal))];

        _ledger.View = Books(5_000);
        Assert.Equal(["bar-shack", "bar-junk-next"], Layers());
        Click("row-" + Upgrades.Lamps);
        Assert.Equal(["bar-shack", "bar-junk", "bar-lamps-next"], Layers());
        _ledger.View = Books(5_000, done: [Upgrades.Junk, Upgrades.Lamps]);
        Assert.Equal(["bar-shack", "bar-lamps", "bar-table-next"], Layers());
        _ledger.View = Books(5_000, done: [.. Upgrades.First.Select(u => u.Id)]);
        Assert.Equal(["bar-shack", "bar-lamps", "bar-table", "bar-sign", "bar-barrels"], Layers());
        Assert.DoesNotContain(Arrange(), c => c.Name.StartsWith("button-buy", StringComparison.Ordinal));
    }

    [Fact]
    public void While_the_crew_works_it_offers_to_finish()
    {
        _ledger.View = Books(5_000, start: Upgrades.Lamps);
        Assert.Equal("The crew is at it. 12 hours to go.", _ledger.View.Note(null));
        Click("button-rush");
        Assert.Equal([(LedgerAsk.Rush, "")], _asked);
    }

    [Theory]
    [InlineData(1280, 720)]
    [InlineData(1920, 1080)]
    [InlineData(3440, 1440)]
    [InlineData(1024, 768)]
    public void Everything_stays_on_its_page(int width, int height)
    {
        foreach (var view in new[] { Books(5_000), Books(12_345_678, 24 * 400, "", Upgrades.Junk), Books(0), Books(5_000, start: Upgrades.Lamps) })
        {
            _ledger.View = view;
            var all = Arrange(width, height);
            var book = Assert.Single(all, c => c.Name == "book").Bounds;
            Assert.True(book.X >= 0 && book.Y >= 0 && all.Max(c => c.Bounds.X + c.Bounds.Width) <= width && book.Y + book.Height <= height);

            // A line of writing starts at its page's margin and ends before the page does; the tabs' lie outside the book.
            float scale = book.Width / 1200, middle = book.X + book.Width / 2;
            foreach (var line in all.Where(c => c.Name.StartsWith('t') && c.Name.Contains('-') && char.IsDigit(c.Name[1])).GroupBy(c => c.Name[..c.Name.IndexOf('-')]))
            {
                float from = line.Min(c => c.Bounds.X), to = line.Max(c => c.Bounds.X + c.Bounds.Width);
                if (from > book.X + 1176 * scale) continue;
                bool left = from < middle;
                Assert.True(to <= book.X + (left ? 566 : 1150) * scale, $"{line.Key} ends at {(to - book.X) / scale:0}");
            }
        }
    }

    [Fact]
    public void Every_word_can_be_written_in_the_ledgers_letters()
    {
        var letters = new Letters(Art);
        Assert.All(Upgrades.First, u => Assert.True(letters.Has(u.Name) && letters.Has(u.Line)));

        var before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fr-FR");
            Assert.True(letters.Has(LedgerView.Number(1_234_567)));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [Fact]
    public void Every_picture_is_there()
    {
        _ledger.View = Books(5_000);
        foreach (string id in Upgrades.First.Select(u => u.Id))
            Assert.All(new[] { $"bar-{id}.png", $"bar-{id}-next.png", $"icon-{id}.png" }, f => Assert.True(File.Exists(Path.Combine(Art, f)), f));
        Assert.All(new[] { "bar-shack.png", "book-stained.jpg", "letters.png" }, f => Assert.True(File.Exists(Path.Combine(Art, f)), f));
    }

    /// <summary>
    /// With LEDGER_PREVIEW naming a folder, writes the laid out pages there for tools/LedgerArt/preview.js to draw. Otherwise does nothing.
    /// </summary>
    [Fact]
    public void Preview()
    {
        if (Environment.GetEnvironmentVariable("LEDGER_PREVIEW") is not { Length: > 0 } folder) return;

        void Save(string name, LedgerView view, string pick = "")
        {
            _ledger.View = view;
            if (pick.Length > 0) Click("row-" + pick);
            var page = Arrange().Select(c => new
            {
                c.Name, c.Bounds.X, c.Bounds.Y, W = c.Bounds.Width, H = c.Bounds.Height, c.Enabled, Properties = c.Properties.ToDictionary(p => p.Key, p => p.Value),
                Fill = new[] { c.Background.X, c.Background.Y, c.Background.Z, c.Background.W },
            });
            File.WriteAllText(Path.Combine(folder, name + ".json"), JsonSerializer.Serialize(page));
        }

        Save("first-day", Books(1_300, 26));
        Save("two-done", Books(14_200, 24 * 6.5, "", Upgrades.Junk, Upgrades.Lamps));
    }
}
