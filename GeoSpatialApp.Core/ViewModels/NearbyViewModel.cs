using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GeoSpatialApp.Core.Models;
using GeoSpatialApp.Core.Services;
using Microsoft.Extensions.Logging;

namespace GeoSpatialApp.Core.ViewModels;

public partial class NearbyViewModel(
    IGeoSpatialApiClient apiClient,
    ICurrentLocationService currentLocationService,
    ILogger<NearbyViewModel> logger) : ObservableObject
{
    [ObservableProperty]
    private string apiBaseUrl = "https://10.0.2.2:7288";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CenterDescription))]
    private MapCenter center = new(-33.93273020, 18.62864000);

    [ObservableProperty]
    private double radiusKm = 5;

    [ObservableProperty]
    private NearbySearchResult? searchResult;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    [NotifyCanExecuteChangedFor(nameof(SearchCommand))]
    [NotifyCanExecuteChangedFor(nameof(UseMyLocationCommand))]
    [NotifyCanExecuteChangedFor(nameof(SelectCenterCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string statusMessage = "Search around UWC or tap the map to choose a center.";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    private string errorMessage = string.Empty;

    public bool IsNotBusy => !IsBusy;
    public bool HasError => !string.IsNullOrEmpty(ErrorMessage);
    public string CenterDescription => FormattableString.Invariant(
        $"{Center.Latitude:F5}, {Center.Longitude:F5}");

    partial void OnRadiusKmChanged(double value) => InvalidateResults();
    partial void OnCenterChanged(MapCenter value) => InvalidateResults();
    partial void OnApiBaseUrlChanged(string value) => InvalidateResults();

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private Task SearchAsync(CancellationToken cancellationToken) =>
        ExecuteSearchAsync(false, cancellationToken);

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private Task UseMyLocationAsync(CancellationToken cancellationToken) =>
        ExecuteSearchAsync(true, cancellationToken);

    [RelayCommand(CanExecute = nameof(IsNotBusy))]
    private async Task SelectCenterAsync(MapCenter selectedCenter, CancellationToken cancellationToken)
    {
        Center = selectedCenter;
        await ExecuteSearchAsync(false, cancellationToken);
    }

    private async Task ExecuteSearchAsync(bool useMyLocation, CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        SearchResult = null;

        if (!Uri.TryCreate(ApiBaseUrl?.Trim(), UriKind.Absolute, out var baseUri)
            || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps)
            || !string.IsNullOrEmpty(baseUri.Query)
            || !string.IsNullOrEmpty(baseUri.Fragment)
            || !string.IsNullOrEmpty(baseUri.UserInfo))
        {
            ErrorMessage = "Enter an HTTP or HTTPS API base URL without a query, fragment, or credentials.";
            StatusMessage = "Search not started.";
            return;
        }

        if (!double.IsFinite(RadiusKm) || RadiusKm is < 1 or > 50)
        {
            ErrorMessage = "Choose a radius between 1 and 50 km.";
            StatusMessage = "Search not started.";
            return;
        }

        IsBusy = true;
        try
        {
            if (useMyLocation)
            {
                StatusMessage = "Getting your location...";
                Center = await currentLocationService.GetCurrentLocationAsync(cancellationToken);
            }

            if (!double.IsFinite(Center.Latitude) || Center.Latitude is < -90 or > 90
                || !double.IsFinite(Center.Longitude) || Center.Longitude is < -180 or > 180)
            {
                ErrorMessage = "Choose a valid GPS point.";
                StatusMessage = "Search not started.";
                return;
            }

            StatusMessage = "Finding nearby places...";
            var searchCenter = Center;
            var searchRadius = RadiusKm;
            var locations = await apiClient.FindNearbyAsync(
                baseUri, searchCenter, searchRadius, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            SearchResult = new NearbySearchResult(searchCenter, searchRadius, locations);
            StatusMessage = locations.Count == 0
                ? "No places found. Increase the radius or choose another center."
                : $"{locations.Count} place(s) found. Tap a pin for its distance.";
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            StatusMessage = "Search canceled.";
        }
        catch (OperationCanceledException ex)
        {
            ShowError("The request timed out. Check the API address and try again.", ex);
        }
        catch (HttpRequestException ex)
        {
            ShowError("Cannot load locations. Check that the API is running and the URL is reachable.", ex);
        }
        catch (JsonException ex)
        {
            ShowError("The API response was not a valid locations array.", ex);
        }
        catch (LocationLookupException ex)
        {
            ShowError(ex.Message, ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void InvalidateResults()
    {
        SearchResult = null;
        ErrorMessage = string.Empty;
        StatusMessage = "Tap Search, or release the radius slider, to refresh nearby places.";
    }

    private void ShowError(string message, Exception exception)
    {
        logger.LogWarning(exception, "Nearby location search failed.");
        ErrorMessage = message;
        StatusMessage = "Search failed. Adjust the settings and try again.";
    }
}
