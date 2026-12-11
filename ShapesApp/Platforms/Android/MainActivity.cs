using Android.App;
using Android.Content.PM;
using Android.Content.Res;
using Android.OS;
using AndroidX.Core.View;

namespace ShapesApp;

[Activity(Theme = "@style/Maui.SplashTheme", MainLauncher = true, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
public class MainActivity : MauiAppCompatActivity
{
	protected override void OnCreate(Bundle? savedInstanceState)
	{
		base.OnCreate(savedInstanceState);
		// Phones are portrait only; tablets show a centred column in any orientation
		if (Resources?.Configuration?.SmallestScreenWidthDp < 600)
			RequestedOrientation = ScreenOrientation.Portrait;
		ColourSystemBars();
	}

	public override void OnConfigurationChanged(Configuration newConfig)
	{
		base.OnConfigurationChanged(newConfig);
		ColourSystemBars();
	}

	// The status and navigation bars take the canvas colour, with dark icons in light mode
	void ColourSystemBars()
	{
		if (Window == null || Resources?.Configuration == null) return;
		var dark = (Resources.Configuration.UiMode & UiMode.NightMask) == UiMode.NightYes;
		var canvas = Android.Graphics.Color.ParseColor(dark ? "#111114" : "#FAF9F6");
#pragma warning disable CA1422 // ignored from Android 15, where the app draws behind the bars
		Window.SetStatusBarColor(canvas);
		Window.SetNavigationBarColor(canvas);
#pragma warning restore CA1422
		var bars = WindowCompat.GetInsetsController(Window, Window.DecorView);
		bars.AppearanceLightStatusBars = !dark;
		bars.AppearanceLightNavigationBars = !dark;
	}
}
