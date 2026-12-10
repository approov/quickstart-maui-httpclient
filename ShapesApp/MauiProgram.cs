using CommunityToolkit.Maui;
using Microsoft.Extensions.Logging;

namespace ShapesApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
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
