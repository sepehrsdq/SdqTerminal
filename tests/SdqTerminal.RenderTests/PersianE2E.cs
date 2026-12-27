using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SdqTerminal;

// End-to-end check of Persian rendering: a real cmd.exe inside the bundled
// ConPTY prints a UTF-8 Persian file; the bytes go through the real parser and
// the real TerminalView with the user's font, and the result is rendered to
// artifacts/e2e. Run it with:
//   dotnet run --project tests/SdqTerminal.RenderTests -c Release -- --persian-e2e
// It is a diagnostic, not part of the pass/fail suite: it needs the shell.
internal static class PersianE2E
{
    public static void Run()
    {
        if (Application.Current is null) _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AppTheme.Apply(AppThemeKind.Dark);
        var file = Path.Combine(Path.GetTempPath(), "opencode", "sdq-fa.txt");
        if (!File.Exists(file))
        {
            // A short Persian sample that exercises joining, ZWNJ, Persian digits
            // and a Latin word in the middle of a sentence.
            var sample = "این ابزار فایل‌های مشکوک را به پوشهٔ قرنطینه منتقل می‌کند و فهرست آن‌ها را نگه می‌دارد.\r\n" +
                         "می‌توانید فایل readme.txt را بازیابی کنید و یا کل پوشهٔ backup را برگردانید.\r\n" +
                         "سلام دنیا — این یک تستِ راست‌به‌چپ است ۱۲۳\r\n";
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, sample, new UTF8Encoding(false));
        }
        using var session = new ConPtySession(118, 18);
        var buffer = new TerminalBuffer(118, 18);
        var done = new ManualResetEventSlim();
        var reader = Task.Run(() =>
        {
            var bytes = new byte[8192]; var chars = new char[8192];
            var decoder = Encoding.UTF8.GetDecoder();
            try
            {
                int count;
                while ((count = session.Read(bytes)) > 0)
                {
                    var chunk = new string(chars, 0, decoder.GetChars(bytes, 0, count, chars, 0));
                    foreach (var r in buffer.Process(chunk).Responses) session.Write(r);
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            finally { done.Set(); }
        });
        session.Start("cmd.exe /D /Q /V:OFF /C chcp 65001 >NUL & type \"" + file + "\" & echo. & echo DONE_MARKER", null);
        Thread.Sleep(4000);
        session.Dispose();
        done.Wait(TimeSpan.FromSeconds(5));
        var snapshot = buffer.CaptureSnapshot();
        var text = string.Join("\n", snapshot.Lines.Select(l => string.Concat(l.Runs.Select(r => r.Text))));
        if (!text.Contains("سلام دنیا")) throw new Exception("shell output did not reach the buffer:\n" + text);
        var lost = text.Count(c => c == '\uFFFD');
        Console.WriteLine($"shell output reached the buffer; U+FFFD (characters lost in transit): {lost}");

        foreach (var (name, family, size) in new[] { ("e2e-lucida10", "Lucida Console", 10.0), ("e2e-cascadia13", AppFonts.Terminal, 13.0) })
        {
            var fam = new FontFamily(family);
            var view = new TerminalView { Width = 1000, Height = 300, FontFamily = fam, FontSize = size, Background = Brushes.Black };
            var tf = new Typeface(fam, FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
            var m = new FormattedText("M", System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight, tf, size, Brushes.White, 96);
            var cell = Math.Ceiling(m.WidthIncludingTrailingWhitespace); var line = Math.Ceiling(Math.Max(size + 3, m.Height + 2));
            view.Present(snapshot, true, cell, line, false);
            view.Measure(new Size(1000, 300)); view.Arrange(new Rect(0, 0, 1000, 300)); view.UpdateLayout();
            view.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
            var rtb = new RenderTargetBitmap(1000, 300, 96, 96, PixelFormats.Pbgra32); rtb.Render(view);
            var enc = new PngBitmapEncoder(); enc.Frames.Add(BitmapFrame.Create(rtb));
            Directory.CreateDirectory("artifacts/e2e");
            using var fs = File.Create($"artifacts/e2e/{name}.png"); enc.Save(fs);
            Console.WriteLine($"wrote artifacts/e2e/{name}.png");
        }
    }
}
