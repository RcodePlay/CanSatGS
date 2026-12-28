using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using CanSatGSUI.ViewModels;

namespace CanSatGSUI.Views;

/// <summary>
/// Visual antenna pointing indicator: circular compass for azimuth, vertical scale for elevation.
/// </summary>
public partial class AntennaPointingView : UserControl
{
    private Path? _azimuthNeedle;
    private Ellipse? _elevationDot;
    private TextBlock? _azimuthValueText;
    private TextBlock? _elevationValueText;
    private Canvas? _azimuthCanvas;
    private Canvas? _elevationCanvas;
    private bool _marksCreated = false;

    public AntennaPointingView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        CreateMarks();
    }

    private void CreateMarks()
    {
        if (_marksCreated) return;
        
        _azimuthCanvas = this.FindControl<Canvas>("AzimuthCanvas");
        _elevationCanvas = this.FindControl<Canvas>("ElevationCanvas");

        if (_azimuthCanvas is not null)
        {
            // Create azimuth marks every 30°
            for (int i = 0; i < 12; i++)
            {
                double angle = i * 30.0;
                double rad = (angle - 90) * Math.PI / 180.0; // -90 to start at North
                
                // Inner radius 95, outer radius 105 (center at 110,110)
                double x1 = 110 + 95 * Math.Cos(rad);
                double y1 = 110 + 95 * Math.Sin(rad);
                double x2 = 110 + 105 * Math.Cos(rad);
                double y2 = 110 + 105 * Math.Sin(rad);

                var line = new Line
                {
                    StartPoint = new Avalonia.Point(x1, y1),
                    EndPoint = new Avalonia.Point(x2, y2),
                    Stroke = Brush.Parse("#888888"),
                    StrokeThickness = 1
                };
                _azimuthCanvas.Children.Add(line);
            }
        }

        if (_elevationCanvas is not null)
        {
            // Create elevation marks every 30° from -90 to +90
            for (int deg = -90; deg <= 90; deg += 30)
            {
                // Y = 150 - deg * (260/180)
                double y = 150 - deg * (260.0 / 180.0);
                
                var line = new Line
                {
                    StartPoint = new Avalonia.Point(60, y),
                    EndPoint = new Avalonia.Point(75, y),
                    Stroke = Brush.Parse("#888888"),
                    StrokeThickness = 1
                };
                _elevationCanvas.Children.Add(line);

                var label = new TextBlock
                {
                    Text = $"{deg}°",
                    FontSize = 11,
                    Foreground = Brush.Parse("#888888"),
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
                };
                Canvas.SetLeft(label, 80);
                Canvas.SetTop(label, y - 7);
                _elevationCanvas.Children.Add(label);
            }
        }

        _marksCreated = true;
    }

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        // Find named controls after XAML is loaded
        _azimuthNeedle = this.FindControl<Path>("AzimuthNeedle");
        _elevationDot = this.FindControl<Ellipse>("ElevationDot");
        _azimuthValueText = this.FindControl<TextBlock>("AzimuthValueText");
        _elevationValueText = this.FindControl<TextBlock>("ElevationValueText");

        if (DataContext is MainViewModel vm)
        {
            vm.PropertyChanged += OnViewModelPropertyChanged;
            UpdateAzimuth(vm.AzimuthDeg);
            UpdateElevation(vm.ElevationDeg);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(MainViewModel.AzimuthDeg))
        {
            if (DataContext is MainViewModel vm) UpdateAzimuth(vm.AzimuthDeg);
        }
        else if (e.PropertyName == nameof(MainViewModel.ElevationDeg))
        {
            if (DataContext is MainViewModel vm) UpdateElevation(vm.ElevationDeg);
        }
    }

    private void UpdateAzimuth(double? azimuthDeg)
    {
        if (_azimuthNeedle is not null && _azimuthValueText is not null)
        {
            if (azimuthDeg is double az)
            {
                if (_azimuthNeedle.RenderTransform is RotateTransform rt)
                {
                    rt.Angle = az;
                }
                _azimuthValueText.Text = $"{az:F1}°";
            }
            else
            {
                _azimuthValueText.Text = "—";
            }
        }
    }

    private void UpdateElevation(double? elevationDeg)
    {
        if (_elevationDot is not null && _elevationValueText is not null)
        {
            if (elevationDeg is double el)
            {
                // Map -90° to +90° to canvas Y: 0 at top (zenith), 260 at bottom (nadir)
                // Center (horizon) at Y=150. Range is 260 pixels for 180 degrees.
                // Y = 150 - (el * 260/180) = 150 - el * 1.444...
                double yOffset = -el * (260.0 / 180.0);
                if (_elevationDot.RenderTransform is TranslateTransform tt)
                {
                    tt.Y = yOffset;
                }
                _elevationValueText.Text = $"{el:F1}°";
            }
            else
            {
                _elevationValueText.Text = "—";
            }
        }
    }
}

/// <summary>View model for azimuth degree marks on the compass.</summary>
public class AzimuthMark
{
    public double Angle { get; set; }
}

/// <summary>View model for elevation marks on the vertical scale.</summary>
public class ElevationMark
{
    public double Y { get; set; }
    public string Label { get; set; } = string.Empty;
}