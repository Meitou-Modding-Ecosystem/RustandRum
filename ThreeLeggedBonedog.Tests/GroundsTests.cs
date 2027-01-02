using System.Numerics;
using Meitou.Data.World;
using ThreeLeggedBonedog.Bar;
using Xunit;

namespace ThreeLeggedBonedog.Tests;

public class GroundsTests
{
    const uint Grass = 0x002050C8;
    static readonly Vector3 At = new(51234, 120, -20345);
    static readonly HashSet<string> None = [], Watch = [Upgrades.Watch], Both = [Upgrades.Watch, Upgrades.Bunk];

    static readonly Vector2[] Ahead = [new(8, 215), new(8, 1000)];

    static MapPatch Patch(float yaw, IReadOnlySet<string> built, bool read = true) =>
        Grounds.Under("ground-rot", At, yaw, BarPlace.Rot.Shape.Treeless(built), BarPlace.Rot.Shape.Tracks(built, Ahead, 0.9f), (_, _) => read ? Grass : null);

    static uint? There(MapPatch patch, float yaw, float x, float z)
    {
        var p = At + Vector3.Transform(new(x, 0, z), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        var (c, r) = MapPatch.ToSample(MapKind.Paint, p.X, p.Z);
        return patch.TryGet(c, r, out uint v) ? v : null;
    }

    /// <summary>
    /// No tree grows under what stands, whichever way the bar faces; what is not built yet stays wild, and the grass behind the bar is left.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(0.7f)]
    [InlineData(-2.4f)]
    public void Trees_keep_off_what_is_built_and_no_more(float yaw)
    {
        var shape = BarPlace.Rot.Shape;
        var (tower, crossbow, _) = shape.Watch!.Value;
        var post = new[] { (tower.X, tower.Z), (tower.X + crossbow.X, tower.Z + crossbow.Z), (tower.X - 64, tower.Z - 55), (tower.X - 60, tower.Z + 58) };
        var bunk = (shape.Bunk.House.X, shape.Bunk.House.Z);
        MapPatch bare = Patch(yaw, None), all = Patch(yaw, Both);
        Assert.Equal(Grass | 0x01000000, There(bare, yaw, 0, -60));
        Assert.Null(There(bare, yaw, tower.X - 64, tower.Z + 50));
        Assert.Null(There(bare, yaw, bunk.X + 60, bunk.Z));
        foreach (var (x, z) in post) Assert.True(There(Patch(yaw, Watch), yaw, x, z) >> 24 > 0, $"{x}, {z}");
        Assert.True(There(all, yaw, bunk.X, bunk.Z) >> 24 > 0);
        foreach (var (x, z) in new[] { (-300f, 0f), (0f, -250f), (600f, 0f), (0f, 800f) }) Assert.Null(There(all, yaw, x, z));
    }

    /// <summary>
    /// The track is worn in the middle and thins the grass there, runs out on the way to town, and each building has its own once it is built.
    /// </summary>
    [Fact]
    public void Tracks_lead_to_what_is_built_and_run_out()
    {
        uint Worn(MapPatch p, float x, float z) => (There(p, 0, x, z) ?? 0) >> 24;
        MapPatch bare = Patch(0, None), all = Patch(0, Both);
        Assert.True(Worn(bare, 3, 180) > 60);
        Assert.True((There(bare, 0, 3, 180) & 0xFF) < (Grass & 0xFF));
        Assert.True(Worn(bare, 8, 600) < Worn(bare, 3, 180) / 2);
        Assert.Equal(0u, Worn(bare, 8, 850));
        var foot = BarPlace.Rot.Shape.Bunk.Foot;
        Assert.True(Worn(bare, foot.X, foot.Y) == 0 && Worn(all, foot.X, foot.Y) > 20);
    }

    /// <summary>
    /// Boards lie end to end along the tracks with their planks just over the mud, sloping with it, and each building brings its own.
    /// </summary>
    [Fact]
    public void Boards_lie_on_the_ground_along_the_tracks()
    {
        static float Hill(float x, float z) => 100 + (x - At.X) * 0.1f;
        Matrix4x4[] Lay(IReadOnlySet<string> built) => Grounds.Boards(At, 0.7f, BarPlace.Rot.Shape.Tracks(built, Ahead, 0.9f), Hill);
        Assert.Equal((5, 7, 11), (Lay(None).Length, Lay(Watch).Length, Lay(Both).Length));
        foreach (var board in Lay(Both))
            foreach (float along in new[] { 0f, 111, 222 })
            {
                var plank = Vector3.Transform(new(0, 7, along), board);
                Assert.InRange(plank.Y - Hill(plank.X, plank.Z), 1f, 2f);
            }
    }

    /// <summary>
    /// The track to the town goes the way there is to walk, and its boards lie further and further apart until there are none; with no way there is
    /// none to follow.
    /// </summary>
    [Fact]
    public void The_track_to_the_town_follows_the_way_and_thins_out()
    {
        Vector2[] round = [new(8, 215), new(208, 215), new(208, 900)];
        var track = BarPlace.Rot.Shape.Tracks(None, round, 0.9f)[0];
        var boards = track.Boards(Grounds.BoardLength);
        var gaps = boards.Zip(boards.Skip(1), (a, b) => Vector2.Distance(a.To, b.From)).ToList();
        Assert.True(gaps[^1] > 50 && gaps.Zip(gaps.Skip(1)).All(g => g.Second > g.First - 2), string.Join(" ", gaps));
        Assert.True(boards[^1].To.X > 200 && boards[^1].To.Y > 300);
        Assert.Single(BarPlace.Rot.Shape.Tracks(None, [], 0.9f)[0].Boards(Grounds.BoardLength));
    }

    [Fact]
    public void A_patch_the_save_brought_is_not_laid_again()
    {
        var patch = Patch(0.7f, Watch);
        Assert.True(Grounds.Same(patch.WithId("mod/ground-rot"), Patch(0.7f, Watch)));
        Assert.False(Grounds.Same(patch, Patch(0.7f, Both)));
        Assert.False(Grounds.Same(null, patch));
        Assert.Empty(BarPlace.Hub.Shape.Treeless(Both));
    }

    /// <summary>
    /// Without the game's own map (moved, or not readable) it is grass all the same, and never bare.
    /// </summary>
    [Fact]
    public void Ground_that_could_not_be_read_keeps_its_grass() => Assert.Equal(0x010000B4u, There(Patch(0, None, read: false), 0, 0, -60));

    [Fact]
    public void The_game_still_has_what_turns_the_crossbow_back() => Assert.True(TurretRest.Known);

    [Fact]
    public void A_plant_that_reaches_over_the_bar_is_kept_off_at_its_stem_and_one_of_another_spot_is_left_alone()
    {
        Vector3 at = new(-38704, 100, 32533);
        Vector2 near = new(-38415, 31890), far = new(-38717, 29493);
        var patch = Grounds.Under("t", at, 3.4f, [(new(-50, -50), new(50, 50))], [], (_, _) => 0x00FF00FF, [near, far]);
        var (c, r) = MapPatch.ToSample(MapKind.Paint, near.X, near.Y);
        Assert.True(patch.TryGet(c, r, out uint stem));
        Assert.Equal(1u, stem >> 24);
        Assert.Equal(0x00FF00FFu, stem & 0xFFFFFF);
        Assert.False(patch.TryGet(c, r + 2, out _));
        (c, r) = MapPatch.ToSample(MapKind.Paint, far.X, far.Y);
        Assert.False(patch.TryGet(c, r, out _));
    }

    [Fact]
    public void The_way_to_the_town_is_saved_so_that_the_track_stays_where_it_is()
    {
        static BarSite Site() => new(BarPlace.Rot, null!, null!, _ => { }, _ => { });
        static byte[] Way(BarSite site)
        {
            var stream = new MemoryStream();
            site.WriteWay(new(stream));
            return stream.ToArray();
        }
        var place = new MemoryStream();
        Site().Write(new(place));
        var way = new MemoryStream();
        BinaryWriter w = new(way);
        foreach (object part in new object[] { 2, 8f, 215f, 170f, 332f })
            if (part is int n) w.Write(n); else w.Write((float)part);

        var site = Site();
        site.Read(new(new MemoryStream(place.ToArray())));
        Assert.Equal(new byte[4], Way(site));
        site.ReadWay(new(new MemoryStream(way.ToArray())));
        Assert.Equal(way.ToArray(), Way(site));
        // Another save's is not carried over.
        site.Read(new(new MemoryStream(place.ToArray())));
        Assert.Equal(new byte[4], Way(site));
    }
}
