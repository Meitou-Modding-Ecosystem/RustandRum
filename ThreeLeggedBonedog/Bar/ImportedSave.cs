using System.Text;

namespace ThreeLeggedBonedog.Bar;

/// <summary>
/// What the mod wrote into a save, read from the save's own folder. Importing a game keeps the player's buildings and hands no mod what it saved, so
/// the bar would stand there with nobody's books: the import tells only which folder it came from.
/// </summary>
static class ImportedSave
{
    /// <summary>
    /// "MTMD", how Meitou begins a mod's file, and the one layout of it there has been: the count, then a name, a length and the bytes of each.
    /// </summary>
    const uint Mark = 0x444D544D;
    const int Layout = 1;

    /// <summary>
    /// What the system called <paramref name="name"/> wrote into the save in <paramref name="folder"/>; null when it wrote nothing, or nothing this
    /// can read.
    /// </summary>
    public static byte[]? Entry(string folder, string mod, string name)
    {
        string path = Path.Combine(folder, "meitou-mods", mod + ".dat");
        if (!File.Exists(path)) return null;

        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(path)), Encoding.UTF8);
        if (r.ReadUInt32() != Mark || r.ReadInt32() != Layout) return null;

        for (int n = r.ReadInt32(); n > 0; n--)
        {
            bool it = r.ReadString() == name;
            byte[] data = r.ReadBytes(r.ReadInt32());
            if (it) return data;
        }

        return null;
    }
}
