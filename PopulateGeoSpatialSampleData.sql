-- Replaces ALL existing Locations rows with UWC-area landmarks and resets IDs.
-- Run SamspleLocationsTableCreate.sql first if the table does not exist.
-- Coordinate references are listed beside each row; these are approximate site
-- points, not surveyed positions, entrances, or navigation instructions.
-- OpenStreetMap-derived data: (c) OpenStreetMap contributors, ODbL 1.0.
-- https://www.openstreetmap.org/copyright
USE [GeoSpatialDemo];
GO

SET NOCOUNT ON;
SET XACT_ABORT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;

IF OBJECT_ID(N'dbo.Locations', N'U') IS NULL
    THROW 50001, 'Run SamspleLocationsTableCreate.sql before loading the UWC landmarks.', 1;

BEGIN TRY
    BEGIN TRANSACTION;

    DELETE FROM dbo.Locations;
    SET IDENTITY_INSERT dbo.Locations ON;

    INSERT INTO dbo.Locations (ID, LocationName, Latitude, Longitude)
    VALUES
        -- https://www.openstreetmap.org/way/61134873
        (1, N'UWC - Main campus', -33.93273020, 18.62864000),
        -- https://www.openstreetmap.org/way/995178948
        (2, N'UWC - Library and Mayibuye Archives', -33.93338580, 18.62732190),
        -- https://en.wikipedia.org/wiki/University_of_the_Western_Cape_Stadium
        (3, N'UWC - Stadium', -33.93499300, 18.63412100),
        -- https://www.openstreetmap.org/way/61134855
        (4, N'Cape Flats Nature Reserve', -33.93633500, 18.62205940),
        -- https://www.openstreetmap.org/node/7334837346
        (5, N'Unibell railway station', -33.93704560, 18.62859530),
        -- https://en.wikipedia.org/wiki/Cape_Peninsula_University_of_Technology
        (6, N'CPUT - Bellville campus', -33.93222000, 18.64028000),
        -- https://en.wikipedia.org/wiki/Tygerberg_Hospital
        (7, N'Tygerberg Hospital', -33.91100000, 18.61000000),
        -- https://en.wikipedia.org/wiki/Bellville_railway_station
        (8, N'Bellville railway station', -33.90650000, 18.62750000),
        -- https://www.openstreetmap.org/way/449977893
        (9, N'Bellville Public Library', -33.90237790, 18.62456220),
        -- https://www.openstreetmap.org/way/169134251
        (10, N'Parow Centre', -33.90582180, 18.59785090),
        -- https://www.openstreetmap.org/way/492078395
        (11, N'Jack Muller and Danie Uys Park', -33.89040390, 18.62759500),
        -- https://en.wikipedia.org/wiki/Bellville_Stadium
        (12, N'Bellville Stadium', -33.88122780, 18.63316940),
        -- https://en.wikipedia.org/wiki/Bellville_Velodrome
        (13, N'Bellville Velodrome (landmark site)', -33.87979170, 18.63351110),
        -- https://en.wikipedia.org/wiki/Tyger_Valley_Centre
        (14, N'Tyger Valley Centre', -33.87370000, 18.63400000),
        -- https://en.wikipedia.org/wiki/Tygerberg_Nature_Reserve
        (15, N'Tygerberg Nature Reserve', -33.87830000, 18.59720000),
        -- https://en.wikipedia.org/wiki/Cape_Town_International_Airport
        (16, N'Cape Town International Airport (reference point)', -33.96944000, 18.59722000);

    SET IDENTITY_INSERT dbo.Locations OFF;
    DBCC CHECKIDENT (N'dbo.Locations', RESEED, 16) WITH NO_INFOMSGS;

    COMMIT TRANSACTION;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;

    SET IDENTITY_INSERT dbo.Locations OFF;
    THROW;
END CATCH;

DECLARE @Uwc geography = geography::Point(-33.93273020, 18.62864000, 4326);

SELECT COUNT(*) AS TotalLandmarks FROM dbo.Locations;

SELECT
    r.RadiusKm,
    COUNT(l.ID) AS LandmarksWithinRadius
FROM (VALUES (1), (2), (3), (5), (10)) AS r(RadiusKm)
LEFT JOIN dbo.Locations AS l ON l.Location.STDistance(@Uwc) <= r.RadiusKm * 1000
GROUP BY r.RadiusKm
ORDER BY r.RadiusKm;

SELECT
    ID AS LocationID,
    LocationName,
    Latitude,
    Longitude,
    CAST(Location.STDistance(@Uwc) / 1000 AS DECIMAL(10, 3)) AS DistanceFromUwcKm
FROM dbo.Locations
ORDER BY Location.STDistance(@Uwc);
