using GeoSpatialApp.Core.Models;
using GeoSpatialApp.Core.Services;

namespace GeoSpatialApp.Services;

public sealed class CurrentLocationService : ICurrentLocationService
{
    public async Task<MapCenter> GetCurrentLocationAsync(CancellationToken cancellationToken)
    {
        try
        {
            var permission = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (permission != PermissionStatus.Granted)
            {
                throw new LocationLookupException(
                    "Location permission was denied. Allow location access in Android settings, or tap the map.");
            }

            var location = await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(15)),
                cancellationToken);

            return location is null
                ? throw new LocationLookupException("No GPS fix is available. Try again outside, or tap the map.")
                : new MapCenter(location.Latitude, location.Longitude);
        }
        catch (FeatureNotEnabledException ex)
        {
            throw new LocationLookupException("Turn on Android location services, or tap the map.", ex);
        }
        catch (FeatureNotSupportedException ex)
        {
            throw new LocationLookupException("This device cannot provide a GPS location. Tap the map instead.", ex);
        }
        catch (PermissionException ex)
        {
            throw new LocationLookupException("Allow location access in Android settings, or tap the map.", ex);
        }
    }
}
