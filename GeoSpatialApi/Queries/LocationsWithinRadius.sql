-- Find all locations within a specified radius of a GPS point
SELECT 
    ID as LocationID,
    LocationName,
    Latitude,
    Longitude,
    ROUND(Location.STDistance(@CurrentLocation), 2) AS DistanceInMeters,
    ROUND(Location.STDistance(@CurrentLocation) / 1000, 2) AS DistanceInKm
FROM Locations
WHERE Location.STDistance(@CurrentLocation) <= @RadiusInMeters
ORDER BY Location.STDistance(@CurrentLocation);
