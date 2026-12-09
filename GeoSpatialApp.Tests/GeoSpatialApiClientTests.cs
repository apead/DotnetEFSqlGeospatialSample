using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using GeoSpatialApp.Core.Models;
using GeoSpatialApp.Core.Services;

namespace GeoSpatialApp.Tests;

public sealed class GeoSpatialApiClientTests
{
    [Fact]
    public async Task SearchUsesInvariantQueryParametersAndReadsApiResponse()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
            using var handler = new StubHandler("""
                [{"locationID":795,"locationName":"Cape Town Hospital","latitude":-33.92887237,
                  "longitude":18.38115889,"distanceInMeters":3994.87,"distanceInKm":3.99}]
                """);
            using var httpClient = new HttpClient(handler);
            var client = new GeoSpatialApiClient(httpClient);

            var locations = await client.FindNearbyAsync(
                new Uri("http://localhost:5228/"),
                new MapCenter(-33.9249, 18.4241), 5.5, CancellationToken.None);

            Assert.Equal(
                "http://localhost:5228/api/locations/nearby?latitude=-33.9249&longitude=18.4241&radiusKm=5.5",
                handler.RequestUri?.AbsoluteUri);
            var location = Assert.Single(locations);
            Assert.Equal(795, location.LocationID);
            Assert.Equal(-33.92887237m, location.Latitude);
            Assert.Equal(3.99, location.DistanceInKm);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData("null")]
    [InlineData("{\"error\":\"not a locations array\"}")]
    public async Task InvalidResponseIsNotTreatedAsAnEmptySearch(string body)
    {
        using var handler = new StubHandler(body);
        using var httpClient = new HttpClient(handler);
        var client = new GeoSpatialApiClient(httpClient);

        await Assert.ThrowsAsync<JsonException>(() => client.FindNearbyAsync(
            new Uri("http://localhost:5228"), new MapCenter(0, 0), 5, CancellationToken.None));
    }

    [Fact]
    public async Task HttpFailureIsPropagatedToTheViewModel()
    {
        using var handler = new StubHandler("Server error", HttpStatusCode.InternalServerError);
        using var httpClient = new HttpClient(handler);
        var client = new GeoSpatialApiClient(httpClient);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.FindNearbyAsync(
            new Uri("http://localhost:5228"), new MapCenter(0, 0), 5, CancellationToken.None));
    }

    private sealed class StubHandler(string body, HttpStatusCode status = HttpStatusCode.OK)
        : HttpMessageHandler
    {
        public Uri? RequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestUri = request.RequestUri;
            return Task.FromResult(new HttpResponseMessage(status)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        }
    }
}
