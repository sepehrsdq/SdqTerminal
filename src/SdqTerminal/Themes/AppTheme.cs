using System.Windows;
using System.Windows.Media;

namespace SdqTerminal;

public enum AppThemeKind
{
    Dark,
    Light
}

    public static class AppFonts
{
    // The terminal face is monospaced so every cell has one width. None of
    // the Windows monospaced faces carry Arabic letters, so right-to-left
    // runs take a dedicated Persian face instead of an unpredictable
    // system fallback: Vazirmatn when it is installed (real Persian yeh,
    // keheh, digits and ZWNJ), otherwise Segoe UI, which ships with every
    // supported Windows and has complete Arabic coverage.
    public const string Terminal = "Cascadia Mono, Consolas";
    public const string Persian = "Vazirmatn, Segoe UI, Tahoma";
    public const string TerminalPreview = "'Cascadia Mono','Consolas','Vazirmatn','Segoe UI',Tahoma";
    public const string Ui = "Segoe UI";

    public const double TerminalSize = 13;

    // One type scale for the window chrome. Nothing picks a size outside it.
    public const double Caption = 11;      // status bar, hints
    public const double Body = 12;         // menu rows, tab titles, inputs
    public const double BodyStrong = 12.5; // tab title (active), brand
    public const double Title = 13;        // palette title, dialog headings

    public static FontFamily TerminalFamily { get; } = new(Terminal);
    public static FontFamily PersianFamily { get; } = new(Persian);
    public static FontFamily UiFamily { get; } = new(Ui);

    // The face actually used for a run: the emoji face for symbols, a real
    // Persian face for right-to-left text, and the chosen monospaced face
    // for everything else.
    public static FontFamily FamilyFor(string text, bool rightToLeft, FontFamily terminal) =>
        text.EnumerateRunes().Any(rune => rune.Value >= 0x1f000) ? new FontFamily("Segoe UI Emoji")
        : rightToLeft ? PersianFamily
        : terminal;
}

public static class AppTheme
{
    private static readonly TerminalColor[] LightForegrounds =
    [
        new(36, 41, 47),
        new(207, 34, 46),
        new(17, 99, 41),
        new(125, 78, 0),
        new(5, 80, 174),
        new(130, 80, 223),
        new(27, 124, 131),
        new(87, 96, 106),
        new(110, 119, 129),
        new(164, 14, 38),
        new(26, 127, 55),
        new(99, 60, 1),
        new(9, 105, 218),
        new(130, 80, 223),
        new(49, 146, 170),
        new(36, 41, 47)
    ];

    // Applications pick colors assuming a dark screen, so explicit
    // backgrounds become light tints that keep the remapped text readable.
    private static readonly TerminalColor[] LightBackgrounds =
    [
        new(246, 248, 250),
        new(255, 235, 233),
        new(218, 251, 225),
        new(255, 248, 197),
        new(221, 244, 255),
        new(251, 239, 255),
        new(216, 243, 246),
        new(208, 215, 222),
        new(208, 215, 222),
        new(255, 206, 203),
        new(172, 238, 187),
        new(255, 236, 153),
        new(182, 227, 255),
        new(236, 215, 255),
        new(179, 233, 239),
        new(234, 238, 242)
    ];

    public static AppThemeKind Current { get; private set; } = AppThemeKind.Dark;

    // The selected color scheme, or null for the built-in colors of the theme.
    public static ColorScheme? Scheme { get; private set; }

    public static bool IsLight => Current == AppThemeKind.Light;

    public static TerminalColor DefaultForeground =>
        Scheme?.DefaultForeground ?? (IsLight ? new(36, 41, 47) : new(224, 228, 240));

    // A touch lighter than pure near-black: text on it reads softer, and the
    // navy tint keeps the body in the same family as the glass frame.
    public static TerminalColor DefaultBackground =>
        Scheme?.DefaultBackground ?? (IsLight ? new(255, 255, 255) : new(14, 15, 20));

    public static TerminalColor MapForeground(TerminalColor color, int? paletteIndex = null) =>
        paletteIndex is not (>= 0 and < 16) ? color
        : Scheme is not null ? Scheme.Text(paletteIndex.Value)
        : IsLight ? LightForegrounds[paletteIndex.Value]
        : color;

    public static TerminalColor MapBackground(TerminalColor color, int? paletteIndex = null) =>
        paletteIndex is not (>= 0 and < 16) ? color
        : Scheme is not null ? Scheme.Fill(paletteIndex.Value)
        : IsLight ? LightBackgrounds[paletteIndex.Value]
        : color;

    internal static TerminalColor DefaultAnsiForeground(AppThemeKind theme, int index) =>
        theme == AppThemeKind.Light ? LightForegrounds[index] : ColorScheme.Find("Campbell")!.Text(index);

    public static Color TabAccent => IsLight ? Rgb(12, 150, 136) : Rgb(94, 234, 212);
    public static Color TabIcon => IsLight ? Rgb(100, 111, 125) : Rgb(160, 170, 190);
    public static Color ActiveTabText => IsLight ? Rgb(20, 24, 32) : Rgb(246, 248, 255);
    public static Color InactiveTabText => IsLight ? Rgb(104, 114, 132) : Rgb(168, 178, 198);
    // Dark: a white wash lifts the active tab. Light: a cool tint with a darker
    // edge lifts it off the white glass.
    public static Color ActiveTab => IsLight ? Color.FromRgb(255, 255, 255) : Color.FromArgb(36, 255, 255, 255);
    public static Color HoverTab => IsLight ? Color.FromArgb(40, 60, 72, 110) : Color.FromArgb(18, 255, 255, 255);
    public static Color TabSeparator => IsLight ? Rgb(205, 210, 216) : Rgb(58, 62, 80);
    public static Color TabBorder => IsLight ? Color.FromArgb(110, 60, 72, 110) : Color.FromArgb(46, 255, 255, 255);
    public static Color SearchHighlight => IsLight ? Color.FromArgb(70, 255, 176, 0) : Color.FromArgb(58, 255, 214, 10);
    public static Color SearchCurrent => IsLight ? Color.FromArgb(140, 255, 176, 0) : Color.FromArgb(120, 255, 214, 10);
    public static Color CursorFill => IsLight ? Color.FromArgb(90, 36, 41, 47) : Color.FromArgb(80, 200, 212, 240);
    public static Color CursorBorder => IsLight ? Rgb(110, 119, 129) : Color.FromArgb(150, 205, 215, 240);
    public static Color ScrollTrack => IsLight ? Color.FromArgb(10, 0, 0, 0) : Color.FromArgb(16, 255, 255, 255);
    public static Color ScrollThumb => IsLight ? Color.FromArgb(105, 0, 0, 0) : Color.FromArgb(110, 255, 255, 255);
    public static Color ScrollThumbHover => IsLight ? Color.FromArgb(150, 0, 0, 0) : Color.FromArgb(170, 255, 255, 255);
    public static Color ScrollThumbPressed => IsLight ? Color.FromArgb(185, 0, 0, 0) : Color.FromArgb(210, 255, 255, 255);

    // The curtain sits behind the glass frame. It is a frozen gradient, so it
    // costs nothing per frame; only the thin frame in front of it is layered.
    public static Brush CurtainBrush
    {
        get
        {
            // Dark: deep navy into teal ink. Light: a cool sky into pale mint,
            // saturated enough that white glass still reads as a raised layer.
            var brush = new LinearGradientBrush(
                IsLight ? Rgb(196, 214, 240) : Rgb(24, 30, 62),
                IsLight ? Rgb(186, 226, 220) : Rgb(14, 52, 68),
                new Point(0, 0), new Point(1, 1));
            brush.Freeze();
            return brush;
        }
    }

    // Glass is a vertical sheen. In the dark theme it is a faint white highlight
    // fading out; in the light theme it is an almost-white pane with a soft grey
    // edge, so the frame sits above the saturated curtain instead of vanishing
    // into it.
    private static Brush Glass(double topAlpha)
    {
        var alpha = (byte)(topAlpha * 255);
        LinearGradientBrush brush;
        if (IsLight)
        {
            brush = new LinearGradientBrush(
                Color.FromArgb(255, 252, 253, 255), Color.FromArgb(236, 238, 243, 250),
                new Point(0, 0), new Point(0, 1));
        }
        else
        {
            brush = new LinearGradientBrush(
                Color.FromArgb(alpha, 255, 255, 255), Color.FromArgb(0, 255, 255, 255),
                new Point(0, 0), new Point(0, 1));
        }
        brush.Freeze();
        return brush;
    }

    // A scheme switches to its own dark or light theme.
    public static void Apply(AppThemeKind theme, ColorScheme? scheme = null)
    {
        Current = scheme?.Theme ?? theme;
        Scheme = scheme;
        theme = Current;
        TerminalBuffer.DefaultForeground = DefaultForeground;
        TerminalBuffer.DefaultBackground = DefaultBackground;
        var light = theme == AppThemeKind.Light;
        var resources = Application.Current.Resources;

        void Set(string key, byte r, byte g, byte b, byte lr, byte lg, byte lb)
        {
            resources[key] = Frozen(light ? Rgb(lr, lg, lb) : Rgb(r, g, b));
        }

        // Dark: every surface is a cool navy rather than neutral grey, so the
        // teal accent and the curtain behind the frame stay in one family.
        // Light: cool white surfaces over the saturated curtain, with slate
        // hairlines so the layers separate without getting heavy.
        Set("TerminalBackgroundBrush", 14, 15, 20, 255, 255, 255);
        Set("TerminalForegroundBrush", 224, 228, 240, 36, 41, 47);
        Set("TitleBarBrush", 26, 30, 48, 252, 253, 255);
        Set("ToolbarBrush", 26, 30, 48, 252, 253, 255);
        Set("ToolbarBorderBrush", 58, 66, 96, 198, 208, 230);
        Set("HeaderSeparatorBrush", 44, 50, 78, 206, 214, 236);
        Set("ChipBackgroundBrush", 30, 36, 60, 255, 255, 255);
        Set("ChipBorderBrush", 70, 84, 128, 178, 196, 232);
        Set("StatusBarBrush", 22, 26, 42, 250, 252, 255);
        Set("StatusBarForegroundBrush", 168, 178, 198, 78, 88, 108);
        Set("StatusAccentBrush", 94, 234, 212, 10, 118, 106);
        Set("SearchPanelBrush", 28, 33, 54, 255, 255, 255);
        Set("SearchPanelBorderBrush", 66, 78, 118, 190, 204, 236);
        Set("PaletteBackgroundBrush", 26, 31, 50, 255, 255, 255);
        Set("PaletteListBrush", 22, 27, 44, 248, 250, 254);
        Set("PaletteSelectionBrush", 48, 58, 92, 224, 234, 252);
        Set("PaletteForegroundBrush", 236, 240, 250, 28, 33, 44);
        Set("ChromeForegroundBrush", 222, 228, 244, 31, 37, 50);
        Set("ChromeStrongForegroundBrush", 248, 250, 255, 12, 16, 24);
        Set("MutedForegroundBrush", 158, 168, 192, 88, 98, 118);
        Set("AccentBrush", 94, 234, 212, 12, 140, 126);
        Set("FocusBrush", 168, 150, 255, 98, 80, 220);
        Set("MenuBackgroundBrush", 26, 30, 48, 255, 255, 255);
        Set("MenuBorderBrush", 62, 72, 108, 184, 198, 232);
        Set("MenuHighlightBrush", 50, 60, 96, 222, 234, 254);
        Set("MenuOpenBrush", 44, 52, 86, 210, 224, 250);
        Set("SeparatorBrush", 52, 60, 92, 212, 220, 240);
        Set("CaptionHoverBrush", 54, 62, 96, 206, 218, 244);
        Set("CaptionPressedBrush", 72, 82, 122, 190, 204, 236);
        Set("ButtonPressedBrush", 64, 74, 112, 200, 212, 240);
        Set("RoundButtonHoverBrush", 56, 64, 98, 210, 222, 246);
        Set("RoundButtonPressedBrush", 74, 84, 124, 194, 208, 238);
        Set("RoundButtonFocusBrush", 52, 66, 104, 176, 206, 246);

        // The glass layers. The curtain is opaque and painted once; the sheen
        // and edge are translucent and let it through.
        resources["CurtainBrush"] = CurtainBrush;
        resources["GlassSheenBrush"] = Glass(light ? .55 : .11);
        // The hairline edge is a highlight in the dark theme and a soft grey
        // shadow-line in the light theme, where a white edge would disappear.
        resources["GlassEdgeBrush"] = Frozen(light ? Color.FromArgb(70, 60, 72, 110) : Color.FromArgb(44, 255, 255, 255));
        resources["GlassSoftBrush"] = light ? Glass(.55) : Frozen(Color.FromArgb(22, 255, 255, 255));

        if (scheme is not null)
        {
            resources["TerminalBackgroundBrush"] = Frozen(ToColor(scheme.DefaultBackground));
            resources["TerminalForegroundBrush"] = Frozen(ToColor(scheme.DefaultForeground));
        }

        resources["ScrimBrush"] = Frozen(Color.FromArgb(126, 0, 0, 0));
        resources["SearchHighlightBrush"] = Frozen(SearchHighlight);
        resources["SearchCurrentBrush"] = Frozen(SearchCurrent);

        // Menus in the window share the terminal scrollbar style.
        resources["ScrollTrackBrush"] = Frozen(ScrollTrack);
        resources["ScrollThumbBrush"] = Frozen(ScrollThumb);
        resources["ScrollThumbHoverBrush"] = Frozen(ScrollThumbHover);
        resources["ScrollThumbPressedBrush"] = Frozen(ScrollThumbPressed);
    }

    private static SolidColorBrush Frozen(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    private static Color ToColor(TerminalColor color) =>
        Color.FromRgb(color.Red, color.Green, color.Blue);

    private static Color Rgb(byte red, byte green, byte blue) =>
        Color.FromRgb(red, green, blue);
}
