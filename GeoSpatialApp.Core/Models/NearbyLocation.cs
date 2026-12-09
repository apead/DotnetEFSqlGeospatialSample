namespace GeoSpatialApp.Core.Models;

public sealed record NearbyLocation
{
    public int LocationID { get; init; }
    public string LocationName { get; init; } = string.Empty;
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public double DistanceInMeters { get; init; }
    public double DistanceInKm { get; init; }
}
