using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
// *** STEP 4: UNCOMMENT THE LINE BELOW TO ADD APPROOV ***
//using Approov;

namespace ShapesApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// Approov starts here, once, before the first request. Initialize resets the Approov settings,
		// so the other ApproovService lines come after it.
		// *** STEP 4: UNCOMMENT THE LINE BELOW AND ADD YOUR CONFIG STRING ***
		//ApproovService.Initialize("<enter-your-config-string-here>");

#if DEBUG
		// *** STEP 5: UNCOMMENT THE LINE BELOW AND ADD YOUR DEV KEY ***
		//ApproovService.SetDevKey("<enter-your-dev-key-here>");
#endif

		// *** STEP 9: UNCOMMENT THE LINE BELOW TO PROTECT THE API KEY ***
		//ApproovService.AddSubstitutionHeader("Api-Key", null);

		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
            .UseMauiCommunityToolkit();

#if DEBUG
		builder.Logging.AddDebug();
#endif
		// Results of the Shapes requests are shown on the main thread
		ShapesApp.Shapes.ShapesRequest.Shared.Post = MainThread.BeginInvokeOnMainThread;
		ShapesApp.Shapes.Typography.Register();

		return builder.Build();
	}
}
