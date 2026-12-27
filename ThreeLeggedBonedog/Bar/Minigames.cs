using System.Reflection;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// PZA's Minigames, when it is installed: it runs the arm wrestling. Asked by name, as the mod does not need it.
/// </summary>
static class Minigames
{
    /// <summary>
    /// Has PZA's Minigames play arm wrestling with everyone of <paramref name="record"/>; false without the mod, or with one before 0.7.4, which
    /// can't take other mods' people. Asked for each world and not at load: a mod's place in the player's list says nothing about ours, and "loadAfter" in
    /// meitou.json would have the game refuse the bar in the wrong order.
    /// </summary>
    public static bool Host(string record, Action<string> log) => Host(AppDomain.CurrentDomain.GetAssemblies(), record, log);

    internal static bool Host(IEnumerable<Assembly> loaded, string record, Action<string> log)
    {
        try
        {
            var api = loaded.Select(a => a.GetType("PZA.CatCrawlers.BarGamesApi", false)).LastOrDefault(t => t is not null);
            var register = api?.GetMethod("RegisterHost", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(string)]);
            bool ok = register?.Invoke(null, [record, "ArmWrestling"]) is true;
            log(ok ? "arm wrestling: with PZA's Minigames" : api is null ? "arm wrestling: needs PZA's Minigames" : register is null
                ? "arm wrestling: needs PZA's Minigames 0.7.4 or newer" : "arm wrestling: PZA's Minigames refused our wrestler");
            return ok;
        }
        catch (Exception e)
        {
            log($"arm wrestling: off ({(e.InnerException ?? e).Message})");
            return false;
        }
    }
}
