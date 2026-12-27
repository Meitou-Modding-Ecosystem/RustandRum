using System.Reflection;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// Tells The Wasteland Remembers, when it is installed, which squads are the bar's guests, so that they pass on its rumors. By name only: the mod
/// needs none.
/// </summary>
static class Guestbook
{
    public static bool Announce(string tagPrefix)
    {
        try
        {
            var api = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("LivingWasteland.MeitouMod.WastelandApi")).FirstOrDefault(t => t is not null);
            var host = api?.GetMethod("HostGuests", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(bool), typeof(string)]);
            return host?.Invoke(null, [tagPrefix, true, ThreeLeggedBonedogEntry.Id]) is true;
        }
        catch (Exception e) when (e is TargetInvocationException or NotSupportedException or FileNotFoundException)
        {
            return false;
        }
    }
}
