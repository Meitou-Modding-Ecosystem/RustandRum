using Meitou.Game.Ui;
using Meitou.Simulation;
using RustAndRum.Ledger;

namespace RustAndRum.Bar;

/// <summary>
/// The bar's lines in its building's panel: the note on the door, the repairs, the ledger.
/// </summary>
sealed class BarPanel(LedgerWindow ledger, Func<BarSign?> sign, Action<BarOrder> ask) : IUiExtension
{
    public string Id => "rust-and-rum-panel";

    public void Register(UiRegistration registration) => registration.AddBuildingActions(context =>
    {
        if (sign() is not { } bar || context.Building.SiteId != bar.Site || ledger.View is not { } view) return [];

        return Lines(view, bar.HalenDead).Select(l => new UiBuildingAction(l.Caption, l.Tip, () =>
        {
            if (l.Order is { } order) ask(order);
            else ledger.Open();
        }) { Priority = 10 });
    });

    /// <summary>
    /// The lines for the bar as it is; one without an order opens the ledger.
    /// </summary>
    internal static IEnumerable<(string Caption, string Tip, BarOrder? Order)> Lines(LedgerView view, bool halenDead) => view.Stage switch
    {
        BarStage.ForSale when halenDead => [($"Buy the bar ({BarState.WreckPrice:N0} cats)", "The note on the door still names the price.", BarOrder.Wreck)],
        BarStage.ForSale => [],
        BarStage.Wreck when view.Work.Length == 0 => [($"Repair the bar ({BarState.DivePrice:N0} cats)", "A crew turns the wreck into a working bar in a day.", BarOrder.Dive)],
        BarStage.Wreck => [($"Finish it now ({view.RushPrice:N0} cats)", $"The crew needs {Math.Ceiling(view.HoursLeft):0} more hours. Pay them the full price again and they will be done at once.", BarOrder.Rush)],
        _ => [("Open the ledger", "The bar's books: the till, and what the place could do with.", null)],
    };
}
