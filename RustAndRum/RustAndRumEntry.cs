using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Construction;
using Meitou.Simulation.Population;
using Meitou.Simulation.Production;
using RustAndRum.Bar;
using RustAndRum.Ledger;

namespace RustAndRum;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: registers what the mod adds (engine docs/modding.md "Registration surface").
/// </summary>
public sealed class RustAndRumEntry : IMod, IModDataPhase
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "rustandrum.mod";

    /// <summary>
    /// The ground kept clear round the bar for what the ledger puts outside.
    /// </summary>
    const float Yard = 320;

    BarSystem? _bar;

    public void EditData(ModDataContext context) => BarRecords.Edit(context);

    public void Initialize(ModContext context)
    {
        WhatsNewWindow.Add(context, context.AddSettings(new RustAndRumSettings()));

        var ledger = new LedgerWindow(Path.Combine(context.Folder, "items", "ledger"));
        context.AddSystem("bar", c =>
        {
            // A new world: the last one's books are no longer true.
            ledger.Close();
            ledger.View = null;
            return _bar = new BarSystem(ledger, context.Log, c.Data, c.Find<ConstructionSystem>(), c.Find<PopulationSystem>(), c.Find<ProductionSystem>(), context.Enqueue);
        }, SystemAnchor.End);
        context.AddUi(ledger);
        // Tick 0 is long run, so an order applies at the next tick.
        void Order(BarOrder order, string upgrade = "") => context.Enqueue(new BarCommand(order, upgrade) { Tick = 0 });
        context.AddUi(new BarPanel(ledger, () => _bar?.Sign, order => Order(order)));
        context.AddDialogueCondition(BarRecords.ForSale, check => check.Matches(check.World.SystemOf<BarSystem>()?.ForSale == true));
        context.AddDialogueEffect(BarRecords.Sold, act => act.World.SystemOf<BarSystem>()?.Sell(act.World));
        context.AddPlacementRule(new PlacementRule { Refuse = Refuse });
        AddTestRows(context, ledger, Order);
        context.Log("loaded");
    }

    /// <summary>
    /// Only the ledger decorates the bar.
    /// </summary>
    string? Refuse(PlacementAsk ask)
    {
        if (_bar?.Sign is not { } bar) return null;
        if (ask.Parent == bar.Site) return "The bar is furnished from its ledger";

        var away = ask.Position - bar.At;
        return ask.Parent is null && away.X * away.X + away.Z * away.Z < Yard * Yard ? "Too close to the bar" : null;
    }

    /// <summary>
    /// The F10 rows the bar is tested with.
    /// </summary>
    static void AddTestRows(ModContext context, LedgerWindow ledger, Action<BarOrder, string> order)
    {
        void Order(BarOrder what, string upgrade = "") => order(what, upgrade);

        ledger.Ask = (ask, upgrade) => Order(ask switch
        {
            LedgerAsk.Buy => BarOrder.Buy,
            LedgerAsk.House => BarOrder.House,
            LedgerAsk.Rush => BarOrder.Rush,
            LedgerAsk.Hire => BarOrder.Hire,
            _ => BarOrder.EmptyTill,
        }, upgrade);
        context.AddDebugCommand("Rust and Rum: open the ledger", _ =>
        {
            if (ledger.View is not { Stage: BarStage.Dive or BarStage.House }) return "The bar isn't open yet: use the row that opens the Dive";
            ledger.Open();
            return "Opened";
        });
        context.AddDebugCommand("Rust and Rum: open the Dive, free", _ => { Order(BarOrder.OpenDive); return "Asked"; });
        context.AddDebugCommand("Rust and Rum: finish the work now, free", _ => { Order(BarOrder.Finish); return "Asked"; });
        context.AddDebugCommand("Rust and Rum: add 30 renown", _ => { Order(BarOrder.Renown); return "Asked"; });
        context.AddDebugCommand("Rust and Rum: give 100,000 cats", _ => { Order(BarOrder.Cats); return "Asked"; });
    }
}
