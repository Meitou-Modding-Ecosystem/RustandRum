using System.Numerics;
using Meitou.Data.World;
using ThreeLeggedBonedog.Bar;
using Xunit;

namespace ThreeLeggedBonedog.Tests;

public class ClearingTests
{
    /// <summary>
    /// Every spot of the swamp bar's ground is kept clear whichever way the bar faces, with the least road there is, and none far from it.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(0.7f)]
    [InlineData(-2.4f)]
    public void No_tree_grows_where_the_swamp_bar_stands(float yaw)
    {
        var at = new Vector3(51234, 120, -20345);
        var shape = BarPlace.Rot.Shape;
        var patch = Clearing.Under("trees-rot", at, yaw, shape.Treeless);
        bool Kept(float x, float z)
        {
            var p = at + Vector3.Transform(new(x, 0, z), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
            var (c, r) = MapPatch.ToSample(MapKind.Paint, p.X, p.Z);
            return patch.TryGet(c, r, out uint v) && v == 0x01000000;
        }

        var (tower, crossbow, _) = shape.Watch!.Value;
        foreach (var (x, z) in new[] { (0f, 0f), (tower.X, tower.Z), (tower.X + crossbow.X, tower.Z + crossbow.Z), (shape.Bunk.House.X, shape.Bunk.House.Z), (tower.X - 64, tower.Z - 55), (tower.X + 64, tower.Z + 58) })
            Assert.True(Kept(x, z), $"{x}, {z}");
        foreach (var (x, z) in new[] { (-300f, 0f), (0f, -250f), (0f, 400f), (600f, 0f) }) Assert.False(Kept(x, z), $"{x}, {z}");
    }

    [Fact]
    public void A_patch_the_save_brought_is_not_set_again()
    {
        var parts = BarPlace.Rot.Shape.Treeless;
        var patch = Clearing.Under("trees-rot", new(51234, 120, -20345), 0.7f, parts);
        Assert.True(Clearing.Same(patch.WithId("mod/trees-rot"), Clearing.Under("trees-rot", new(51234, 120, -20345), 0.7f, parts)));
        Assert.False(Clearing.Same(patch, Clearing.Under("trees-rot", new(51534, 120, -20345), 0.7f, parts)));
        Assert.False(Clearing.Same(null, patch));
        Assert.Empty(BarPlace.Hub.Shape.Treeless);
    }

    [Fact]
    public void The_game_still_has_what_turns_the_crossbow_back() => Assert.True(TurretRest.Known);
}
