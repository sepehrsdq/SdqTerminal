using System.Collections;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SdqTerminal;

internal static class ScreenshotCapture
{
    // Capture the real WPF window with deterministic demo output, without starting
    // shells, exposing user paths, modifying settings, or contacting services.
    public static void Run()
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        if (Application.Current is null) _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        AppTheme.Apply(AppThemeKind.Dark);
        var window = new MainWindow { Width = 1080, Height = 680 };
        var loaded = typeof(MainWindow).GetMethod("Window_Loaded", flags)!;
        window.Loaded -= (RoutedEventHandler)loaded.CreateDelegate(typeof(RoutedEventHandler), window);
        var tabs = (IList)typeof(MainWindow).GetField("_tabs", flags)!.GetValue(window)!;
        var tabType = typeof(MainWindow).GetNestedType("TerminalTab", BindingFlags.NonPublic)!;
        var paneType = typeof(MainWindow).GetNestedType("TerminalPane", BindingFlags.NonPublic)!;
        var profileType = typeof(MainWindow).GetNestedType("TerminalProfile", BindingFlags.NonPublic)!;
        tabs.Add(Activator.CreateInstance(tabType, Activator.CreateInstance(paneType, 1, Enum.ToObject(profileType, 1), "PowerShell")));
        tabs.Add(Activator.CreateInstance(tabType, Activator.CreateInstance(paneType, 2, Enum.ToObject(profileType, 0), "Command Prompt")));
        typeof(MainWindow).GetField("_activeTab", flags)!.SetValue(window, tabs[0]);
        typeof(MainWindow).GetMethod("RebuildTabStrip", flags)!.Invoke(window, null);
        typeof(MainWindow).GetMethod("UpdateStatusBar", flags)!.Invoke(window, new object[] { true });
        try
        {
            window.Show(); window.Activate(); window.UpdateLayout();
            var view = (TerminalView)window.FindName("TerminalTextBox");
            view.FontFamily = AppFonts.TerminalFamily; view.FontSize = AppFonts.TerminalSize;
            typeof(MainWindow).GetMethod("UpdateFontMetrics", flags)!.Invoke(window, null);
            var cell = (double)typeof(MainWindow).GetField("_cellWidth", flags)!.GetValue(window)!;
            var line = (double)typeof(MainWindow).GetField("_lineHeight", flags)!.GetValue(window)!;
            var columns = (int)(view.ViewportWidth / cell);
            var rows = (int)(view.ViewportHeight / line);

            static string Rgb(System.Windows.Media.Color c) => $"\x1b[38;2;{c.R};{c.G};{c.B}m";
            // Colours are read on every use so the light capture stays readable.
            string Teal() => Rgb(AppTheme.TabAccent);
            string Slate() => Rgb(AppTheme.InactiveTabText);
            string Green() => Rgb(AppTheme.IsLight ? System.Windows.Media.Color.FromRgb(22, 140, 60) : System.Windows.Media.Color.FromRgb(120, 226, 140));
            const string amber = "\x1b[38;2;227;179;65m";
            const string reset = "\x1b[0m";

            // The hero shot: a believable session that shows the point of the app.
            // Persian lines are whole lines, so they take a right-to-left base the
            // way a real Persian sentence would; mixed lines stay left-to-right.
            var hero = "\x1b[?25l" +
                $"{Teal()}❯{reset} dotnet build SdqTerminal.sln -c Release\r\n" +
                $"{Green()}Build succeeded.{reset}  0 Warning(s) · 0 Error(s)\r\n\r\n" +
                $"{Teal()}❯{reset} git log --oneline -3\r\n" +
                $"{Slate()}8fd63e5{reset} feat: release 1.2.0 with glass redesign\r\n" +
                $"{Slate()}f1480ee{reset} chore: ignore local env files\r\n\r\n" +
                $"{Teal()}❯{reset} type notes.txt\r\n" +
                $"سلام دنیا — این یک تستِ راست‌به‌چپ است 123\r\n" +
                $"مرحباً بكم في الطرفية — دعم العربية والفارسية\r\n" +
                $"{Slate()}فارسی، عربی و English در یک صفحه، بدون به‌هم‌ریختگی.{reset}\r\n\r\n" +
                $"{Teal()}❯{reset} {amber}git status{reset}";

            Capture("main.png", hero);
            Capture("rtl-terminal-main-window.png",
                "\x1b[?25l" +
                $"{Teal()}  SDQ TERMINAL  /  v{AppVersion.Display}{reset}\r\n" +
                $"  Windows terminal · ConPTY · Smart RTL\r\n\r\n" +
                "به ترمینال فارسی خوش آمدید\r\n" +
                "نمایش متن فارسی و English در کنار یکدیگر\r\n" +
                "مرحباً بكم في الطرفية — دعم العربية والفارسية\r\n\r\n" +
                $"  {Green()}✓{reset}  Independent terminal tabs\r\n" +
                $"  {Green()}✓{reset}  ANSI colors and cell-based graphics\r\n" +
                $"  {Green()}✓{reset}  Logical Unicode selection and copying\r\n\r\n" +
                "  \x1b[41m    \x1b[0m \x1b[42m    \x1b[0m \x1b[43m    \x1b[0m \x1b[44m    \x1b[0m \x1b[45m    \x1b[0m \x1b[46m    \x1b[0m\r\n\r\n" +
                "  https://github.com/sepehrsdq/SdqTerminal\r\n" +
                $"  {Slate()}Ctrl + Left Click to open link{reset}");

            Capture("rtl-terminal-persian-rtl-cli.png",
                "\x1b[?25l" +
                $"{Teal()}  SMART RTL  /  Mixed-language output{reset}\r\n\r\n" +
                "این یک نمونهٔ نمایشی از خروجی فارسی ترمینال است\r\n\r\n" +
                "وضعیت پروژه: آماده برای اجرا\r\n" +
                "فایل README.md با موفقیت ذخیره شد\r\n" +
                $"نتیجه build: موفق — نسخه {AppVersion.Display}\r\n\r\n" +
                "العربية والفارسية مع English والأرقام 123\r\n\r\n" +
                $"  {Green()}PASS{reset}  Persian and Arabic text shaping\r\n" +
                $"  {Green()}PASS{reset}  ANSI colors and mixed-direction text\r\n\r\n" +
                "  ┌──────────────────────────────────────────────┐\r\n" +
                "  │  Copy selection     Right-click              │\r\n" +
                "  │  Paste              Right-click (no selection)│\r\n" +
                "  │  Context menu       Apps key / Shift+F10     │\r\n" +
                "  └──────────────────────────────────────────────┘");

            string ThemeDemo() =>
                "\x1b[?25l" +
                $"{Teal()}  THEMES  /  ANSI palette{reset}\r\n\r\n" +
                "به ترمینال فارسی خوش آمدید\r\n\r\n" +
                "  \x1b[30mblack\x1b[0m \x1b[31mred\x1b[0m \x1b[32mgreen\x1b[0m \x1b[33myellow\x1b[0m " +
                "\x1b[34mblue\x1b[0m \x1b[35mmagenta\x1b[0m \x1b[36mcyan\x1b[0m \x1b[37mwhite\x1b[0m\r\n" +
                "  \x1b[90mblack\x1b[0m \x1b[91mred\x1b[0m \x1b[92mgreen\x1b[0m \x1b[93myellow\x1b[0m " +
                "\x1b[94mblue\x1b[0m \x1b[95mmagenta\x1b[0m \x1b[96mcyan\x1b[0m \x1b[97mwhite\x1b[0m\r\n\r\n" +
                "  \x1b[41m    \x1b[0m \x1b[42m    \x1b[0m \x1b[43m    \x1b[0m \x1b[44m    \x1b[0m \x1b[45m    \x1b[0m \x1b[46m    \x1b[0m \x1b[47m    \x1b[0m \x1b[40m    \x1b[0m\r\n\r\n" +
                $"  \x1b[97;44m status bar \x1b[0m  \x1b[7m inverse\x1b[0m  \x1b[2mdim text\x1b[0m  \x1b[1mbold\x1b[0m\r\n\r\n" +
                $"  {Green()}✓{reset}  {(AppTheme.IsLight ? "Light" : "Dark")} window chrome, menus and tabs\r\n" +
                $"  {Green()}✓{reset}  Readable ANSI colors on a {(AppTheme.IsLight ? "light" : "dark")} background";
            Capture("rtl-terminal-dark-palette.png", ThemeDemo());

            AppTheme.Apply(AppThemeKind.Light);
            typeof(MainWindow).GetMethod("UpdateThemeMenu", flags)!.Invoke(window, null);
            typeof(MainWindow).GetMethod("RebuildTabStrip", flags)!.Invoke(window, null);
            view.RefreshTheme();
            Capture("rtl-terminal-light.png", ThemeDemo());

            void Capture(string name, string output)
            {
                view.Clear();
                view.Present(new TerminalBuffer(columns, rows).Process(output), true, cell, line, false);
                window.UpdateLayout();
                window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
                var bitmap = new RenderTargetBitmap(1080, 680, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(window);
                Directory.CreateDirectory("screenshots");
                var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using var stream = File.Create(Path.Combine("screenshots", name)); encoder.Save(stream);
                Console.WriteLine($"Captured screenshots/{name}");
            }
        }
        finally
        {
            window.Close();
            AppTheme.Apply(AppThemeKind.Dark);
        }
    }
}
