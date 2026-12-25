using System.Windows;
using System.Windows.Media;
using SdqTerminal;

internal static partial class Program
{
    // The glass redesign must stay readable in both themes. These ratios are
    // computed from the theme's own colors with the WCAG formula, so they do
    // not depend on a screenshot or on the machine's font rendering.
    private static void CheckGlassContrast()
    {
        if (Application.Current is null) _ = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        static double Channel(byte value)
        {
            var s = value / 255.0;
            return s <= .04045 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4);
        }
        static double Luminance(Color c) => .2126 * Channel(c.R) + .7152 * Channel(c.G) + .0722 * Channel(c.B);
        static double Ratio(Color a, Color b)
        {
            var x = Luminance(a); var y = Luminance(b);
            return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05);
        }
        // Composite a translucent glass color over the curtain it sits on, the
        // way the window actually paints it.
        static Color Over(Color top, Color bottom)
        {
            var a = top.A / 255.0;
            return Color.FromRgb(
                (byte)Math.Round(top.R * a + bottom.R * (1 - a)),
                (byte)Math.Round(top.G * a + bottom.G * (1 - a)),
                (byte)Math.Round(top.B * a + bottom.B * (1 - a)));
        }
        Color Brush(string key) => Application.Current.Resources[key] switch
        {
            SolidColorBrush solid => solid.Color,
            LinearGradientBrush gradient => gradient.GradientStops[0].Color,
            var other => throw new Exception($"{key} is {other?.GetType().Name}, expected a solid or gradient brush")
        };

        try
        {
            foreach (var theme in new[] { AppThemeKind.Dark, AppThemeKind.Light })
            {
                AppTheme.Apply(theme);
                var curtain = theme == AppThemeKind.Dark ? Color.FromRgb(24, 30, 62) : Color.FromRgb(196, 214, 240);
                var titleBar = theme == AppThemeKind.Dark ? Over(Brush("GlassSheenBrush"), curtain) : Brush("GlassSheenBrush");
                void Require(string name, Color foreground, Color background, double minimum)
                {
                    var ratio = Ratio(foreground, background);
                    if (ratio < minimum)
                        throw new Exception($"{theme}: {name} contrast {ratio:F2} is below {minimum} ({foreground} on {background})");
                }
                Require("active tab title", AppTheme.ActiveTabText, titleBar, 4.5);
                Require("inactive tab title", AppTheme.InactiveTabText, titleBar, 4.5);
                Require("chrome text", Brush("ChromeForegroundBrush"), titleBar, 4.5);
                Require("muted text", Brush("MutedForegroundBrush"), titleBar, 4.5);
                static Color ToColor(TerminalColor c) => Color.FromRgb(c.Red, c.Green, c.Blue);
                Require("terminal text", ToColor(AppTheme.DefaultForeground), ToColor(AppTheme.DefaultBackground), 4.5);
                var status = theme == AppThemeKind.Dark ? Over(Brush("GlassSoftBrush"), curtain) : Brush("GlassSoftBrush");
                Require("status profile", Brush("StatusAccentBrush"), status, 4.5);
                Require("status directory", Brush("StatusBarForegroundBrush"), status, 4.5);
                Require("chip label", Brush("ChromeStrongForegroundBrush"), Brush("ChipBackgroundBrush"), 4.5);
                // Non-text marks only need 3:1.
                Require("accent underline (non-text)", AppTheme.TabAccent, titleBar, 3.0);
                Require("focus ring (non-text)", Brush("FocusBrush"), titleBar, 3.0);
            }
            Console.WriteLine("PASS midnight-glass theme keeps WCAG AA text contrast in dark and light");
        }
        finally { AppTheme.Apply(AppThemeKind.Dark); }
    }
}
