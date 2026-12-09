namespace GeoSpatialApi.DTOs;

public class LocationResult
{
    public int LocationID { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public double DistanceInMeters { get; set; }
    public double DistanceInKm { get; set; }
}
