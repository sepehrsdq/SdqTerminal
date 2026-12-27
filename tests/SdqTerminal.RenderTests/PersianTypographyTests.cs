using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SdqTerminal;

internal static partial class Program
{
    // Persian used to be drawn by stretching each word to one cell per letter of
    // the monospaced grid, which made words wide, gaps uneven and letters flat.
    // It is now set in a real Persian face at its natural width and right-aligned
    // to a clean edge, the way a text editor sets it.
    private static void CheckPersianTypography()
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        const string persian = "این ابزار فایل‌های مشکوک را به پوشهٔ قرنطینه منتقل می‌کند و فهرست آن‌ها را نگه می‌دارد.";
        var view = new TerminalView { Width = 800, Height = 300, FontFamily = new FontFamily("Consolas"), FontSize = 14, Background = Brushes.Black };
        var buffer = new TerminalBuffer(90, 8);
        var snapshot = buffer.Process("\x1b[?25l" + persian + "\r\n" + "سلام دنیا\r\n" + "فایل README.md را باز کنید");
        Render(view, snapshot, "persian-typography.png");
        var layouts = (System.Collections.IDictionary)typeof(TerminalView).GetField("_layouts", flags)!.GetValue(view)!;
        string Text(object layout) => (string)layout.GetType().GetProperty("Text")!.GetValue(layout)!;
        var Glyphs = (object layout) => ((System.Collections.IEnumerable)layout.GetType().GetProperty("Glyphs")!.GetValue(layout)!).Cast<object>().ToArray();
        double Number(object o, string n) => (double)o.GetType().GetProperty(n)!.GetValue(o)!;
        bool IsRtl(object g) => (bool)g.GetType().GetProperty("Rtl")!.GetValue(g)!;

        // 1. The Persian sentence is one shaped piece, not one glyph per word.
        var first = layouts[0]!;
        var rtl = Glyphs(first).Where(IsRtl).ToArray();
        if (rtl.Length != 1)
            throw new Exception($"Persian sentence was split into {rtl.Length} runs; it should shape as one piece");
        if (Text(first).TrimEnd() != persian)
            throw new Exception("Persian text changed while laying out");

        // 2. The ink actually painted is as wide as the Persian face sets the
        //    sentence, not as wide as one cell per letter would make it.
        var face = new Typeface(AppFonts.PersianFamily, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var expected = new FormattedText(persian, System.Globalization.CultureInfo.GetCultureInfo("fa-IR"),
            FlowDirection.RightToLeft, face, 14, Brushes.Black, 96).WidthIncludingTrailingWhitespace;
        var perCell = persian.Length * 10.8;
        if (!(expected < perCell * .8))
            throw new Exception($"Test premise broken: Persian face width {expected:F1} is not well under one cell per letter {perCell:F1}");
        var ink = InkWidth(view, snapshot, 0);
        if (ink > expected + 16)
            throw new Exception($"Persian ink spans {ink:F1}px but the face sets it in {expected:F1}px ({perCell:F1}px if stretched): it is being stretched again");
        var frame = Number(rtl[0], "Width");
        if (frame > expected + 1)
            throw new Exception($"Persian run frame is {frame:F1}px, wider than its natural {expected:F1}px");

        // 3. Every Persian line ends on the same right edge.
        var rightEdges = new[] { 0, 1, 2 }.Select(row =>
            Glyphs(layouts[row]!).Where(IsRtl).Max(g => Number(g, "X") + Number(g, "Width"))).ToArray();
        if (rightEdges.Max() - rightEdges.Min() > 1.5)
            throw new Exception($"Persian lines end at different right edges: {string.Join(", ", rightEdges.Select(e => e.ToString("F1")))}");

        // 4. The face carries Persian letters, so no system fallback can return.
        if (!face.TryGetGlyphTypeface(out var actual) || !actual.CharacterToGlyphMap.ContainsKey(0x6CC))
            throw new Exception("The Persian face does not carry Persian yeh; fallback would return");

        // 5. Copying still returns the logical sentences, unchanged.
        view.SelectAll();
        var copied = view.GetSelectedText();
        if (!copied.Contains(persian) || !copied.Contains("سلام دنیا") || !copied.Contains("README.md"))
            throw new Exception("Copying lost text after natural-width Persian layout");
        view.ClearSelection();
        Console.WriteLine("PASS Persian is set in a real Persian face at natural width, right-aligned and never stretched");
    }

    // Horizontal extent of the ink (non-background pixels) in one rendered row.
    private static double InkWidth(TerminalView view, TerminalSnapshot snapshot, int row)
    {
        var bitmap = Render(view, snapshot, $"persian-ink-{row}.png");
        var width = bitmap.PixelWidth; var height = bitmap.PixelHeight;
        var pixels = new byte[width * height * 4]; bitmap.CopyPixels(pixels, width * 4, 0);
        var lineHeight = (double)typeof(TerminalView).GetField("_lineHeight", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(view)!;
        var padding = view.Padding.Left;
        var y0 = Math.Max(0, (int)Math.Round(padding + row * lineHeight));
        var y1 = Math.Min(height, (int)Math.Round(padding + (row + 1) * lineHeight));
        var background = ((SolidColorBrush)view.Background).Color;
        int min = int.MaxValue, max = -1;
        for (var y = y0; y < y1; y++)
            for (var x = 0; x < width; x++)
            {
                var i = (y * width + x) * 4;
                if (pixels[i] != background.B || pixels[i + 1] != background.G || pixels[i + 2] != background.R)
                { if (x < min) min = x; if (x > max) max = x; }
            }
        return max < 0 ? 0 : max - min + 1;
    }
}
