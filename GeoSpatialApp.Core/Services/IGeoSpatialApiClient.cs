using GeoSpatialApp.Core.Models;

namespace GeoSpatialApp.Core.Services;

public interface IGeoSpatialApiClient
{
    Task<IReadOnlyList<NearbyLocation>> FindNearbyAsync(
        Uri baseUri, MapCenter center, double radiusKm, CancellationToken cancellationToken);
}
