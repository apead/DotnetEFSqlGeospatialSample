using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using GeoSpatialApi.Data;
using GeoSpatialApi.DTOs;
using System.Reflection;
using System.Data;

namespace GeoSpatialApi.Services;

public class GeoSpatialService : IGeoSpatialService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<GeoSpatialService> _logger;
    private static string? _sqlQuery;

    public GeoSpatialService(ApplicationDbContext context, ILogger<GeoSpatialService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IEnumerable<LocationResult>> GetLocationsWithinRadiusAsync(
        decimal latitude, 
        decimal longitude, 
        decimal radiusKm)
    {
        if (_sqlQuery == null)
        {
            _sqlQuery = LoadEmbeddedSqlQuery();
        }

        var radiusInMeters = (double)(radiusKm * 1000);

        var currentLocation = Microsoft.SqlServer.Types.SqlGeography.Point(
            (double)latitude,
            (double)longitude,
            4326);

        var locationParam = new SqlParameter("@CurrentLocation", SqlDbType.Udt)
        {
            UdtTypeName = "geography",
            Value = currentLocation
        };

        var radiusParam = new SqlParameter("@RadiusInMeters", SqlDbType.Float)
        {
            Value = radiusInMeters
        };

        var locations = await _context.Database
            .SqlQueryRaw<LocationResult>(
                _sqlQuery,
                locationParam,
                radiusParam)
            .ToListAsync();

        _logger.LogInformation(
            "Found {Count} locations within {Radius}km of ({Lat}, {Lon})",
            locations.Count, radiusKm, latitude, longitude);

        return locations;
    }

    private static string LoadEmbeddedSqlQuery()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = "GeoSpatialApi.Queries.LocationsWithinRadius.sql";

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new InvalidOperationException($"Could not find embedded resource: {resourceName}");
        }

        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
