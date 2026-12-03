using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using NetStucked.Infrastructure;
using Screen = System.Windows.Forms.Screen;
using Rectangle = System.Drawing.Rectangle;
using PixelPoint = System.Drawing.Point;

namespace NetStucked.Desktop.Behaviors;

public static class WindowWorkArea
{
    public static void ApplyPreset(Window window, string preset)
    {
        window.WindowState = WindowState.Normal;
        if (preset == "Auto · Fit work area") { Restore(window, null); return; }
        string[] parts = preset.Split('×', StringSplitOptions.TrimEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out int width) || !int.TryParse(parts[1], out int height)) return;
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        var screen = Screen.FromHandle(hwnd);
        double scale = Scale(hwnd, screen);
        Restore(window, new SavedWindowPlacement("", 0, 0, width / scale, height / scale, false));
    }

    public static void Restore(Window window, SavedWindowPlacement? saved)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        var current = Screen.FromHandle(hwnd);
        var target = saved is null ? null : Screen.AllScreens.FirstOrDefault(s => s.DeviceName == saved.Monitor);
        var screen = target ?? current;
        double scale = Scale(hwnd, screen);
        ApplyMinimum(window, screen, scale);
        var bounds = Fit(screen.WorkingArea, scale, saved, target is not null);
        SetWindowPos(hwnd, IntPtr.Zero, bounds.X, bounds.Y, bounds.Width, bounds.Height, 0x0014); // No activation or Z-order change.
        if (saved?.Maximized == true) window.WindowState = WindowState.Maximized;
    }

    // All desktop coordinates passed to the window manager are physical pixels.
    // Only the saved size and offset relative to this monitor's work area are in DIPs.
    internal static Rectangle Fit(Rectangle area, double scale, SavedWindowPlacement? saved, bool sameMonitor)
    {
        bool valid = saved is { Width: > 0, Height: > 0 } && double.IsFinite(saved.Width) && double.IsFinite(saved.Height)
            && double.IsFinite(saved.Left) && double.IsFinite(saved.Top);
        int margin = (int)Math.Round(12 * scale);
        int width = (int)Math.Round(Math.Clamp(valid ? saved!.Width * scale : Math.Min(1536 * scale, area.Width - 2 * margin),
            Math.Min(500 * scale, area.Width), area.Width));
        int height = (int)Math.Round(Math.Clamp(valid ? saved!.Height * scale : Math.Min(1024 * scale, area.Height - 2 * margin),
            Math.Min(320 * scale, area.Height), area.Height));
        double x = valid && sameMonitor ? saved!.Left * scale : (area.Width - width) / 2d;
        double y = valid && sameMonitor ? saved!.Top * scale : (area.Height - height) / 2d;
        return new(area.Left + (int)Math.Round(Math.Clamp(x, 0, area.Width - width)),
            area.Top + (int)Math.Round(Math.Clamp(y, 0, area.Height - height)), width, height);
    }

    public static SavedWindowPlacement? Capture(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        var placement = new Placement { Length = Marshal.SizeOf<Placement>() };
        if (hwnd == IntPtr.Zero || !GetWindowPlacement(hwnd, ref placement)) return null;
        var screen = Screen.FromHandle(hwnd);
        var bounds = placement.Normal;
        double scale = Scale(hwnd, screen);
        // WINDOWPLACEMENT uses workspace coordinates, including on monitors with a left/top taskbar.
        return new(screen.DeviceName, (bounds.Left - screen.Bounds.Left) / scale, (bounds.Top - screen.Bounds.Top) / scale,
            (bounds.Right - bounds.Left) / scale, (bounds.Bottom - bounds.Top) / scale,
            placement.Show == 3 || (placement.Show == 2 && (placement.Flags & 2) != 0));
    }

    private static void ApplyMinimum(Window window, Screen monitor, double scale)
    {
        window.MinWidth = Math.Min(500, Math.Floor(monitor.WorkingArea.Width / scale));
        window.MinHeight = Math.Min(320, Math.Floor(monitor.WorkingArea.Height / scale));
    }

    public static void RefreshMinimum(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        var monitor = Screen.FromHandle(hwnd);
        ApplyMinimum(window, monitor, Scale(hwnd, monitor));
    }

    public static void EnsureVisible(Window window)
    {
        RefreshMinimum(window);
        if (window.WindowState != WindowState.Normal) return;
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        if (!GetWindowRect(hwnd, out var rect)) return;
        var area = Screen.FromHandle(hwnd).WorkingArea;
        var bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
        if (area.Contains(bounds)) return;
        // A user can deliberately span two attached monitors.
        if (Screen.AllScreens.Count(s => s.WorkingArea.IntersectsWith(bounds)) > 1 &&
            Screen.AllScreens.Any(s => s.WorkingArea.Contains(new PixelPoint(bounds.Left + bounds.Width / 2, bounds.Top + 12)))) return;
        int width = Math.Min(bounds.Width, area.Width), height = Math.Min(bounds.Height, area.Height);
        SetWindowPos(hwnd, IntPtr.Zero, Math.Clamp(bounds.Left, area.Left, area.Right - width),
            Math.Clamp(bounds.Top, area.Top, area.Bottom - height), width, height, 0x0014);
    }

    public static void LimitDialog(Window dialog)
    {
        if (dialog.Owner is not { } owner) return;
        IntPtr hwnd = new WindowInteropHelper(owner).Handle;
        if (hwnd == IntPtr.Zero) return;
        var screen = Screen.FromHandle(hwnd);
        double scale = Scale(hwnd, screen);
        dialog.MaxHeight = Math.Min(dialog.MaxHeight, screen.WorkingArea.Height / scale);
        dialog.MaxWidth = Math.Min(dialog.MaxWidth, screen.WorkingArea.Width / scale);
    }

    public static string Describe(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        var screen = Screen.FromHandle(hwnd);
        double scale = Scale(hwnd, screen);
        string version = typeof(WindowWorkArea).Assembly.GetName().Version?.ToString(3) ?? "";
        return $"NetStucked {version} / Windows build {Environment.OSVersion.Version.Build}\nMonitor: {screen.DeviceName}\n" +
            $"Display: {screen.Bounds.Width} × {screen.Bounds.Height} px at {scale:P0}\n" +
            $"Work area: {screen.WorkingArea.Width} × {screen.WorkingArea.Height} px\n" +
            $"Window: {window.ActualWidth:F0} × {window.ActualHeight:F0} DIP ({window.WindowState})";
    }

    public static bool IsWithinWorkArea(Window window)
    {
        IntPtr hwnd = new WindowInteropHelper(window).Handle;
        // The native resize border is invisible and can extend past the maximized work area.
        if (DwmGetWindowAttribute(hwnd, 9, out var rect, Marshal.SizeOf<Rect>()) != 0 && !GetWindowRect(hwnd, out rect)) return false;
        return Screen.FromHandle(hwnd).WorkingArea.Contains(Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom));
    }

    private static double Scale(IntPtr hwnd, Screen screen)
    {
        if (screen.DeviceName == Screen.FromHandle(hwnd).DeviceName && GetDpiForWindow(hwnd) is > 0 and var dpi) return dpi / 96d;
        var center = new PixelPoint(screen.Bounds.Left + screen.Bounds.Width / 2, screen.Bounds.Top + screen.Bounds.Height / 2);
        return GetDpiForMonitor(MonitorFromPoint(center, 2), 0, out uint targetDpi, out _) == 0 ? targetDpi / 96d : 1d;
    }

    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Placement
    {
        public int Length, Flags, Show;
        public PixelPoint Min, Max;
        public Rect Normal;
    }
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(PixelPoint point, uint flags);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint x, out uint y);
    [DllImport("user32.dll")] private static extern bool GetWindowPlacement(IntPtr hwnd, ref Placement placement);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hwnd, out Rect rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int width, int height, uint flags);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out Rect rect, int size);
}
