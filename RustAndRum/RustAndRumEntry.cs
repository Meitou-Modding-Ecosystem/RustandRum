using GutenStructure.WhatsNew;
using Meitou.Modding;
using Meitou.Simulation;
using RustAndRum.Bar;
using RustAndRum.Ledger;

namespace RustAndRum;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: registers what the mod adds (engine docs/modding.md "Registration surface").
/// </summary>
public sealed class RustAndRumEntry : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "rustandrum.mod";

    public void Initialize(ModContext context)
    {
        WhatsNewWindow.Add(context, context.AddSettings(new RustAndRumSettings()));

        var ledger = new LedgerWindow(Path.Combine(context.Folder, "items", "ledger"));
        context.AddSystem("bar", _ =>
        {
            // A new world: the last one's books are no longer true.
            ledger.Close();
            ledger.View = null;
            return new BarSystem(ledger, context.Log);
        }, SystemAnchor.End);
        context.AddUi(ledger);
        AddTestRows(context, ledger);
        context.Log("loaded");
    }

    /// <summary>
    /// The F10 rows the ledger is opened and tested with until the bar stands in the world.
    /// </summary>
    static void AddTestRows(ModContext context, LedgerWindow ledger)
    {
        // Tick 0 is long run, so an order applies at the next tick.
        void Order(BarOrder order, string upgrade = "") => context.Enqueue(new BarCommand(order, upgrade) { Tick = 0 });

        ledger.Ask = (ask, upgrade) => Order(ask switch
        {
            LedgerAsk.Buy => BarOrder.Buy,
            LedgerAsk.House => BarOrder.House,
            LedgerAsk.Rush => BarOrder.Rush,
            _ => BarOrder.EmptyTill,
        }, upgrade);
        context.AddDebugCommand("Rust and Rum: open the ledger", _ =>
        {
            if (ledger.View is not { Stage: BarStage.Dive or BarStage.House }) return "The bar isn't open yet: use the row that opens the Dive";
            ledger.Open();
            return "Opened";
        });
        context.AddDebugCommand("Rust and Rum: open the Dive, free", _ => { Order(BarOrder.OpenDive); return "Asked"; });
        context.AddDebugCommand("Rust and Rum: add 30 renown", _ => { Order(BarOrder.Renown); return "Asked"; });
        context.AddDebugCommand("Rust and Rum: give 100,000 cats", _ => { Order(BarOrder.Cats); return "Asked"; });
    }
}
