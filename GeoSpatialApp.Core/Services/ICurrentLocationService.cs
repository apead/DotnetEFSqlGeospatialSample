using GeoSpatialApp.Core.Models;

namespace GeoSpatialApp.Core.Services;

public interface ICurrentLocationService
{
    Task<MapCenter> GetCurrentLocationAsync(CancellationToken cancellationToken);
}
