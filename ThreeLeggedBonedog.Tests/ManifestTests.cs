using System.Text.Json;
using Meitou.Modding;

namespace ThreeLeggedBonedog.Tests;

/// <summary>
/// The manifest and the code agree: the loader refuses a mod whose entry is missing or whose id differs from what its code registers under.
/// </summary>
public sealed class ManifestTests
{
    [Fact]
    public void The_manifest_names_the_entry_and_its_id()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "meitou.json")));
        var root = manifest.RootElement;

        var entry = typeof(ThreeLeggedBonedogEntry).Assembly.GetType(root.GetProperty("entry").GetString()!);

        Assert.NotNull(entry);
        Assert.True(typeof(IMod).IsAssignableFrom(entry));
        Assert.Equal(ThreeLeggedBonedogEntry.Id, root.GetProperty("id").GetString());
    }

    /// <summary>
    /// The game refuses a mod listed before one it names here, and the bar's people with it: nobody loses their bar over the order of their mods.
    /// </summary>
    [Fact]
    public void It_loads_wherever_the_player_lists_it()
    {
        using var manifest = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "meitou.json")));
        Assert.All((string[])["loadAfter", "dependencies"], key => Assert.False(manifest.RootElement.TryGetProperty(key, out _), key));
    }
}
