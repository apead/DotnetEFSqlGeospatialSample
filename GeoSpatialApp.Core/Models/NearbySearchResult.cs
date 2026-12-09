namespace GeoSpatialApp.Core.Models;

public sealed record NearbySearchResult(
    MapCenter Center,
    double RadiusKm,
    IReadOnlyList<NearbyLocation> Locations);
