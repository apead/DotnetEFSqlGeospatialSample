-- Drop table if it exists (optional - remove if you want to preserve data)
SET QUOTED_IDENTIFIER ON;
GO

IF EXISTS (SELECT * FROM sys.tables WHERE name = 'Locations')
BEGIN
    DROP TABLE Locations;
END
GO

-- Create the Locations table
CREATE TABLE Locations (
    ID INT PRIMARY KEY IDENTITY(1,1),
    LocationName NVARCHAR(200) NOT NULL,
    Latitude DECIMAL(10, 8) NOT NULL,
    Longitude DECIMAL(11, 8) NOT NULL,
    Location AS geography::Point(Latitude, Longitude, 4326) PERSISTED
);
GO

-- Create spatial index on the Location column
CREATE SPATIAL INDEX SIndx_Locations_Location 
ON Locations(Location)
USING GEOGRAPHY_GRID
WITH (
    GRIDS = (
        LEVEL_1 = MEDIUM,
        LEVEL_2 = MEDIUM,
        LEVEL_3 = MEDIUM,
        LEVEL_4 = MEDIUM
    ),
    CELLS_PER_OBJECT = 16
);
GO

-- Verify table creation
SELECT 
    OBJECT_NAME(object_id) AS TableName,
    name AS ColumnName,
    TYPE_NAME(system_type_id) AS DataType
FROM sys.columns
WHERE object_id = OBJECT_ID('Locations')
ORDER BY column_id;
GO

-- Verify index creation
SELECT 
    i.name AS IndexName,
    i.type_desc AS IndexType,
    c.name AS ColumnName
FROM sys.indexes i
INNER JOIN sys.index_columns ic ON i.object_id = ic.object_id AND i.index_id = ic.index_id
INNER JOIN sys.columns c ON ic.object_id = c.object_id AND ic.column_id = c.column_id
WHERE i.object_id = OBJECT_ID('Locations')
ORDER BY i.index_id;
GO

PRINT 'Locations table created successfully with spatial index!';
GO