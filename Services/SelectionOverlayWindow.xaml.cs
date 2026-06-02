using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using ScreenTranslatorLite.Models;
using Forms = System.Windows.Forms;

namespace ScreenTranslatorLite.Services;

public partial class SelectionOverlayWindow : Window
{
    private System.Windows.Point _start;
    private bool _selecting;

    public CaptureRegion? SelectedRegion { get; private set; }

    public SelectionOverlayWindow()
    {
        InitializeComponent();
        var bounds = Forms.SystemInformation.VirtualScreen;
        Left = bounds.Left;
        Top = bounds.Top;
        Width = bounds.Width;
        Height = bounds.Height;
        RootCanvas.Width = bounds.Width;
        RootCanvas.Height = bounds.Height;
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _start = e.GetPosition(RootCanvas);
        _selecting = true;
        SelectionRect.Visibility = Visibility.Visible;
        Canvas.SetLeft(SelectionRect, _start.X);
        Canvas.SetTop(SelectionRect, _start.Y);
        SelectionRect.Width = 0;
        SelectionRect.Height = 0;
        CaptureMouse();
    }

    private void Window_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_selecting)
        {
            return;
        }

        var current = e.GetPosition(RootCanvas);
        var x = Math.Min(current.X, _start.X);
        var y = Math.Min(current.Y, _start.Y);
        var width = Math.Abs(current.X - _start.X);
        var height = Math.Abs(current.Y - _start.Y);

        Canvas.SetLeft(SelectionRect, x);
        Canvas.SetTop(SelectionRect, y);
        SelectionRect.Width = width;
        SelectionRect.Height = height;
    }

    private void Window_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_selecting)
        {
            return;
        }

        _selecting = false;
        ReleaseMouseCapture();

        var current = e.GetPosition(RootCanvas);
        var x = Math.Min(current.X, _start.X);
        var y = Math.Min(current.Y, _start.Y);
        var width = Math.Abs(current.X - _start.X);
        var height = Math.Abs(current.Y - _start.Y);

        if (width >= 8 && height >= 8)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            SelectedRegion = new CaptureRegion
            {
                X = (int)Math.Round((Left + x) * dpi.DpiScaleX),
                Y = (int)Math.Round((Top + y) * dpi.DpiScaleY),
                Width = (int)Math.Round(width * dpi.DpiScaleX),
                Height = (int)Math.Round(height * dpi.DpiScaleY)
            };
            DialogResult = true;
        }
        else
        {
            DialogResult = false;
        }

        Close();
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            DialogResult = false;
            Close();
        }
    }
}
