using GeoSpatialApp.Core.Models;
using GeoSpatialApp.Core.Services;
using GeoSpatialApp.Core.ViewModels;
using Microsoft.Extensions.Logging.Abstractions;

namespace GeoSpatialApp.Tests;

public sealed class NearbyViewModelTests
{
    [Fact]
    public async Task SelectingACenterSearchesWithTheChosenRadiusAndClearsOldPinsOnChange()
    {
        var api = new StubApi();
        var viewModel = CreateViewModel(api);
        viewModel.RadiusKm = 12.5;
        var center = new MapCenter(51.5074, -0.1278);

        await viewModel.SelectCenterCommand.ExecuteAsync(center);

        Assert.Equal(center, api.LastCenter);
        Assert.Equal(12.5, api.LastRadius);
        Assert.Equal(center, viewModel.SearchResult?.Center);
        Assert.Single(viewModel.SearchResult!.Locations);

        viewModel.RadiusKm = 20;

        Assert.Null(viewModel.SearchResult);
        Assert.Equal(1, api.CallCount);
        Assert.False(viewModel.HasError);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("file:///C:/data")]
    [InlineData("http://localhost:5228?latitude=1")]
    [InlineData("http://user:password@localhost:5228")]
    public async Task InvalidBaseUrlShowsAnErrorWithoutCallingApi(string baseUrl)
    {
        var api = new StubApi();
        var viewModel = CreateViewModel(api);
        viewModel.ApiBaseUrl = baseUrl;

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasError);
        Assert.Equal(0, api.CallCount);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50.1)]
    [InlineData(double.NaN)]
    public async Task InvalidRadiusShowsAnErrorWithoutCallingApi(double radius)
    {
        var api = new StubApi();
        var viewModel = CreateViewModel(api);
        viewModel.RadiusKm = radius;

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasError);
        Assert.Equal(0, api.CallCount);
    }

    [Fact]
    public async Task FailureClearsPreviousResultsAndAllowsRetry()
    {
        var api = new StubApi();
        var viewModel = CreateViewModel(api);
        await viewModel.SearchCommand.ExecuteAsync(null);
        api.Error = new HttpRequestException("Service unavailable.");

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.Null(viewModel.SearchResult);
        Assert.True(viewModel.HasError);
        Assert.True(viewModel.SearchCommand.CanExecute(null));

        api.Error = null;
        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.SearchResult);
        Assert.False(viewModel.HasError);
    }

    [Fact]
    public async Task EmptySearchIsReportedWithoutAnError()
    {
        var viewModel = CreateViewModel(new StubApi { Locations = [] });

        await viewModel.SearchCommand.ExecuteAsync(null);

        Assert.Empty(viewModel.SearchResult!.Locations);
        Assert.Contains("No places found", viewModel.StatusMessage);
        Assert.False(viewModel.HasError);
    }

    [Fact]
    public async Task DeviceLocationUpdatesTheCenterAndSearches()
    {
        var api = new StubApi();
        var deviceCenter = new MapCenter(40.7128, -74.0060);
        var viewModel = CreateViewModel(api, new StubLocationService(deviceCenter));

        await viewModel.UseMyLocationCommand.ExecuteAsync(null);

        Assert.Equal(deviceCenter, viewModel.Center);
        Assert.Equal(deviceCenter, api.LastCenter);
    }

    [Fact]
    public async Task LocationPermissionFailureIsDisplayedWithoutCallingApi()
    {
        var api = new StubApi();
        var locationService = new StubLocationService(new MapCenter(0, 0))
        {
            Error = new LocationLookupException("Location permission denied.")
        };
        var viewModel = CreateViewModel(api, locationService);

        await viewModel.UseMyLocationCommand.ExecuteAsync(null);

        Assert.Equal("Location permission denied.", viewModel.ErrorMessage);
        Assert.Equal(0, api.CallCount);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task SearchDisablesOtherCommandsAndCancellationDoesNotShowAnError()
    {
        var pending = new TaskCompletionSource<IReadOnlyList<NearbyLocation>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var api = new StubApi { Pending = pending.Task };
        var viewModel = CreateViewModel(api);

        var search = viewModel.SearchCommand.ExecuteAsync(null);
        Assert.True(viewModel.IsBusy);
        Assert.False(viewModel.UseMyLocationCommand.CanExecute(null));
        Assert.False(viewModel.SelectCenterCommand.CanExecute(new MapCenter(1, 1)));

        viewModel.SearchCommand.Cancel();
        await search;

        Assert.False(viewModel.IsBusy);
        Assert.Null(viewModel.SearchResult);
        Assert.False(viewModel.HasError);
        Assert.Equal("Search canceled.", viewModel.StatusMessage);
    }

    private static NearbyViewModel CreateViewModel(
        StubApi api, ICurrentLocationService? locationService = null) =>
        new(api, locationService ?? new StubLocationService(new MapCenter(0, 0)),
            NullLogger<NearbyViewModel>.Instance);

    private sealed class StubApi : IGeoSpatialApiClient
    {
        public IReadOnlyList<NearbyLocation> Locations { get; set; } =
        [
            new NearbyLocation { LocationID = 1, LocationName = "Nearby cafe" }
        ];
        public Exception? Error { get; set; }
        public Task<IReadOnlyList<NearbyLocation>>? Pending { get; init; }
        public int CallCount { get; private set; }
        public MapCenter? LastCenter { get; private set; }
        public double LastRadius { get; private set; }

        public Task<IReadOnlyList<NearbyLocation>> FindNearbyAsync(
            Uri baseUri, MapCenter center, double radiusKm, CancellationToken cancellationToken)
        {
            CallCount++;
            LastCenter = center;
            LastRadius = radiusKm;
            if (Error is not null)
            {
                return Task.FromException<IReadOnlyList<NearbyLocation>>(Error);
            }

            return Pending?.WaitAsync(cancellationToken) ?? Task.FromResult(Locations);
        }
    }

    private sealed class StubLocationService(MapCenter center) : ICurrentLocationService
    {
        public Exception? Error { get; init; }

        public Task<MapCenter> GetCurrentLocationAsync(CancellationToken cancellationToken) =>
            Error is not null ? Task.FromException<MapCenter>(Error) : Task.FromResult(center);
    }
}
