using Meitou.Modding;
using Meitou.Simulation;
using RustAndRum.Ledger;

namespace RustAndRum.Bar;

/// <summary>
/// The ledger's requests on their way to the simulation. The last three orders are the F10 menu's, for testing.
/// </summary>
sealed record BarCommand(BarOrder Order, string Upgrade = "") : SimCommand;

enum BarOrder
{
    Buy,
    House,
    Rush,
    EmptyTill,
    Cats,
    OpenDive,
    Renown,
}

/// <summary>
/// The bar in the running game: keeps its books by the game's clock, takes the ledger's orders and saves with the game. The building itself is
/// not placed yet.
/// </summary>
sealed class BarSystem(LedgerWindow ledger, Action<string> log) : ITickSystem, IModSaveData
{
    BarState _bar = new();

    public string Name => "rust-and-rum";

    internal BarState Books => _bar;

    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
            if (command is BarCommand order) Take(world, order);
    }

    void Take(World world, BarCommand command)
    {
        long cats = world.Player.Money;
        double now = world.GameHours;
        BarAnswer answer;
        switch (command.Order)
        {
            case BarOrder.Buy:
                answer = _bar.Start(command.Upgrade, ref cats, now);
                break;
            case BarOrder.House:
                answer = _bar.StartHouse(ref cats, now);
                break;
            case BarOrder.Rush:
                string work = _bar.Work;
                answer = _bar.Rush(ref cats, now);
                if (answer == BarAnswer.Done) Finished(world, work);
                break;
            case BarOrder.EmptyTill:
                int taken = _bar.EmptyTill();
                cats += taken;
                answer = BarAnswer.Done;
                break;
            case BarOrder.Cats:
                cats += 100_000;
                answer = BarAnswer.Done;
                break;
            case BarOrder.Renown:
                _bar.Give(BarState.HouseRenown);
                answer = BarAnswer.Done;
                break;
            case BarOrder.OpenDive:
                answer = OpenDive(now);
                break;
            default:
                return;
        }

        long spent = world.Player.Money - cats;
        world.Player.Money = cats;
        log($"{command.Order} {command.Upgrade}: {answer}, {spent} cats spent, {cats} left");
        Publish(world);
    }

    /// <summary>
    /// The F10 row: the whole way to an open Dive at once, without paying.
    /// </summary>
    BarAnswer OpenDive(double now)
    {
        long free = BarState.WreckPrice + BarState.DivePrice;
        if (_bar.Buy(ref free) is var bought && bought != BarAnswer.Done) return bought;

        _bar.StartDive(ref free, now - BarState.DiveHours);
        _bar.Advance(now);
        return BarAnswer.Done;
    }

    public void SlowWorld(World world)
    {
        if (world.Tick % 30 != 0) return;

        foreach (string work in _bar.Advance(world.GameHours)) Finished(world, work);
        Publish(world);
    }

    void Finished(World world, string work)
    {
        world.Post(work switch
        {
            BarState.RaiseDive => "The bar is open.",
            BarState.RaiseHouse => "The House is open.",
            _ => $"{Upgrades.Find(work)?.Name ?? work}: done.",
        });
        log($"finished {work}; renown {_bar.Renown}, till {_bar.Till}");
    }

    /// <summary>
    /// Hands the ledger a new copy of the books when something in them changed.
    /// </summary>
    void Publish(World world)
    {
        var view = LedgerView.Of(_bar, world.Player.Money, world.GameHours);
        view = view with { HoursLeft = Math.Ceiling(view.HoursLeft) };
        if (ledger.View?.Same(view) == true) return;

        ledger.View = view;
    }

    public void Write(Stream stream) => _bar.Write(stream);

    public void Read(Stream stream)
    {
        _bar = BarState.Read(stream);
        ledger.View = null;
    }
}
