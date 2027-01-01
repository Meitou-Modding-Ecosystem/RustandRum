using System.Numerics;
using Meitou.Data.World;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// The ground a bar keeps free of trees. The game grows them without a look at what the player builds, but never on a road: the least
/// weight of road the map can hold, far too little to see, keeps them off. The save keeps the patch, and takes it along without the mod.
/// </summary>
static class Clearing
{
    /// <summary>
    /// Road weight 1 of 255, and no grass.
    /// </summary>
    const uint Kept = 0x01000000;

    /// <summary>
    /// The patch under <paramref name="parts"/> of a bar at <paramref name="at"/> turned by <paramref name="yaw"/>: every sample of the map any of them reaches into.
    /// </summary>
    public static MapPatch Under(string id, Vector3 at, float yaw, IReadOnlyList<(Vector2 From, Vector2 To)> parts)
    {
        float cell = MapPatch.SampleSize(MapKind.Paint);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        var cells = new HashSet<(int Column, int Row)>();
        foreach (var (from, to) in parts)
        {
            // Close enough together that no sample is stepped over but by a corner.
            int across = (int)MathF.Ceiling((to.X - from.X) / (cell / 4)), along = (int)MathF.Ceiling((to.Y - from.Y) / (cell / 4));
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= along; k++)
                {
                    var p = at + Vector3.Transform(new(float.Lerp(from.X, to.X, (float)i / across), 0, float.Lerp(from.Y, to.Y, (float)k / along)), turn);
                    cells.Add(MapPatch.ToSample(MapKind.Paint, p.X, p.Z));
                }
        }

        int column = cells.Min(c => c.Column), row = cells.Min(c => c.Row), columns = cells.Max(c => c.Column) - column + 1, rows = cells.Max(c => c.Row) - row + 1;
        var samples = new uint[columns * rows];
        var owned = new bool[samples.Length];
        foreach (var (c, r) in cells) (samples[(r - row) * columns + c - column], owned[(r - row) * columns + c - column]) = (Kept, true);
        return new(MapKind.Paint, id, column, row, columns, rows, samples, owned);
    }

    /// <summary>
    /// Whether <paramref name="there"/>, the patch a save brought or an earlier look set, already covers what <paramref name="wanted"/> does.
    /// </summary>
    public static bool Same(MapPatch? there, MapPatch wanted)
    {
        if (there is null || (there.Column0, there.Row0, there.Columns, there.Rows) != (wanted.Column0, wanted.Row0, wanted.Columns, wanted.Rows)) return false;

        for (int r = 0; r < wanted.Rows; r++)
            for (int c = 0; c < wanted.Columns; c++)
            {
                bool want = wanted.TryGet(wanted.Column0 + c, wanted.Row0 + r, out uint a), has = there.TryGet(wanted.Column0 + c, wanted.Row0 + r, out uint b);
                if (want != has || want && a != b) return false;
            }
        return true;
    }
}
