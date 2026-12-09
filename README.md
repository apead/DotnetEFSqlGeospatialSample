# GeoSpatial Nearby Places Sample

> [!WARNING]
> **For educational purposes only.** This solution is a learning sample. It is not production-ready, has no authentication, and has not been security-reviewed. The sample landmark data is approximate and does not indicate public access, opening hours or safety. Use it to learn the techniques, then harden them before using them in a real product.

This solution shows how to find places within a radius of a GPS point using **SQL Server's `geography` type**. It also shows those places on a native map in a **.NET MAUI Android app**.

- **Database:** SQL Server stores each location as a `geography` point with a spatial index.
- **Web API:** an ASP.NET Core (.NET 10) API runs a radius query through Entity Framework Core and returns the results as JSON.
- **Mobile app:** a .NET MAUI app shows the results on a Google map. The user can move the search center, change the radius, or use their GPS location.

## Contents

- [How the pieces fit together](#how-the-pieces-fit-together)
- [What's in the solution](#whats-in-the-solution)
- [Quick start](#quick-start)
- [Moving this implementation into your own project](#moving-this-implementation-into-your-own-project)
- [Database setup](#database-setup)
- [Understanding the geospatial query](#understanding-the-geospatial-query)
- [Web API implementation](#web-api-implementation)
- [Android app details](#android-app-details)
- [Documentation and further reading](#documentation-and-further-reading)
- [Data license](#data-license)

## How the pieces fit together

```
┌──────────────────────┐   HTTPS GET /api/locations/nearby   ┌──────────────────────┐   SQL + geography   ┌──────────────────────┐
│  .NET MAUI app       │ ──────────────────────────────────► │  ASP.NET Core API    │ ──────────────────► │  SQL Server          │
│  (Android)           │   ?latitude=&longitude=&radiusKm=   │  GeoSpatialService   │   STDistance()      │  Locations table     │
│  Map, pins, circle   │ ◄────────────────────────────────── │  EF Core raw SQL     │ ◄────────────────── │  + spatial index     │
└──────────────────────┘          JSON list of places        └──────────────────────┘                     └──────────────────────┘
          │
          └── Google Maps SDK for Android draws the map tiles (needs an API key)
```

The app never talks to SQL Server directly. Only the API holds the connection string.

## What's in the solution

| Project / file | What it does |
|---|---|
| `GeoSpatialApi/` | ASP.NET Core Web API with the `GET /api/locations/nearby` endpoint |
| `GeoSpatialApi/Queries/LocationsWithinRadius.sql` | The radius query, embedded in the API as a resource |
| `GeoSpatialApi/Services/GeoSpatialService.cs` | Builds the `geography` parameter and runs the query with EF Core |
| `GeoSpatialApp/` | .NET MAUI Android app with the map (`MainPage.xaml`) |
| `GeoSpatialApp.Core/` | Platform-independent API client and view model (MVVM with CommunityToolkit.Mvvm) |
| `GeoSpatialApp.Tests/` | Unit tests for the client and view model; no emulator needed |
| `SamspleLocationsTableCreate.sql` | Creates the `Locations` table and spatial index |
| `PopulateGeoSpatialSampleData.sql` | Seeds 16 landmarks around UWC's Bellville campus |
| `SampleGeoSpatialQuery.sql` | Stand-alone version of the radius query to try in SSMS |

## Quick start

**You need:** the .NET 10 SDK, SQL Server or LocalDB, the .NET MAUI Android workload (or Visual Studio's *.NET MAUI development* workload), the Android SDK and JDK, and an Android emulator image with Google APIs or Google Play.

1. **Create the database.** Create a database called `GeoSpatialDemo`, then run `SamspleLocationsTableCreate.sql` and `PopulateGeoSpatialSampleData.sql`. See [Database setup](#database-setup).
2. **Start the API:**
   ```powershell
   dotnet run --project .\GeoSpatialApi --launch-profile https
   ```
   Swagger UI opens at `https://localhost:7288`.
3. **Add your Google Maps key.** See [Configure Google Maps](#configure-google-maps).
4. **Run the app** on an Android emulator:
   ```powershell
   dotnet build .\GeoSpatialApp\GeoSpatialApp.csproj -t:Run -f net10.0-android
   ```

## Moving this implementation into your own project

This section is for students who want the "find places near me" feature in their own app. You don't need to copy the whole solution. Take the three layers below one at a time, and test each layer before starting the next.

### Step 1: Add spatial data to your database

1. **Store coordinates on the table that represents your "places"** (shops, events, campuses, etc.). Keep plain `Latitude` and `Longitude` columns, because they're easy to insert and read. Then add a computed `geography` column built from them:
   ```sql
   ALTER TABLE dbo.YourPlaces ADD
       Latitude  DECIMAL(10, 8) NOT NULL,
       Longitude DECIMAL(11, 8) NOT NULL,
       Location AS geography::Point(Latitude, Longitude, 4326) PERSISTED;
   ```
   If the table already has rows, add the columns as nullable or give them defaults first. `ALTER TABLE` can't add a `NOT NULL` column without a default to a table that has data.
2. **Add a spatial index** so radius searches stay fast as the table grows. A spatial index requires the table to have a clustered primary key.
   ```sql
   CREATE SPATIAL INDEX SIndx_YourPlaces_Location
   ON dbo.YourPlaces(Location) USING GEOGRAPHY_GRID;
   ```
3. **Remember the order of the arguments.** `geography::Point` takes **latitude first, then longitude**. SRID `4326` (WGS 84) is the coordinate system GPS and Google Maps use. Swapping latitude and longitude is the most common bug. It puts your points in the wrong place or makes the insert fail.

**Test it:** open `SampleGeoSpatialQuery.sql`, change the table name, and check that the places you expect come back.

### Step 2: Add the radius search to your Web API

1. **Add the NuGet packages** to your API project:
   ```powershell
   dotnet add package Microsoft.EntityFrameworkCore.SqlServer
   dotnet add package Microsoft.SqlServer.Types
   ```
   `Microsoft.SqlServer.Types` provides `SqlGeography`, which lets you pass a `geography` point as a SQL parameter.
2. **Copy these files** and change the namespaces and table/column names to match your project:
   - `Queries/LocationsWithinRadius.sql`. Change `FROM Locations` and the column names.
   - `DTOs/LocationResult.cs`. Its property names must match the column aliases in the SQL query exactly, because EF Core maps the results by name.
   - `Services/IGeoSpatialService.cs` and `Services/GeoSpatialService.cs`. Change `ApplicationDbContext` to your own `DbContext`.
   - `Controllers/LocationsController.cs`. It also validates the latitude, longitude and radius inputs.
3. **Embed the SQL file** by adding this to your API's `.csproj`:
   ```xml
   <ItemGroup>
     <EmbeddedResource Include="Queries\LocationsWithinRadius.sql" />
   </ItemGroup>
   ```
   Then update the resource name in `LoadEmbeddedSqlQuery()`. It follows the pattern `<RootNamespace>.<Folder>.<FileName>`, for example `MyApp.Api.Queries.LocationsWithinRadius.sql`. A wrong name throws `Could not find embedded resource` at runtime.
4. **Register the service** in `Program.cs`:
   ```csharp
   builder.Services.AddScoped<IGeoSpatialService, GeoSpatialService>();
   ```
5. **Keep the query in the indexable form.** SQL Server can use the spatial index for `Location.STDistance(@point) <= @radius`. If you wrap the column in a function or do the maths in C#, the index can't help, and every row gets checked.

**Test it:** call `GET /api/locations/nearby?latitude=...&longitude=...&radiusKm=5` from Swagger UI before you touch the mobile app.

> **Alternative approach:** EF Core can also map `geography` columns directly to [NetTopologySuite](https://learn.microsoft.com/ef/core/modeling/spatial) types. Then you can write the query in LINQ, for example `.Where(p => p.Location.IsWithinDistance(point, meters))`, instead of raw SQL. This sample uses raw SQL so the spatial query stays visible and easy to learn from. Both approaches are valid.

### Step 3: Add the map to your .NET MAUI app

1. **Add the maps package** to your MAUI project:
   ```powershell
   dotnet add package Microsoft.Maui.Controls.Maps
   ```
2. **Turn maps on** in `MauiProgram.cs`:
   ```csharp
   builder.UseMauiApp<App>().UseMauiMaps();
   ```
3. **Add the Google Maps key to the Android manifest** in `Platforms/Android/AndroidManifest.xml`, inside `<application>`:
   ```xml
   <meta-data android:name="com.google.android.geo.API_KEY" android:value="${googleMapsApiKey}" />
   ```
   Add `INTERNET`, `ACCESS_NETWORK_STATE` and, if you use the device location, `ACCESS_COARSE_LOCATION` and `ACCESS_FINE_LOCATION` permissions.
4. **Keep the key out of Git** with the same pattern as this sample. Copy these lines from `GeoSpatialApp/GeoSpatialApp.csproj` into your `.csproj`, create your own `GoogleMaps.local.props`, and add it to `.gitignore`:
   ```xml
   <Import Project="GoogleMaps.local.props" Condition="Exists('GoogleMaps.local.props')" />
   <PropertyGroup>
     <AndroidManifestPlaceholders>googleMapsApiKey=$(GoogleMapsApiKey)</AndroidManifestPlaceholders>
   </PropertyGroup>
   ```
5. **Copy the app code** you need:
   - `GeoSpatialApp.Core/Models/*` and `Services/GeoSpatialApiClient.cs` call the API.
   - `GeoSpatialApp.Core/ViewModels/NearbyViewModel.cs` holds the search center, radius and results.
   - `GeoSpatialApp/MainPage.xaml` and `MainPage.xaml.cs` contain the `maps:Map` control, plus `RenderMap()`, which draws the pins and radius circle.
   - `GeoSpatialApp/Services/CurrentLocationService.cs` is only needed if you want "Use my location".
   - Register them in `MauiProgram.cs` the same way this sample does.
6. **Change your package name and Google key restriction together.** Your app has its own `ApplicationId` in the `.csproj`. If you restrict your Google key to Android apps, the restriction must use **your** package name and **your** signing certificate's SHA-1, or the map stays blank.

**Test it:** the map tiles should load first. Then the pins should appear after a search.

### Porting checklist

- [ ] Places table has `Latitude`, `Longitude` and a computed `geography` column with SRID 4326
- [ ] Spatial index created, and the table has a clustered primary key
- [ ] API query uses your table and column names, and the DTO property names match the SQL aliases
- [ ] Embedded resource name matches your project's root namespace
- [ ] Endpoint works in Swagger UI before you start on the app
- [ ] `UseMauiMaps()` is called and `Microsoft.Maui.Controls.Maps` is installed
- [ ] Google Maps key is in the manifest, the key file is in `.gitignore`, and **Maps SDK for Android** is enabled
- [ ] App points at the right API URL (`10.0.2.2` from the emulator, not `localhost`)

### Common problems

| Symptom | Likely cause |
|---|---|
| Map is blank or grey, but pins appear | Missing or invalid Google Maps key, Maps SDK for Android not enabled, or the key's package name or SHA-1 restriction doesn't match. Rebuild after you change the key. |
| `Could not find embedded resource` | The resource name in `LoadEmbeddedSqlQuery()` doesn't match `<RootNamespace>.Queries.<file>.sql`. |
| Places show up in the ocean or another continent | Latitude and longitude are swapped somewhere. |
| App can't reach the API from the emulator | Use `10.0.2.2` instead of `localhost`. See [Running the API and app together](#running-the-api-and-app-together). |
| Query is slow on a big table | Missing spatial index, or the `WHERE` clause isn't in the form `Location.STDistance(@p) <= @r`. |

## Database setup

### Step 1: Create the Locations table

The database uses SQL Server's built-in `geography` type for efficient spatial queries. Run the `SamspleLocationsTableCreate.sql` script:

```sql
CREATE TABLE Locations (
    ID INT PRIMARY KEY IDENTITY(1,1),
    LocationName NVARCHAR(200) NOT NULL,
    Latitude DECIMAL(10, 8) NOT NULL,
    Longitude DECIMAL(11, 8) NOT NULL,
    Location AS geography::Point(Latitude, Longitude, 4326) PERSISTED
);
```

**Key features:**
- **ID**: auto-incrementing primary key
- **LocationName**: descriptive name for the location
- **Latitude/Longitude**: standard GPS coordinates stored as precise decimals
- **Location**: computed column that builds a geography point from the latitude and longitude
  - Uses SRID 4326 (the WGS 84 coordinate system, the standard for GPS)
  - `PERSISTED` means it's physically stored, which makes queries faster

**Spatial index:**
```sql
CREATE SPATIAL INDEX SIndx_Locations_Location
ON Locations(Location)
USING GEOGRAPHY_GRID;
```

The spatial index makes distance queries much faster by organizing geographic data into a hierarchical grid.

### Step 2: Populate with sample data

Run `PopulateGeoSpatialSampleData.sql` to load **16 fixed landmarks around UWC's Bellville campus**. They include the UWC Library and Mayibuye Archives, UWC Stadium, Cape Flats Nature Reserve, CPUT Bellville, Unibell station, Tygerberg Hospital, Bellville Public Library and Tyger Valley Centre.

**Warning:** the seed script selects `GeoSpatialDemo`, deletes **all** existing `Locations` rows, and resets their IDs to 1–16. Run it only against a sample database. The replacement runs in a transaction, so a failed insert restores the previous rows. The computed geography column and spatial index are kept. Running the seed again gives the same IDs, names and coordinates, with no duplicates.

To load the dataset into the configured LocalDB database:

```powershell
sqlcmd -b -S "(localdb)\MSSQLLocalDB" -E -d GeoSpatialDemo -i .\PopulateGeoSpatialSampleData.sql
```

For a new database, create `GeoSpatialDemo` first and run `SamspleLocationsTableCreate.sql` before the seed. You can also open and run both scripts in SQL Server Management Studio (SSMS). The schema script drops and recreates the table, so you don't need it when you're only reseeding an existing database.

The seed prints the landmark count, the counts within 1, 2, 3, 5 and 10 km of UWC, and each landmark's distance from campus. The coordinates are approximate reference points for each site, not entrances, and the distances are straight-line distances, not walking or driving routes. The source URL for each coordinate is recorded beside its row in the SQL script.

Expected counts from the default UWC center are **5 within 1 km**, **6 within 2 km**, **8 within 3 km**, **11 within 5 km**, and **16 within 10 km**.

## Understanding the geospatial query

### The core query (`SampleGeoSpatialQuery.sql`)

To run the sample yourself, connect SSMS to the SQL Server instance in `GeoSpatialApi/appsettings.json` (by default `(localdb)\MSSQLLocalDB`), then open and run `SampleGeoSpatialQuery.sql`. It searches within 5 km of UWC (`-33.93273020, 18.62864000`) in the `GeoSpatialDemo` database. Change the latitude, longitude and radius variables at the top of the script to try another point or distance.

```sql
DECLARE @CurrentLatitude DECIMAL(10, 8) = -33.93273020;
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
```

**How it works:**

1. **Create a geography point** from the input latitude and longitude:
   ```sql
   geography::Point(@CurrentLatitude, @CurrentLongitude, 4326)
   ```
2. **Calculate the distance.** `STDistance()` returns the distance in meters between two geography points. It measures along the Earth's curved surface (the WGS 84 ellipsoid), which is much more accurate than flat-map (Pythagorean) maths.
3. **Filter by radius.** The `WHERE` clause keeps only locations within the radius:
   ```sql
   WHERE Location.STDistance(@CurrentLocation) <= @RadiusInMeters
   ```
4. **Sort by distance**, nearest first.
5. **Return distances** in both meters and kilometers.

**Why it's efficient:**
- The spatial index lets SQL Server quickly rule out locations outside the search area.
- Only locations near the target point need the precise distance calculation.
- This keeps radius searches fast even when the table holds a very large number of locations.

## Web API implementation

### The endpoint

**Endpoint:** `GET /api/locations/nearby`

**Parameters:**
- `latitude` (decimal): -90 to 90
- `longitude` (decimal): -180 to 180
- `radiusKm` (decimal): search radius in kilometers (must be greater than 0)

**Example request:**
```
GET /api/locations/nearby?latitude=-33.93273020&longitude=18.62864000&radiusKm=5
```

**Example response:**
```json
[
  {
    "locationID": 1,
    "locationName": "UWC - Main campus",
    "latitude": -33.93273020,
    "longitude": 18.62864000,
    "distanceInMeters": 0,
    "distanceInKm": 0
  }
]
```

### Implementation details

**1. Input validation** (`LocationsController`) checks that the coordinates are valid GPS values:
```csharp
if (latitude < -90 || latitude > 90)
    return BadRequest("Latitude must be between -90 and 90 degrees.");
```

**2. SQL stored as a separate file** (`GeoSpatialService`). The query lives in `Queries/LocationsWithinRadius.sql` and is embedded in the API assembly as a resource. The SQL can be read, version-controlled and tuned on its own, and the C# code stays short. Changing the SQL still needs a rebuild, because the file is compiled into the assembly.

**3. Creating the geography parameter:**
```csharp
var currentLocation = Microsoft.SqlServer.Types.SqlGeography.Point(
    (double)latitude,
    (double)longitude,
    4326);

var locationParam = new SqlParameter("@CurrentLocation", SqlDbType.Udt)
{
    UdtTypeName = "geography",
    Value = currentLocation
};
```
The point is sent to SQL Server as a user-defined type (UDT) parameter, so it's never concatenated into the SQL text. That protects the query from SQL injection.

**4. Running raw SQL with EF Core:**
```csharp
var locations = await _context.Database
    .SqlQueryRaw<LocationResult>(_sqlQuery, locationParam, radiusParam)
    .ToListAsync();
```
EF Core runs the raw SQL and maps each row to the `LocationResult` DTO by column name.

### Configuration

The connection string is in `GeoSpatialApi/appsettings.json`. By default it points at LocalDB:
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=GeoSpatialDemo;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

In Development, Swagger UI is served at the root: `https://localhost:7288`.

## Android app details

`GeoSpatialApp` was created with `dotnet new maui`. It uses native MAUI Maps, Google Maps, and MVVM with CommunityToolkit.Mvvm.

The app starts at the University of the Western Cape (UWC) main campus in Bellville.
- **Change the search center:** tap the map, or choose **Use my location** and allow Android location access. Panning or zooming the map without tapping doesn't move the center.
- **Change the radius:** use the slider (1 to 50 km). The circle updates while you drag, and the search runs when you let go. **Search nearby places** also refreshes the results.
- **See a place's details:** tap a pin to see its name and distance from the search center.

### Configure Google Maps

1. In the [Google Cloud console](https://console.cloud.google.com/apis/library), enable **Maps SDK for Android** in a project with billing enabled.
2. Go to **APIs & Services → Credentials → Create credentials → API key** and copy the key.
3. Create `GeoSpatialApp\GoogleMaps.local.props`. Git ignores this file.
   ```xml
   <Project>
     <PropertyGroup>
       <GoogleMapsApiKey>YOUR_GOOGLE_MAPS_API_KEY</GoogleMapsApiKey>
     </PropertyGroup>
   </Project>
   ```
4. **Rebuild** the app. The build writes the key into the Android manifest, so hot reload won't pick up a new key.

**Restricting the key (recommended once the map works):**
- **API restrictions:** allow only **Maps SDK for Android**. It's the only Google API this app uses. Device location comes from the phone's GPS, and the place search goes to your own API.
- **Application restrictions:** choose **Android apps** and add the package name `com.futureinnovationlab.geospatialapp` with your signing certificate's SHA-1. Debug and release certificates have different fingerprints. To get the debug SHA-1:
  ```powershell
  keytool -list -v -keystore "$env:LOCALAPPDATA\Xamarin\Mono for Android\debug.keystore" -alias androiddebugkey -storepass android -keypass android
  ```

An Android Maps key ships inside the installed app, so it can't be kept secret on a device. Restricting it in Google Cloud is what protects it. **Never commit your key.**

### Running the API and app together

The app's editable API URL defaults to `https://10.0.2.2:7288`, which matches the API's `https://localhost:7288` HTTPS profile. Android emulators use `10.0.2.2` to reach the development machine. Inside an emulator, `localhost` means the emulator itself.

**Local HTTPS certificates:** Debug builds ignore certificate errors only for HTTPS requests on port **7288** to `10.0.2.2` or loopback hosts such as `localhost`. This allows the development server's self-signed certificate and the emulator's hostname mismatch. Certificate checks stay on for every other host and port. **Release builds never install this workaround** and require a trusted certificate that matches the server's hostname.

To use HTTP for local development instead, start a separate HTTP-only instance:

```powershell
dotnet run --project .\GeoSpatialApi --launch-profile http --urls http://localhost:5529
```

Then set the app's API URL to `http://10.0.2.2:5529` and tap **Search nearby places**. Don't use `http://10.0.2.2:5228` with the HTTPS launch profile. It redirects to `https://localhost:7288`, which inside the emulator points back at the emulator itself.

**Physical device:** connect it over USB with USB debugging on, run `adb reverse tcp:7288 tcp:7288`, and set the app's API URL to `https://localhost:7288`.

A native MAUI HTTP client doesn't need CORS configuration. Debug builds allow HTTP for local development. Release builds block plain-HTTP (cleartext) traffic and should use your deployed API's HTTPS URL.

The app currently targets **Android only**. Native MAUI Maps isn't supported on Windows, and iOS or Mac Catalyst would need extra platform setup and a Mac to build on.

### Tests

The client and view model tests run without Android tooling:

```powershell
dotnet test .\GeoSpatialApp.Tests\GeoSpatialApp.Tests.csproj
```

## Documentation and further reading

**.NET MAUI Maps**
- [.NET MAUI Map control](https://learn.microsoft.com/dotnet/maui/user-interface/controls/map): setup, pins, map elements (circles and polygons), and platform configuration, including the Android API key
- [Geolocation in .NET MAUI](https://learn.microsoft.com/dotnet/maui/platform-integration/device/geolocation): reading the device's GPS location
- [Get a Google Maps API key](https://developers.google.com/maps/documentation/android-sdk/get-api-key): creating and restricting the key for Android

**SQL Server geospatial queries**
- [Spatial data in SQL Server](https://learn.microsoft.com/sql/relational-databases/spatial/spatial-data-sql-server): overview of the `geography` and `geometry` types
- [`STDistance` (geography data type)](https://learn.microsoft.com/sql/t-sql/spatial-geography/stdistance-geography-data-type): the distance method used in this sample
- [Spatial indexes overview](https://learn.microsoft.com/sql/relational-databases/spatial/spatial-indexes-overview): how spatial indexes work and which query forms can use them
- [Query spatial data for nearest neighbor](https://learn.microsoft.com/sql/relational-databases/spatial/query-spatial-data-for-nearest-neighbor): finding the *N* closest places instead of everything within a radius

**Entity Framework Core**
- [Spatial data in EF Core](https://learn.microsoft.com/ef/core/modeling/spatial): the NetTopologySuite alternative to raw SQL
- [SQL queries in EF Core](https://learn.microsoft.com/ef/core/querying/sql-queries): `SqlQueryRaw` and parameterized queries

## Data license

The landmark seed dataset is provided under the [Open Database License (ODbL) 1.0](https://opendatacommons.org/licenses/odbl/1-0/), with attribution to [OpenStreetMap contributors](https://www.openstreetmap.org/copyright) for OpenStreetMap-derived coordinates. Additional coordinate references are linked Wikipedia landmark pages.

---

*This repository is provided for educational purposes only, without warranty of any kind.*
