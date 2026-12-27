using System.Globalization;
using System.Numerics;
using Meitou.Data.Ui;
using Meitou.Game.Ui;

namespace ThreeLeggedBonedog.Ledger;

/// <summary>
/// The ledger's three hands.
/// </summary>
public enum Face
{
    Roman,
    Italic,
    Hand,
}

/// <summary>
/// The ledger's own letters. The interface draws text only in the game's fonts, so the ledger's come as a picture of every letter
/// (items/ledger/letters.png, made by tools/LedgerArt) and each one written is an image node showing its cell.
/// </summary>
public sealed class Letters
{
    readonly record struct Cell(UiRect Rect, float Left, float Top, float Advance);

    readonly Dictionary<(Face Face, int Size, char Letter), Cell> _cells = [];
    readonly int[] _sizes;
    readonly string _picture;

    /// <summary>
    /// The letters of <paramref name="folder"/>: letters.png and its table, letters.txt.
    /// </summary>
    public Letters(string folder)
    {
        _picture = Path.Combine(folder, "letters.png");
        foreach (string line in File.ReadLines(Path.Combine(folder, "letters.txt")))
        {
            if (line.Length == 0 || line[0] == '#') continue;

            string[] p = line.Split(' ');
            float N(int i) => float.Parse(p[i], CultureInfo.InvariantCulture);
            _cells[(Enum.Parse<Face>(p[0], ignoreCase: true), (int)N(1), (char)N(2))] = new(new(N(3), N(4), N(5), N(6)), N(7), N(8), N(9));
        }

        _sizes = [.. _cells.Keys.Select(k => k.Size).Distinct().Order()];
    }

    /// <summary>
    /// Whether every letter of <paramref name="text"/> can be written.
    /// </summary>
    public bool Has(string text) => text.All(c => _cells.ContainsKey((Face.Roman, _sizes[0], c)));

    /// <summary>
    /// The width of <paramref name="text"/> at <paramref name="size"/> pixels to the em.
    /// </summary>
    public float Width(string text, Face face, float size)
    {
        int drawn = Drawn(size);
        return text.Sum(c => Find(face, drawn, c).Advance) * size / drawn;
    }

    /// <summary>
    /// <paramref name="text"/> in lines no wider than <paramref name="width"/>, broken at its spaces.
    /// </summary>
    public IEnumerable<string> Wrap(string text, Face face, float size, float width)
    {
        string line = "";
        foreach (string word in text.Split(' '))
        {
            string longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && Width(longer, face, size) > width)
            {
                yield return line;
                line = word;
            }
            else line = longer;
        }

        if (line.Length > 0) yield return line;
    }

    /// <summary>
    /// Writes <paramref name="text"/> into <paramref name="nodes"/> with its pen starting at <paramref name="x"/> on the baseline <paramref name="y"/>.
    /// </summary>
    public void Write(List<UiNode> nodes, string id, string text, Face face, float size, float x, float y, Vector4 colour)
    {
        int drawn = Drawn(size);
        float scale = size / drawn;
        for (int i = 0; i < text.Length; i++)
        {
            var cell = Find(face, drawn, text[i]);
            if (text[i] != ' ')
                nodes.Add(new UiNode($"{id}-{i}", UiNodeKind.Image)
                {
                    Placement = new(cell.Rect.Width * scale, cell.Rect.Height * scale, x + cell.Left * scale, y + cell.Top * scale),
                    Image = _picture,
                    ImageCrop = UiImageCrop.Pixels(cell.Rect.X, cell.Rect.Y, cell.Rect.Width, cell.Rect.Height),
                    Tint = colour,
                });
            x += cell.Advance * scale;
        }
    }

    /// <summary>
    /// The smallest drawn size not below the asked one, so that letters are shrunk and never blown up.
    /// </summary>
    int Drawn(float size)
    {
        foreach (int s in _sizes)
            if (s >= size) return s;
        return _sizes[^1];
    }

    Cell Find(Face face, int size, char letter) =>
        _cells.TryGetValue((face, size, letter), out var cell) ? cell : _cells[(face, size, '?')];
}
