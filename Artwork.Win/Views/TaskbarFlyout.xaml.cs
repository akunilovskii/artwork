using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace Artwork.Win.Views;

public partial class TaskbarFlyout : UserControl, IDisposable
{
    private const uint ShowEvent = 0x8002, HideEvent = 0x8003;
    private readonly Popup _popup;
    private readonly Window _owner;
    private readonly EventCallback _callback;
    private readonly IntPtr _hook;
    private readonly IntPtr _bar;
    private IntPtr _previewHost;
    private int _revision;

    internal bool Supported => _hook != IntPtr.Zero;

    public TaskbarFlyout(Window owner, TaskbarItemInfo info)
    {
        InitializeComponent();
        _owner = owner;
        DataContext = info;
        _popup = new Popup { Child = this, Placement = PlacementMode.AbsolutePoint, AllowsTransparency = true, StaysOpen = true };
        MouseLeave += (_, _) => _popup.IsOpen = false;
        _bar = FindWindow("Shell_TrayWnd", null);
        _callback = ShellChanged;
        if (_bar == IntPtr.Zero) return;
        GetWindowThreadProcessId(_bar, out var explorer);
        if (explorer != 0) _hook = SetWinEventHook(ShowEvent, HideEvent, IntPtr.Zero, _callback, explorer, 0, 0);
    }

    // Listen only to Explorer window visibility changes, never to global mouse input.
    private void ShellChanged(IntPtr hook, uint kind, IntPtr window, int objectId, int child, uint thread, uint time)
    {
        if (objectId != 0 || window == IntPtr.Zero) return;
        if (kind == HideEvent)
        {
            if (window != _previewHost) return;
            _previewHost = IntPtr.Zero;
            _ = CloseAfterCrossingAsync(_revision);
            return;
        }
        if (!GetCursorPos(out var point) || !GetWindowRect(_bar, out var bar) ||
            point.Y < bar.Top || point.Y >= bar.Bottom || point.X < bar.Left || point.X >= bar.Right) return;
        _previewHost = window;
        _ = ShowForButtonAsync(bar, ++_revision);
    }

    private async Task CloseAfterCrossingAsync(int revision)
    {
        // Explorer dismisses the heading as the pointer crosses into the player.
        await Task.Delay(480);
        if (_revision != revision || _previewHost != IntPtr.Zero || IsMouseOver) return;
        _revision++;
        _popup.IsOpen = false;
    }

    internal async Task<bool> PreviewAsync()
    {
        if (!GetWindowRect(_bar, out var bar)) return false;
        await ShowForButtonAsync(bar, ++_revision, true);
        return IsLoaded || ActualWidth > 0;
    }

    private async Task ShowForButtonAsync(Bounds bar, int revision, bool preview = false)
    {
        var handle = new WindowInteropHelper(_owner).Handle;
        var id = $"Window: 0x{handle.ToInt64():x}";
        try
        {
            var rect = await Task.Run(() =>
            {
                var root = AutomationElement.FromHandle(_bar);
                var button = root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty,
                    id, PropertyConditionFlags.IgnoreCase));
                return button?.Current.BoundingRectangle ?? Rect.Empty;
            });
            if (revision != _revision || rect.IsEmpty || (!preview && (!GetCursorPos(out var point) || !rect.Contains(point.X, point.Y)))) return;
            var dpi = VisualTreeHelper.GetDpi(_owner);
            var x = Math.Clamp(rect.Left + rect.Width / 2 - Width * dpi.DpiScaleX / 2, bar.Left, bar.Right - Width * dpi.DpiScaleX);
            _popup.HorizontalOffset = x / dpi.DpiScaleX;
            // Leave the Explorer heading and its close button unobstructed.
            _popup.VerticalOffset = bar.Top / dpi.DpiScaleY - Height - 66;
            _popup.IsOpen = true;
            if (preview)
            {
                await Task.Delay(TimeSpan.FromSeconds(4));
                if (revision == _revision) _popup.IsOpen = false;
            }
        }
        catch (Exception ex) when (ex is COMException or ElementNotAvailableException or InvalidOperationException or ArgumentException)
        {
            // Native thumbnail buttons remain available if Explorer rebuilds its automation tree.
        }
    }

    public void Dispose()
    {
        _revision++;
        if (_hook != IntPtr.Zero) UnhookWinEvent(_hook);
        _popup.IsOpen = false;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Bounds { public int Left, Top, Right, Bottom; }
    private delegate void EventCallback(IntPtr hook, uint kind, IntPtr hwnd, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, EventCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hook);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindow(string name, string? title);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint process);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Bounds bounds);
    [DllImport("user32.dll")] private static extern bool GetCursorPos(out System.Drawing.Point point);
}
