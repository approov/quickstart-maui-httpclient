#nullable enable

namespace ShapesApp.Shapes;

/// <summary>The few things the screen needs from Android or iOS directly.</summary>
public static class PlatformInfo
{
    /// <summary>
    /// True when the user asked for less motion: iOS Reduce Motion, or Android "Remove animations"
    /// (animator duration scale 0). The spinner then stops turning and the shape does not scale.
    /// </summary>
    public static bool ReduceMotion
    {
        get
        {
#if ANDROID
            var resolver = Android.App.Application.Context.ContentResolver;
            return Android.Provider.Settings.Global.GetFloat(resolver, Android.Provider.Settings.Global.AnimatorDurationScale, 1f) == 0f;
#elif IOS
            return UIKit.UIAccessibility.IsReduceMotionEnabled;
#else
            return false;
#endif
        }
    }

    /// <summary>Android 13 and later show their own confirmation when an app copies to the clipboard.</summary>
    public static bool SystemConfirmsCopy
    {
        get
        {
#if ANDROID
            return OperatingSystem.IsAndroidVersionAtLeast(33);
#else
            return false;
#endif
        }
    }

    /// <summary>
    /// Makes Android read changes to this view out loud (accessibilityLiveRegion="polite"). Returns false where
    /// there are no live regions; the screen then announces each result itself.
    /// </summary>
    public static bool MakeLiveRegion(View view)
    {
#if ANDROID
        if (view.Handler?.PlatformView is Android.Views.View platformView)
        {
            platformView.AccessibilityLiveRegion = Android.Views.AccessibilityLiveRegion.Polite;
            return true;
        }
#endif
        return false;
    }
}
