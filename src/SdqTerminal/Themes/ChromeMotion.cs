using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace SdqTerminal;

// Short, meaningful motion for the window chrome. Nothing here runs per frame:
// every animation is a one-shot triggered by a user action, and all of them turn
// into a no-op when the system asks for reduced motion.
internal static class ChromeMotion
{
    public const int RevealMilliseconds = 170;
    public const int HoverMilliseconds = 110;

    public static bool ReducedMotion =>
        SystemParameters.ClientAreaAnimation == false ||
        SystemParameters.MenuAnimation == false;

    // Fades an overlay panel in and lifts it a few pixels, after the panel has
    // been made visible. Visibility itself stays owned by the caller, so the
    // panel's state is never ambiguous.
    public static void Reveal(FrameworkElement element, double distance = 8)
    {
        if (ReducedMotion || element is null) return;
        element.BeginAnimation(UIElement.OpacityProperty, null);
        element.BeginAnimation(UIElement.RenderTransformProperty, null);
        if (element.RenderTransform is not TranslateTransform)
            element.RenderTransform = new TranslateTransform(0, distance);
        else
            ((TranslateTransform)element.RenderTransform).Y = distance;

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(RevealMilliseconds)) { FillBehavior = FillBehavior.Stop };
        var slide = new DoubleAnimation(distance, 0, TimeSpan.FromMilliseconds(RevealMilliseconds))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
            FillBehavior = FillBehavior.Stop
        };
        element.BeginAnimation(UIElement.OpacityProperty, fade);
        element.RenderTransform.BeginAnimation(TranslateTransform.YProperty, slide);
    }

    // A new tab settles in with a brief fade instead of popping.
    public static void Settle(FrameworkElement element)
    {
        if (ReducedMotion || element is null) return;
        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(RevealMilliseconds)) { FillBehavior = FillBehavior.Stop };
        element.BeginAnimation(UIElement.OpacityProperty, fade);
    }
}
