using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;
/* UNCOMMENT the line below to use Approov SDK */
//using Approov;

namespace ShapesApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		// Approov starts here, once, before the first request. Initialize resets the Approov settings,
		// so the other ApproovService lines come after it.
		/* UNCOMMENT the line below to use Approov SDK */
		//ApproovService.Initialize("<enter-your-config-string-here>");
		// Add substitution header: Uncomment if using SECRETS-PROTECTION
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
