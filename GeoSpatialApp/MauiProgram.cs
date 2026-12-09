using GeoSpatialApp.Core.Services;
using GeoSpatialApp.Core.ViewModels;
using GeoSpatialApp.Services;
using Microsoft.Extensions.Logging;

namespace GeoSpatialApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.UseMauiMaps()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		builder.Services.AddSingleton(_ => new HttpClient(ApiHttpClientHandlerFactory.Create())
		{
			Timeout = TimeSpan.FromSeconds(20)
		});
		builder.Services.AddSingleton<IGeoSpatialApiClient, GeoSpatialApiClient>();
		builder.Services.AddSingleton<ICurrentLocationService, CurrentLocationService>();
		builder.Services.AddSingleton<NearbyViewModel>();
		builder.Services.AddSingleton<MainPage>();
		builder.Services.AddSingleton<AppShell>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
