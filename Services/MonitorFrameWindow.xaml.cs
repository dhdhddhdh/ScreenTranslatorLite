using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using ScreenTranslatorLite.Models;

namespace ScreenTranslatorLite.Services;

public partial class MonitorFrameWindow : Window
{
    public event EventHandler? RegionChanged;

    public MonitorFrameWindow(CaptureRegion region)
    {
        InitializeComponent();
        SetRegion(region);
    }

    public CaptureRegion CurrentRegion
    {
        get
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            return new CaptureRegion
            {
                X = (int)Math.Round(Left * dpi.DpiScaleX),
                Y = (int)Math.Round(Top * dpi.DpiScaleY),
                Width = (int)Math.Round(ActualWidth * dpi.DpiScaleX),
                Height = (int)Math.Round(ActualHeight * dpi.DpiScaleY)
            };
        }
    }

    public void SetRegion(CaptureRegion region)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        Left = region.X / dpi.DpiScaleX;
        Top = region.Y / dpi.DpiScaleY;
        Width = region.Width / dpi.DpiScaleX;
        Height = region.Height / dpi.DpiScaleY;
    }

    private void Frame_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton != MouseButtonState.Pressed)
        {
            return;
        }

        DragMove();
        RegionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
        }
    }

    private void Window_MouseRightButtonDown(object sender, MouseButtonEventArgs e)
    {
        Close();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
