using System.Reflection;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// Tells The Wasteland Remembers, when it is installed, which squads are the bar's guests, so that they pass on its rumors. By name only: the mod
/// needs none.
/// </summary>
static class Guestbook
{
    public static bool Announce(string tagPrefix, bool talks = true)
    {
        try
        {
            var host = Api()?.GetMethod("HostGuests", BindingFlags.Public | BindingFlags.Static, [typeof(string), typeof(bool), typeof(string)]);
            return host?.Invoke(null, [tagPrefix, talks, ThreeLeggedBonedogEntry.Id]) is true;
        }
        catch (Exception e) when (e is TargetInvocationException or NotSupportedException or FileNotFoundException)
        {
            return false;
        }
    }

    /// <summary>
    /// Writes a line to the squad's History, which The Wasteland Remembers keeps.
    /// </summary>
    public static void Note(string line)
    {
        try
        {
            Api()?.GetMethod("Note", BindingFlags.Public | BindingFlags.Static, [typeof(string)])?.Invoke(null, [line]);
        }
        catch (Exception e) when (e is TargetInvocationException or NotSupportedException or FileNotFoundException) { }
    }

    static Type? Api() => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("LivingWasteland.MeitouMod.WastelandApi")).FirstOrDefault(t => t is not null);
}
