using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using GeoSpatialApp.Core.Models;

namespace GeoSpatialApp.Core.Services;

public sealed class GeoSpatialApiClient(HttpClient httpClient) : IGeoSpatialApiClient
{
    public async Task<IReadOnlyList<NearbyLocation>> FindNearbyAsync(
        Uri baseUri, MapCenter center, double radiusKm, CancellationToken cancellationToken)
    {
        var root = new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/");
        var query = FormattableString.Invariant(
            $"api/locations/nearby?latitude={center.Latitude}&longitude={center.Longitude}&radiusKm={radiusKm}");
        var locations = await httpClient.GetFromJsonAsync(
            new Uri(root, query), GeoSpatialJsonContext.Default.ListNearbyLocation, cancellationToken);

        return locations ?? throw new JsonException("The API returned null instead of a locations array.");
    }
}

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
[JsonSerializable(typeof(List<NearbyLocation>))]
internal partial class GeoSpatialJsonContext : JsonSerializerContext
{
}
