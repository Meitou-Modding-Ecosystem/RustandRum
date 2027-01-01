using System.Collections;
using System.Numerics;
using System.Reflection;
using Meitou.Simulation.Combat;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// Says whom a turret aims at, and turns it back to the front. The game leaves one pointing at whatever it last aimed at, and has no public way to set that point, so this
/// reaches for it by name; where a later game calls it something else, the turret stays as it is and nothing breaks.
/// </summary>
sealed class TurretRest(Action<string> log)
{
    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    static readonly PropertyInfo? States = typeof(CombatSystem).GetProperty("TurretStates", Any);
    static readonly Type? State = typeof(CombatSystem).Assembly.GetType("Meitou.Simulation.Combat.TurretState");
    static readonly FieldInfo? Key = State?.GetField("Key", Any), Aim = State?.GetField("Aim", Any), Target = State?.GetField("Target", Any);

    /// <summary>
    /// Whether this game has all it needs.
    /// </summary>
    public static bool Known => States is not null && Key?.FieldType == typeof(string) && Aim?.FieldType == typeof(Vector3?) && Target?.FieldType == typeof(int);

    bool _said;

    object? Of(CombatSystem combat, string key)
    {
        if (!Known) { if (!_said) { _said = true; log("this game keeps its turrets otherwise: the crossbow stays as it was last aimed"); } return null; }

        foreach (object? state in (IEnumerable)States!.GetValue(combat)!) if (state is not null && (string?)Key!.GetValue(state) == key) return state;
        return null;
    }

    /// <summary>
    /// The slot of whoever the turret aims at now, -1 for nobody.
    /// </summary>
    public int TargetOf(CombatSystem combat, string key) => Of(combat, key) is { } state ? (int)Target!.GetValue(state)! : -1;

    /// <summary>
    /// Has the turret at <paramref name="at"/> aim level along <paramref name="yaw"/>: it turns there as fast as it turns to anything. False when it does already, or has never aimed.
    /// </summary>
    public bool Ahead(CombatSystem combat, string key, Vector3 at, float yaw)
    {
        if (Of(combat, key) is not { } state || Aim!.GetValue(state) is not Vector3 last) return false;

        // Level with the barrel, and far enough off for its height not to matter.
        var ahead = at + new Vector3(MathF.Sin(yaw) * Far, Barrel, MathF.Cos(yaw) * Far);
        if (Vector3.DistanceSquared(last, ahead) < 1) return false;

        Aim.SetValue(state, (Vector3?)ahead);
        return true;
    }

    const float Far = 2000, Barrel = 12;
}
