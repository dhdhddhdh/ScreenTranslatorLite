using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace ScreenTranslatorLite.Services;

public sealed class HotkeyService : IDisposable
{
    private const int WmHotkey = 0x0312;
    private const int ModControl = 0x0002;
    private const int VkF2 = 0x71;

    private readonly WindowInteropHelper _helper;
    private HwndSource? _source;

    public event EventHandler? CaptureRequested;
    public event EventHandler? MonitorRequested;

    public HotkeyService(System.Windows.Window window)
    {
        _helper = new WindowInteropHelper(window);
    }

    public void Register()
    {
        _source = HwndSource.FromHwnd(_helper.Handle);
        _source?.AddHook(WndProc);
        RegisterHotKey(_helper.Handle, 1, 0, VkF2);
        RegisterHotKey(_helper.Handle, 2, ModControl, VkF2);
    }

    public void Dispose()
    {
        if (_source is not null)
        {
            _source.RemoveHook(WndProc);
        }

        if (_helper.Handle != IntPtr.Zero)
        {
            UnregisterHotKey(_helper.Handle, 1);
            UnregisterHotKey(_helper.Handle, 2);
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey)
        {
            var id = wParam.ToInt32();
            if (id == 1)
            {
                CaptureRequested?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
            else if (id == 2)
            {
                MonitorRequested?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
        }

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
}
