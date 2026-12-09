using GeoSpatialApi.DTOs;

namespace GeoSpatialApi.Services;

public interface IGeoSpatialService
{
    Task<IEnumerable<LocationResult>> GetLocationsWithinRadiusAsync(decimal latitude, decimal longitude, decimal radiusKm);
}
