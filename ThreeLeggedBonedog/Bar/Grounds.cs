using System.Numerics;
using Meitou.Content;
using Meitou.Data.Textures;
using Meitou.Data.World;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// A worn track on the ground, in the building's own measure: its line, and how worn it is at its start and its end (0 to 1).
/// </summary>
/// <param name="Boarded">How much of it, from its start, has boards laid over the mud.</param>
/// <param name="Thinning">Whether its boards lie further and further apart, for a track that ends nowhere in particular.</param>
readonly record struct Track(IReadOnlyList<Vector2> Line, float From, float To, float Boarded = 0, bool Thinning = false)
{
    /// <summary>
    /// The ends of each board, all alike and about <paramref name="length"/> long, with a step of mud between them.
    /// </summary>
    public IReadOnlyList<(Vector2 From, Vector2 To)> Boards(float length)
    {
        if (Thinning)
        {
            List<(Vector2, Vector2)> thin = [];
            float end = MathF.Min(Boarded, Length(Line)), gap = 4;
            for (float from = 2; from + length <= end; from += length + gap)
            {
                thin.Add((Along(from), Along(from + length - 4)));
                if (thin.Count > 2) gap = gap * 2 + 12;
            }
            return thin;
        }

        int count = Boarded <= 0 ? 0 : Math.Max(1, (int)MathF.Round(Boarded / length));
        var boards = new (Vector2, Vector2)[count];
        for (int i = 0; i < count; i++) boards[i] = (Along(Boarded * i / count + 2), Along(Boarded * (i + 1) / count - 2));
        return boards;
    }

    static float Length(IReadOnlyList<Vector2> line) => line.Skip(1).Select((p, i) => Vector2.Distance(line[i], p)).Sum();

    /// <summary>
    /// The first <paramref name="length"/> of <paramref name="line"/>, its corners rounded a little: feet don't turn on a point.
    /// </summary>
    public static IReadOnlyList<Vector2> Trodden(IReadOnlyList<Vector2> line, float length)
    {
        const float corner = 22;
        List<Vector2> round = [line[0]];
        for (int i = 1; i < line.Count - 1; i++)
        {
            Vector2 Towards(Vector2 to) => line[i] + (to - line[i]) * MathF.Min(0.4f, corner / MathF.Max(1, Vector2.Distance(line[i], to)));
            round.AddRange([Towards(line[i - 1]), Towards(line[i + 1])]);
        }
        round.Add(line[^1]);

        List<Vector2> cut = [round[0]];
        for (int i = 1; i < round.Count; i++)
        {
            float step = Vector2.Distance(round[i - 1], round[i]);
            if (step >= length)
            {
                cut.Add(Vector2.Lerp(round[i - 1], round[i], length / step));
                break;
            }

            length -= step;
            cut.Add(round[i]);
        }
        return cut;
    }

    Vector2 Along(float gone)
    {
        for (int i = 1; i < Line.Count; i++)
        {
            float step = Vector2.Distance(Line[i - 1], Line[i]);
            if (gone <= step) return Vector2.Lerp(Line[i - 1], Line[i], gone / step);

            gone -= step;
        }
        return Line[^1];
    }
}

/// <summary>
/// The ground round a bar: no trees where its buildings stand, and worn tracks to them. The game grows trees without a look at what the player
/// builds, but never on a road: the least weight of road the map can hold, far too little to see, keeps them off and leaves the grass. The tracks are
/// the same road, laid on heavier. The save keeps the patch, and takes it along without the mod.
/// </summary>
static class Grounds
{
    /// <summary>
    /// How far from a track's middle its wear reaches. The map has a sample every 36 units: wearing each by how near the line it lies, and not all
    /// alike, draws a track narrower than a sample, and one that bends.
    /// </summary>
    const float Reach = 42;

    /// <summary>
    /// A swamp's grass, for ground that could not be read.
    /// </summary>
    const uint Unread = 0xB4;

    /// <summary>
    /// The patch for a bar at <paramref name="at"/> turned by <paramref name="yaw"/>, over the ground <paramref name="ground"/> gives for a column and row of the map.
    /// </summary>
    public static MapPatch Under(string id, Vector3 at, float yaw, IReadOnlyList<(Vector2 From, Vector2 To)> parts, IReadOnlyList<Track> tracks, Func<int, int, uint?> ground,
        IReadOnlyList<Vector2>? stems = null)
    {
        float cell = MapPatch.SampleSize(MapKind.Paint);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        var wear = new Dictionary<(int Column, int Row), float>();
        Vector2 Out(Vector2 local) => Flat(at + Vector3.Transform(new(local.X, 0, local.Y), turn));
        foreach (var (from, to) in parts)
        {
            // Close enough together that no sample is stepped over but by a corner.
            int across = (int)MathF.Ceiling((to.X - from.X) / (cell / 4)), along = (int)MathF.Ceiling((to.Y - from.Y) / (cell / 4));
            for (int i = 0; i <= across; i++)
                for (int k = 0; k <= along; k++)
                {
                    var p = Out(new(float.Lerp(from.X, to.X, (float)i / across), float.Lerp(from.Y, to.Y, (float)k / along)));
                    wear.TryAdd(MapPatch.ToSample(MapKind.Paint, p.X, p.Y), 0);
                }
        }

        // A plant further off than this does not reach the bar: it is some other spot's.
        foreach (var stem in stems ?? [])
            if (Vector2.Distance(stem, Flat(at)) < 900) wear.TryAdd(MapPatch.ToSample(MapKind.Paint, stem.X, stem.Y), 0);

        foreach (var track in tracks)
        {
            float length = 0, gone = 0;
            for (int i = 1; i < track.Line.Count; i++) length += Vector2.Distance(track.Line[i - 1], track.Line[i]);
            for (int i = 1; i < track.Line.Count; i++)
            {
                Vector2 a = Out(track.Line[i - 1]), b = Out(track.Line[i]);
                float step = Vector2.Distance(a, b);
                if (step <= 0) continue;

                var low = MapPatch.ToSample(MapKind.Paint, MathF.Min(a.X, b.X) - Reach, MathF.Min(a.Y, b.Y) - Reach);
                var high = MapPatch.ToSample(MapKind.Paint, MathF.Max(a.X, b.X) + Reach, MathF.Max(a.Y, b.Y) + Reach);
                for (int c = low.Column; c <= high.Column; c++)
                    for (int r = low.Row; r <= high.Row; r++)
                    {
                        var p = Middle(c, r);
                        float share = Math.Clamp(Vector2.Dot(p - a, b - a) / (step * step), 0, 1);
                        float near = 1 - Vector2.Distance(p, Vector2.Lerp(a, b, share)) / Reach;
                        float worn = near * float.Lerp(track.From, track.To, (gone + share * step) / length);
                        if (worn > 1 / 255f) wear[(c, r)] = MathF.Max(worn, wear.GetValueOrDefault((c, r)));
                    }
                gone += step;
            }
        }

        int column = wear.Keys.Min(c => c.Column), row = wear.Keys.Min(c => c.Row);
        int columns = wear.Keys.Max(c => c.Column) - column + 1, rows = wear.Keys.Max(c => c.Row) - row + 1;
        var samples = new uint[columns * rows];
        var owned = new bool[samples.Length];
        foreach (var ((c, r), worn) in wear) (samples[(r - row) * columns + c - column], owned[(r - row) * columns + c - column]) = (Worn(ground(c, r) ?? Unread, worn), true);
        return new(MapKind.Paint, id, column, row, columns, rows, samples, owned);
    }

    /// <summary>
    /// <paramref name="ground"/> trodden by <paramref name="worn"/>: that much road, and the grass thinner by it. What road there was stays.
    /// </summary>
    static uint Worn(uint ground, float worn)
    {
        uint Thinner(int shift) => (uint)((ground >> shift & 0xFF) * Math.Clamp(1 - 1.3f * worn, 0, 1)) << shift;
        return Thinner(0) | Thinner(8) | ground & 0xFF0000 | Math.Max(ground >> 24, Math.Max(1, (uint)(worn * 255))) << 24;
    }

    static Vector2 Flat(Vector3 p) => new(p.X, p.Z);

    /// <summary>
    /// How long a board is, and the game's own walkboard it is made of: its length, half its width to each side, and how high its planks are.
    /// </summary>
    public const float BoardLength = 62;
    const float ModelLength = 222, Narrower = 0.36f, Flatter = 0.3f, ModelTop = 7, Above = 1.5f, Lifted = 4;

    /// <summary>
    /// Where the boards of <paramref name="tracks"/> lie, each from the height of the ground at its one end to that at its other, and lifted over what
    /// rises between them, though never so far that whoever walks there wades in it.
    /// </summary>
    public static Matrix4x4[] Boards(Vector3 at, float yaw, IReadOnlyList<Track> tracks, Func<float, float, float> height)
    {
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        Vector3 Out(Vector2 local)
        {
            var p = at + Vector3.Transform(new(local.X, 0, local.Y), turn);
            return p with { Y = height(p.X, p.Z) + Above - ModelTop * Flatter };
        }
        // Where two tracks meet one board is enough.
        List<(Vector2 From, Vector2 To)> laid = [];
        foreach (var board in tracks.SelectMany(t => t.Boards(BoardLength)))
            if (laid.All(l => Vector2.Distance(l.From + l.To, board.From + board.To) / 2 > BoardLength * 0.4f)) laid.Add(board);
        return [.. laid.Select(b =>
        {
            Vector3 from = Out(b.From), way = Out(b.To) - from;
            float over = 0;
            for (int i = 1; i < 8; i++)
            {
                float share = i / 8f;
                over = MathF.Max(over, Out(Vector2.Lerp(b.From, b.To, share)).Y - from.Y - way.Y * share);
            }
            from.Y += MathF.Min(over, Lifted);
            var facing = Quaternion.CreateFromYawPitchRoll(MathF.Atan2(way.X, way.Z), -MathF.Atan2(way.Y, MathF.Sqrt(way.X * way.X + way.Z * way.Z)), 0);
            return Matrix4x4.CreateScale(Narrower, Flatter, way.Length() / ModelLength) * Matrix4x4.CreateFromQuaternion(facing) * Matrix4x4.CreateTranslation(from);
        })];
    }

    static Vector2 Middle(int column, int row)
    {
        float cell = MapPatch.SampleSize(MapKind.Paint), edge = MapPatch.GridSize(MapKind.Paint) * cell / 2;
        return new((column + 0.5f) * cell - edge, (row + 0.5f) * cell - edge);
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

    /// <summary>
    /// The game's own ground within <paramref name="reach"/> of <paramref name="at"/>, read from the player's install (or a mod that brings its own
    /// map); null for a sample that could not be read. Slow: each tile is a picture of a megapixel.
    /// </summary>
    public static Func<int, int, uint?> Read(Vector3 at, float reach, Action<string> log)
    {
        const int side = 1024;
        var tiles = new Dictionary<(int X, int Z), byte[]>();
        try
        {
            if (GameInstall.Locate() is { } install)
                foreach (var (x, z) in new[] { (-reach, -reach), (-reach, reach), (reach, -reach), (reach, reach) })
                {
                    var (column, row) = MapPatch.ToSample(MapKind.Paint, at.X + x, at.Z + z);
                    var tile = (X: column / side, Z: row / side);
                    if (tiles.ContainsKey(tile)) continue;

                    var image = TextureLoader.LoadImage(File.ReadAllBytes(TerrainMaps.OverlayTile(install, TerrainMaps.OverlayKind, tile.X, tile.Z)));
                    if (image is { Width: side, Height: side }) tiles[tile] = image.Pixels;
                }
        }
        catch (Exception e) when (e is not OutOfMemoryException) { log($"the ground could not be read: {e.GetType().Name}"); }

        return (column, row) => tiles.TryGetValue((column / side, row / side), out byte[]? rgba) ? BitConverter.ToUInt32(rgba, (row % side * side + column % side) * 4) : null;
    }
}
