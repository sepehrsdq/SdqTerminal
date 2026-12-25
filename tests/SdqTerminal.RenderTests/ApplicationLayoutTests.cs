using System.Reflection;
using System.Windows.Media;
using SdqTerminal;

internal static partial class Program
{
    // Byte-for-byte output of Claude Code 2.1.345 inside the bundled ConPTY,
    // after the user pasted one Persian sentence into its prompt. The tool lays
    // the sentence out itself and writes the words in visual order, placing each
    // at an exact column. A window title was never part of the contract.
    private const string AgentMirroredLine = "تسا تست\x1b[12Gکی نیا ایند مالس";
    private const string AgentLogicalLine = "سلام دنیا این یک تست است";

    private static void CheckApplicationLayoutDetection()
    {
        string Text(TerminalLine line) => string.Concat(line.Runs.Select(run => run.Text));
        TerminalView Present(string title, string extraTitle)
        {
            var view = new TerminalView { Width = 900, Height = 300, FontFamily = new FontFamily("Consolas"), FontSize = 16, Background = Brushes.Black };
            var buffer = new TerminalBuffer(110, 30);
            var stream = "\x1b]0;" + title + "\x1b\\\x1b[?1049h\x1b[2J\x1b[H\x1b[?1000h\x1b[?1006h" +
                "\x1b[28;1H> " + AgentMirroredLine + "\x1b[K" + extraTitle;
            for (var offset = 0; offset < stream.Length; offset += 16)
                view.Present(buffer.Process(stream.Substring(offset, Math.Min(16, stream.Length - offset))), true, 8.8, 22, true);
            return view;
        }
        string PromptRow(TerminalView view)
        {
            var presented = (TerminalSnapshot)typeof(TerminalView).GetField("_snapshot", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(view)!;
            // Words are laid back in logical order; the cell padding the tool
            // inserted between jumps can leave an extra space, which is not
            // part of what "mirrored" means.
            return string.Join(' ', Text(presented.Lines.First(line => Text(line).Contains('\u0633'))).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        // The old detection keyed on the window title; under any other title the
        // sentence stayed mirrored, which is the bug users saw on other machines.
        foreach (var title in new[] { "✳ Claude Code", "claude", "node", @"C:\Windows\system32\cmd.exe", "" })
        {
            var view = Present(title, "");
            var row = PromptRow(view);
            if (!row.Contains(AgentLogicalLine))
                throw new Exception($"App-laid-out Persian stayed mirrored under title '{title}': {row}");
            view.SelectAll();
            var copied = string.Join(' ', view.GetSelectedText().Split(' ', StringSplitOptions.RemoveEmptyEntries));
            if (!copied.Contains(AgentLogicalLine))
                throw new Exception($"Copy kept app visual order under title '{title}'.");
            view.ClearSelection();
        }
        Render(Present("claude", ""), Present("claude", "").LogicalSnapshot(
            (TerminalSnapshot)typeof(TerminalView).GetField("_snapshot", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(Present("claude", ""))!), "app-layout-titleless.png");

        // Ordinary full-screen tools keep writing logical order. Moving the
        // cursor into a Persian line (an editor, a pager) must not mirror it.
        const string logical = "فایل README.md را در پوشه پروژه باز کنید.";
        foreach (var stream in new[]
        {
            "\x1b[?1049h\x1b[H" + logical + "\x1b[1;10H",                      // cursor parked inside the text
            "\x1b[?1049h\x1b[H" + logical + "\x1b[10;1H:",                    // cursor moved to a status row
            "\x1b[?1049h\x1b[H" + logical + "\x1b[1;1H" + logical,            // line rewritten from column 1
            "\x1b[H" + logical + "\x1b[1;10H"                                 // same on the main screen
        })
        {
            var buffer = new TerminalBuffer(80, 12);
            var flagged = buffer.Process(stream).Lines.Any(line => line.ApplicationLayout);
            if (flagged)
                throw new Exception("A tool that writes logical order was treated as app-laid-out: " + stream);
        }
        Console.WriteLine("PASS app-laid-out RTL is restored without a window title, and logical-order TUIs stay untouched");
    }
}
