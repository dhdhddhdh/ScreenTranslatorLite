using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ScreenTranslatorLite.Services;

public partial class FloatingResultWindow : Window
{
    private string _translationText = string.Empty;

    public event EventHandler? RetryRequested;
    public event EventHandler? DragStarted;
    public event EventHandler? DragCompleted;
    public event EventHandler<bool>? PinChanged;

    public bool IsPinned { get; private set; }

    public FloatingResultWindow()
    {
        InitializeComponent();
        Left = 80;
        Top = 80;
        ApplyDisplayMode();
    }

    public void SetTitle(string title)
    {
        TitleTextBlock.Text = title;
    }

    public void SetSource(string source)
    {
        SourceTextBlock.Text = source;
        ApplyDisplayMode();
    }

    public void SetTranslation(string translation)
    {
        _translationText = translation;
        TranslationTextBlock.Text = translation;
        ApplyDisplayMode();
    }

    public void AppendTranslation(string delta)
    {
        _translationText += delta;
        TranslationTextBlock.Text = _translationText;
        ApplyDisplayMode();
    }

    public void ApplyAppearance(string fontFamily, double fontSize, double opacity)
    {
        FontFamily = new System.Windows.Media.FontFamily(fontFamily);
        Opacity = Math.Clamp(opacity, 0.45, 1.0);
        TranslationTextBlock.FontFamily = new System.Windows.Media.FontFamily(fontFamily);
        TranslationTextBlock.FontSize = fontSize;
        TranslationTextBlock.LineHeight = Math.Max(fontSize + 6, fontSize * 1.45);
        SourceTextBlock.FontSize = Math.Max(12, fontSize - 3);
        SourceTextBlock.LineHeight = Math.Max(18, fontSize + 3);
    }

    private void PinButton_Click(object sender, RoutedEventArgs e)
    {
        IsPinned = !IsPinned;
        PinButton.Content = IsPinned ? "取消" : "固定";
        PinButton.Background = IsPinned ? System.Windows.Media.Brushes.DarkOliveGreen : null;
        PinButton.Foreground = IsPinned ? System.Windows.Media.Brushes.White : null;
        PinChanged?.Invoke(this, IsPinned);
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(_translationText))
        {
            System.Windows.Clipboard.SetText(_translationText);
        }
    }

    private void RetryButton_Click(object sender, RoutedEventArgs e)
    {
        RetryRequested?.Invoke(this, EventArgs.Empty);
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Hide();
    }

    private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.LeftButton == MouseButtonState.Pressed)
        {
            DragStarted?.Invoke(this, EventArgs.Empty);
            DragMove();
            DragCompleted?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Window_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Hide();
        }
    }

    private void DisplayModeBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyDisplayMode();
    }

    private void ApplyDisplayMode()
    {
        if (SourceTextBlock is null || TranslationTextBlock is null || DisplayModeBox is null)
        {
            return;
        }

        var mode = (DisplayModeBox.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? "仅译文";
        SourceTextBlock.Visibility = mode is "仅原文" or "双语对照" ? Visibility.Visible : Visibility.Collapsed;
        TranslationTextBlock.Visibility = mode is "仅译文" or "双语对照" ? Visibility.Visible : Visibility.Collapsed;
    }
}
