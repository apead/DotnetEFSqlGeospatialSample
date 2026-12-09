using System.ComponentModel;
using GeoSpatialApp.Core.Models;
using GeoSpatialApp.Core.ViewModels;
using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace GeoSpatialApp;

public partial class MainPage : ContentPage
{
    private readonly NearbyViewModel viewModel;

    public MainPage(NearbyViewModel viewModel)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        RenderMap(true);
        if (viewModel.SearchResult is null && viewModel.SearchCommand.CanExecute(null))
        {
            await viewModel.SearchCommand.ExecuteAsync(null);
        }
    }

    protected override void OnDisappearing()
    {
        viewModel.PropertyChanged -= OnViewModelPropertyChanged;
        viewModel.SearchCommand.Cancel();
        viewModel.UseMyLocationCommand.Cancel();
        viewModel.SelectCenterCommand.Cancel();
        base.OnDisappearing();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(NearbyViewModel.Center)
            or nameof(NearbyViewModel.RadiusKm)
            or nameof(NearbyViewModel.SearchResult))
        {
            RenderMap(e.PropertyName != nameof(NearbyViewModel.RadiusKm));
        }
    }

    private void RenderMap(bool moveToRegion)
    {
        var center = new Location(viewModel.Center.Latitude, viewModel.Center.Longitude);
        NearbyMap.MapElements.Clear();
        NearbyMap.MapElements.Add(new Circle
        {
            Center = center,
            Radius = Distance.FromKilometers(viewModel.RadiusKm),
            StrokeColor = Color.FromArgb("#512BD4"),
            StrokeWidth = 3,
            FillColor = Color.FromArgb("#26512BD4")
        });

        NearbyMap.Pins.Clear();
        NearbyMap.Pins.Add(new Pin
        {
            Label = "Search center",
            Address = viewModel.CenterDescription,
            Location = center,
            Type = PinType.Generic
        });

        if (viewModel.SearchResult is { } result)
        {
            foreach (var location in result.Locations)
            {
                NearbyMap.Pins.Add(new Pin
                {
                    Label = location.LocationName,
                    Address = $"{location.DistanceInKm:F2} km from search center",
                    Location = new Location((double)location.Latitude, (double)location.Longitude),
                    Type = PinType.Place
                });
            }
        }

        if (moveToRegion)
        {
            NearbyMap.MoveToRegion(MapSpan.FromCenterAndRadius(
                center, Distance.FromKilometers(viewModel.RadiusKm * 1.3)));
        }
    }

    private async void OnMapClicked(object? sender, MapClickedEventArgs e)
    {
        var center = new MapCenter(e.Location.Latitude, e.Location.Longitude);
        if (viewModel.SelectCenterCommand.CanExecute(center))
        {
            await viewModel.SelectCenterCommand.ExecuteAsync(center);
        }
    }

    private async void OnRadiusDragCompleted(object? sender, EventArgs e)
    {
        if (viewModel.SearchCommand.CanExecute(null))
        {
            await viewModel.SearchCommand.ExecuteAsync(null);
        }
    }
}
