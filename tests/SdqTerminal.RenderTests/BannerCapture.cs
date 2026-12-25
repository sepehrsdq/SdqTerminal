using System.Collections;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SdqTerminal;

// Builds the README banner (1600x425, the README-PATTERN size) from a real
// render of the window, so the picture can never drift from the product.
internal static class BannerCapture
{
    private const int Width = 1600, Height = 425;

    private static readonly Color Night = Color.FromRgb(11, 16, 32);       // #0B1020
    private static readonly Color Night2 = Color.FromRgb(16, 24, 48);      // #101830
    private static readonly Color Teal = Color.FromRgb(94, 234, 212);      // accent
    private static readonly Color Amber = Color.FromRgb(227, 179, 65);     // one warm chip
    private static readonly Color Ink = Color.FromRgb(236, 240, 250);      // headline
    private static readonly Color Mist = Color.FromRgb(150, 160, 184);     // secondary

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

        BitmapSource shot;
        try
        {
            window.Show(); window.Activate(); window.UpdateLayout();
            var view = (TerminalView)window.FindName("TerminalTextBox");
        // The window is captured at a larger font so the terminal text stays
        // legible after the banner scales it down.
            view.FontFamily = AppFonts.TerminalFamily; view.FontSize = 20;
            typeof(MainWindow).GetMethod("UpdateFontMetrics", flags)!.Invoke(window, null);
            var cell = (double)typeof(MainWindow).GetField("_cellWidth", flags)!.GetValue(window)!;
            var line = (double)typeof(MainWindow).GetField("_lineHeight", flags)!.GetValue(window)!;
            var columns = (int)(view.ViewportWidth / cell);
            var rows = (int)(view.ViewportHeight / line);
            const string teal = "\x1b[38;2;94;234;212m", slate = "\x1b[38;2;150;160;184m", green = "\x1b[38;2;120;226;140m", reset = "\x1b[0m";
            var text = "\x1b[?25l" +
                $"{teal}❯{reset} dotnet build SdqTerminal.sln -c Release\r\n" +
                $"{green}Build succeeded.{reset}  0 Warning(s) · 0 Error(s)\r\n\r\n" +
                $"{teal}❯{reset} type notes.txt\r\n" +
                "سلام دنیا — این یک تستِ راست‌به‌چپ است 123\r\n" +
                "مرحباً بكم في الطرفية — دعم العربية والفارسية\r\n" +
                $"{slate}فارسی، عربی و English در یک صفحه، بدون به‌هم‌ریختگی.{reset}\r\n\r\n" +
                $"{teal}❯{reset} \x1b[38;2;227;179;65mgit status{reset}";
            view.Present(new TerminalBuffer(columns, rows).Process(text), true, cell, line, false);
            window.UpdateLayout();
            window.Dispatcher.Invoke(() => { }, DispatcherPriority.ContextIdle);
            var rtb = new RenderTargetBitmap(1080, 680, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(window);
            shot = rtb;
        }
        finally { window.Close(); }

        var banner = Build(shot);
        banner.Measure(new Size(Width, Height)); banner.Arrange(new Rect(0, 0, Width, Height)); banner.UpdateLayout();
        banner.Dispatcher.Invoke(() => { }, DispatcherPriority.Render);
        banner.UpdateLayout();
        var outBitmap = new RenderTargetBitmap(Width, Height, 96, 96, PixelFormats.Pbgra32);
        outBitmap.Render(banner);
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(outBitmap));
        var path = Path.Combine("docs", "banner.png");
        Directory.CreateDirectory("docs");
        using var stream = File.Create(path); encoder.Save(stream);
        Console.WriteLine($"Captured {path} ({Width}x{Height})");
    }

    private static Grid Build(BitmapSource windowShot)
    {
        var root = new Grid { Background = new LinearGradientBrush(Night, Night2, new Point(0, 0), new Point(1, 1)) };

        // A soft cone of light behind the window, like the pol banner's glow.
        var glow = new System.Windows.Shapes.Ellipse { Width = 1100, Height = 1100, Fill = new RadialGradientBrush(Colors.White, Colors.Transparent) { Opacity = .06 } };
        RenderOptions.SetBitmapScalingMode(glow, BitmapScalingMode.HighQuality);
        Canvas.SetLeft(glow, -260); Canvas.SetTop(glow, -340);
        var glowHost = new Canvas { IsHitTestVisible = false };
        glowHost.Children.Add(glow);
        root.Children.Add(glowHost);

        // A faint hairline grid keeps it from reading as an empty dark box.
        var grid = new System.Windows.Shapes.Path
        {
            Stroke = new SolidColorBrush(Color.FromArgb(18, 147, 160, 198)), StrokeThickness = 1,
            Data = Geometry.Parse(String.Join(" ", Enumerable.Range(0, 9).Select(i => $"M{80 + i * 180},0 V{Height}")) + " " +
                                   String.Join(" ", Enumerable.Range(0, 3).Select(i => $"M0,{70 + i * 140} H{Width}")))
        };
        root.Children.Add(grid);

        // ---- Left: the real window, scaled to fit, cropped a little at the left
        // edge so it reads as "continuing off-frame". The shadow and the bright
        // glass edge share the scaled bounds, so nothing floats past the picture.
        const double scale = .56;
        var shotW = 1080 * scale; var shotH = 680 * scale;
        var left = 34; var top = (Height - shotH) / 2 - 6;
        var frame = new Border { CornerRadius = new CornerRadius(14), Width = shotW, Height = shotH, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(left, top, 0, 0) };
        var clip = new Border { CornerRadius = new CornerRadius(14), ClipToBounds = true };
        var scaled = new Image { Source = windowShot, Width = shotW, Height = shotH, Stretch = Stretch.Uniform };
        RenderOptions.SetBitmapScalingMode(scaled, BitmapScalingMode.HighQuality);
        clip.Child = scaled;
        frame.Child = clip;
        frame.Effect = new DropShadowEffect { BlurRadius = 40, ShadowDepth = 14, Opacity = .55, Color = Colors.Black };
        root.Children.Add(frame);

        // A thin bright edge on the glass so it separates from the night.
        var edge = new Border { CornerRadius = new CornerRadius(14), BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(Color.FromArgb(60, 255, 255, 255)), Width = shotW, Height = shotH, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(left, top, 0, 0), IsHitTestVisible = false };
        root.Children.Add(edge);

        // ---- Right: logotype, one sentence, three chips. Width is pinned so the
        // right-aligned Persian copy can never wander across the whole banner.
        var copy = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right, Width = 760, Margin = new Thickness(0, 0, 72, 0) };
        var logotype = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var mark = new System.Windows.Shapes.Path
        {
            Data = Geometry.Parse("M4,3 L12,10 L4,17 M13,17 L20,17"), Stroke = new SolidColorBrush(Teal), StrokeThickness = 2.6,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round,
            Width = 22, Height = 20, Stretch = Stretch.Uniform, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 16, 2)
        };
        var title = new TextBlock
        {
            Text = "SdqTerminal", FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 46, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Ink), VerticalAlignment = VerticalAlignment.Center
        };
        title.Foreground.Freeze();
        logotype.Children.Add(mark); logotype.Children.Add(title);
        copy.Children.Add(logotype);

        var tagline = new TextBlock
        {
            Text = "ترمینال ویندوز که فارسی و عربی را درست می‌نشاند", FontFamily = new FontFamily("Vazirmatn"),
            FontSize = 23, Foreground = new SolidColorBrush(Mist), Margin = new Thickness(0, 14, 0, 0), TextAlignment = TextAlignment.Right,
            FlowDirection = FlowDirection.RightToLeft
        };
        tagline.Foreground.Freeze();
        copy.Children.Add(tagline);

        var chips = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 26, 0, 0), FlowDirection = FlowDirection.RightToLeft };
        // RTL order: the first item ends up right-most, which is where the eye starts.
        foreach (var (label, warm) in new[] { ("Windows 10 / 11", false), ("فارسی · عربی · English", true), ("Smart RTL", false) })
        {
            var chip = new Border
            {
                CornerRadius = new CornerRadius(13), Padding = new Thickness(14, 6, 14, 6), Margin = new Thickness(10, 0, 0, 0),
                BorderThickness = new Thickness(1), BorderBrush = new SolidColorBrush(warm ? Color.FromArgb(170, 227, 179, 65) : Color.FromArgb(70, 150, 160, 184)),
                Background = new SolidColorBrush(warm ? Color.FromArgb(16, 227, 179, 65) : Color.FromArgb(10, 255, 255, 255))
            };
            chip.BorderBrush.Freeze(); chip.Background.Freeze();
            var l = new TextBlock { Text = label, FontSize = 14, FontFamily = new FontFamily("Vazirmatn"), Foreground = new SolidColorBrush(warm ? Amber : Ink), VerticalAlignment = VerticalAlignment.Center };
            l.Foreground.Freeze(); chip.Child = l; chips.Children.Add(chip);
        }
        copy.Children.Add(chips);
        root.Children.Add(copy);

        // A teal hairline along the bottom, the one deliberate accent.
        var line = new Border { Height = 3, VerticalAlignment = VerticalAlignment.Bottom, Background = new LinearGradientBrush(Color.FromArgb(0, 94, 234, 212), Teal, new Point(0, 0), new Point(1, 0)) };
        line.Background.Freeze(); root.Children.Add(line);
        return root;
    }
}
