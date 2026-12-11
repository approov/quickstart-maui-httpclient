#nullable enable

using Microsoft.Maui.Handlers;

namespace ShapesApp.Shapes;

/// <summary>
/// Semibold (600) text in the system font. MAUI only offers regular and bold, so labels with
/// <c>Typography.Semibold="True"</c> get the platform's own semibold face: SF Pro Semibold on iOS and
/// sans-serif-medium on Android. The size still follows the user's text size setting.
/// </summary>
public static class Typography
{
    public static readonly BindableProperty SemiboldProperty =
        BindableProperty.CreateAttached("Semibold", typeof(bool), typeof(Typography), false);

    public static bool GetSemibold(BindableObject view) => (bool)view.GetValue(SemiboldProperty);

    public static void SetSemibold(BindableObject view, bool value) => view.SetValue(SemiboldProperty, value);

    /// <summary>Called once from MauiProgram.</summary>
    public static void Register()
    {
        LabelHandler.Mapper.AppendToMapping("Font", (handler, label) =>
        {
            if (label is not BindableObject view || !GetSemibold(view)) return;
#if ANDROID
            handler.PlatformView.Typeface = Android.Graphics.Typeface.Create("sans-serif-medium", Android.Graphics.TypefaceStyle.Normal);
#elif IOS
            handler.PlatformView.Font = UIKit.UIFont.SystemFontOfSize(handler.PlatformView.Font.PointSize, UIKit.UIFontWeight.Semibold);
#endif
        });
    }
}
