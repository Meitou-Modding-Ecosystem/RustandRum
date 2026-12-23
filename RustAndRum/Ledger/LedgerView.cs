using System.Globalization;
using RustAndRum.Bar;

namespace RustAndRum.Ledger;

/// <summary>
/// One line of the ledger's list.
/// </summary>
public sealed record LedgerRow(Upgrade Upgrade, BarAnswer Answer);

/// <summary>
/// What the ledger shows: a copy of the books made by the simulation, so that the interface never reads them while a tick runs.
/// </summary>
public sealed record LedgerView(BarStage Stage, long Cats, int Till, int Renown, int Day, IReadOnlyList<LedgerRow> Rows, string Work, double HoursLeft, int RushPrice)
{
    /// <summary>
    /// The books as they stand at game hour <paramref name="now"/>, with <paramref name="cats"/> in the player's purse.
    /// </summary>
    public static LedgerView Of(BarState bar, long cats, double now) => new(bar.Stage, cats, bar.Till, bar.Renown, bar.Day(now),
        [.. Upgrades.First.Select(u => new LedgerRow(u, bar.CanStart(u.Id, cats)))], bar.Work, Math.Max(0, bar.WorkUntil - now), bar.RushPrice);

    /// <summary>
    /// Whether <paramref name="id"/> is done.
    /// </summary>
    public bool Has(string id) => Rows.Any(r => r.Upgrade.Id == id && r.Answer == BarAnswer.AlreadyDone);

    /// <summary>
    /// The row shown as picked: the player's pick while it isn't done, else the first that isn't; null with all done.
    /// </summary>
    public LedgerRow? Picked(string pick) =>
        Rows.FirstOrDefault(r => r.Upgrade.Id == pick && r.Answer != BarAnswer.AlreadyDone) ??
        Rows.FirstOrDefault(r => r.Upgrade.Id == Work) ??
        Rows.FirstOrDefault(r => r.Answer != BarAnswer.AlreadyDone);

    /// <summary>
    /// The line under the list: what the crew is doing, or what the picked upgrade takes or lacks.
    /// </summary>
    public string Note(LedgerRow? picked)
    {
        if (Work.Length > 0)
        {
            int hours = (int)Math.Ceiling(HoursLeft);
            return $"The crew is at it. {(hours <= 1 ? "Nearly done" : $"{hours} hours to go")}.";
        }

        return picked switch
        {
            null => "That is everything on this page.",
            { Answer: BarAnswer.NeedsAnother } => $"{Upgrades.Find(picked.Upgrade.After)!.Name} first.",
            { Answer: BarAnswer.TooDear } when picked.Upgrade.Price - Cats == 1 => "You are 1 cat short.",
            { Answer: BarAnswer.TooDear } => $"You are {Number(picked.Upgrade.Price - Cats)} cats short.",
            { Upgrade.Hours: 12 } => $"Ready in half a day. Adds {picked.Upgrade.Renown} renown.",
            _ => $"Ready in {picked.Upgrade.Hours:0} hours. Adds {picked.Upgrade.Renown} renown.",
        };
    }

    /// <summary>
    /// A number as the ledger writes it, whatever the machine's language: its letters are only those of the picture.
    /// </summary>
    public static string Number(long number) => number.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>
    /// The page's last line: how far the next pages are.
    /// </summary>
    public string Ahead => (BarState.PagesRenown - Renown) switch
    {
        <= 0 => "The bar has a name for itself. More to buy is on its way.",
        1 => "One more renown opens the counter, seating and outside.",
        var n => $"{n} more renown opens the counter, seating and outside.",
    };
}
