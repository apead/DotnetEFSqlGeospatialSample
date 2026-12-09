-- Connect to the SQL Server instance configured in appsettings.json first.
USE [GeoSpatialDemo];
GO

-- Find all locations within the selected radius of a GPS point.
-- Change these values to search from another point or distance.
DECLARE @CurrentLatitude DECIMAL(10, 8) = -33.93273020;  -- UWC main campus
DECLARE @CurrentLongitude DECIMAL(11, 8) = 18.62864000;
DECLARE @RadiusInKm DECIMAL(10, 2) = 5.0;

DECLARE @CurrentLocation geography = geography::Point(@CurrentLatitude, @CurrentLongitude, 4326);
DECLARE @RadiusInMeters FLOAT = @RadiusInKm * 1000;

SELECT 
    ID AS LocationID,
    LocationName,
    Latitude,
    Longitude,
    ROUND(Location.STDistance(@CurrentLocation), 2) AS DistanceInMeters,
    ROUND(Location.STDistance(@CurrentLocation) / 1000, 2) AS DistanceInKm
FROM dbo.Locations
WHERE Location.STDistance(@CurrentLocation) <= @RadiusInMeters
ORDER BY Location.STDistance(@CurrentLocation);
