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

    /// <summary>
    /// The name on the job's "From the mod ..." line, which also owns the job.
    /// </summary>
    const string Source = "The Three-Legged Bonedog";

    /// <summary>
    /// Shows <paramref name="job"/> in The Wasteland Remembers' Jobs tab under <paramref name="id"/>, in place of the one before it; null takes it off. It is
    /// only shown there. False while it won't take it yet, as in the first moments of a loaded game: ask again.
    /// </summary>
    public static bool Job(string id, string place, Ledger.GangJob? job)
    {
        try
        {
            string name = job is null ? "CloseJob" : "PostJob";
            string[] says = job is null ? [id, Source] : [id, job.Title, job.Giver, place, job.Objective, job.Reward, Source];
            // Without the mod, or with one from before it had these, there is nothing to ask again for.
            if (Api()?.GetMethod(name, BindingFlags.Public | BindingFlags.Static, [.. says.Select(_ => typeof(string))]) is not { } method) return true;
            // One it doesn't have needs no taking off.
            return method.Invoke(null, [.. says]) is true || job is null;
        }
        catch (Exception e) when (e is TargetInvocationException or NotSupportedException or FileNotFoundException)
        {
            return true;
        }
    }

    static Type? Api() => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("LivingWasteland.MeitouMod.WastelandApi")).FirstOrDefault(t => t is not null);
}
