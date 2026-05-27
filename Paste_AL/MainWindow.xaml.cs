using System.Collections.ObjectModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Paste_AL.Dialogs;
using Paste_AL.Helpers;
using Paste_AL.Models;
using Paste_AL.Services;

namespace Paste_AL;

public partial class MainWindow : Window
{
    private readonly StorageService _storage;
    private readonly HotkeyService _hotkey;
    private AppSettings _settings;
    private bool _preventAutoHide;
    private IntPtr _foregroundBeforeShow;

    public ObservableCollection<ClipboardEntry> Entries { get; } = [];

    private static readonly Dictionary<Key, int> ShortcutKeys = new()
    {
        { Key.D1, 0 }, { Key.D2, 1 }, { Key.D3, 2 }, { Key.D4, 3 }, { Key.D5, 4 },
        { Key.D6, 5 }, { Key.D7, 6 }, { Key.D8, 7 }, { Key.D9, 8 },
        { Key.A, 9 }, { Key.B, 10 }, { Key.C, 11 }, { Key.D, 12 }, { Key.E, 13 },
        { Key.F, 14 }, { Key.G, 15 }, { Key.H, 16 }, { Key.I, 17 }, { Key.J, 18 },
        { Key.K, 19 }, { Key.L, 20 }, { Key.M, 21 }, { Key.N, 22 }, { Key.O, 23 },
        { Key.P, 24 }, { Key.Q, 25 }, { Key.R, 26 }, { Key.S, 27 }, { Key.T, 28 },
        { Key.U, 29 }, { Key.V, 30 }, { Key.W, 31 }, { Key.X, 32 }, { Key.Y, 33 },
        { Key.Z, 34 },
        { Key.NumPad1, 0 }, { Key.NumPad2, 1 }, { Key.NumPad3, 2 },
        { Key.NumPad4, 3 }, { Key.NumPad5, 4 }, { Key.NumPad6, 5 },
        { Key.NumPad7, 6 }, { Key.NumPad8, 7 }, { Key.NumPad9, 8 },
    };

    public MainWindow(StorageService storage, HotkeyService hotkey, AppSettings settings)
    {
        _storage = storage;
        _hotkey = hotkey;
        _settings = settings;

        InitializeComponent();
        DataContext = this;

        this.SourceInitialized += OnSourceInitialized;
        this.Closing += OnClosing;
        _hotkey.HotkeyPressed += OnHotkeyPressed;

        LoadEntries();
        ApplySettings(_settings);
    }

    // ── Acrylic backdrop ──────────────────────────────────────

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;

        var bb = new NativeMethods.DWM_BLURBEHIND
        {
            dwFlags = 0x1,
            fEnable = true,
            hRgnBlur = IntPtr.Zero
        };
        NativeMethods.DwmEnableBlurBehindWindow(hwnd, ref bb);

        try
        {
            int backdropType = NativeMethods.DWMSBT_TRANSIENTWINDOW;
            NativeMethods.DwmSetWindowAttribute(hwnd,
                NativeMethods.DWMWA_SYSTEMBACKDROP_TYPE,
                ref backdropType, Marshal.SizeOf<int>());
        }
        catch { }

        // Apply theme (light/dark detection)
        SetupTheming();
        // Window stays invisible — never shown yet, HWND created via EnsureHandle
    }

    // ── Theme (light / dark detection) ───────────────────────

    private bool IsSystemLightTheme()
    {
        try
        {
            using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 1;
        }
        catch { return false; }
    }

    private void SetupTheming()
    {
        bool isLight = IsSystemLightTheme();
        var accent = (Color)ColorConverter.ConvertFromString(_settings.AccentColor);

        // Blend accent into panel background (15% accent, 85% base)
        var baseDark = Color.FromRgb(24, 24, 28);
        var baseLight = Color.FromRgb(245, 245, 248);
        var bgColor = isLight
            ? Color.FromArgb(210, B(baseLight.R, accent.R, 0.15), B(baseLight.G, accent.G, 0.15), B(baseLight.B, accent.B, 0.15))
            : Color.FromArgb(220, B(baseDark.R, accent.R, 0.12), B(baseDark.G, accent.G, 0.12), B(baseDark.B, accent.B, 0.12));

        RootBorder.Background = new SolidColorBrush(bgColor);

        // Border color tinted with accent
        RootBorder.BorderBrush = new SolidColorBrush(isLight
            ? Color.FromArgb(60, (byte)(accent.R * 0.5), (byte)(accent.G * 0.5), (byte)(accent.B * 0.5))
            : Color.FromArgb(70, (byte)(accent.R * 0.4 + 40), (byte)(accent.G * 0.4 + 40), (byte)(accent.B * 0.4 + 40)));

        // Text colors
        Resources["TextPrimary"] = new SolidColorBrush(
            isLight ? Color.FromRgb(30, 30, 30) : Color.FromRgb(240, 240, 240));
        Resources["TextSecondary"] = new SolidColorBrush(
            isLight ? Color.FromRgb(100, 100, 100) : Color.FromRgb(187, 187, 187));
        Resources["TextMuted"] = new SolidColorBrush(
            isLight ? Color.FromRgb(160, 160, 160) : Color.FromRgb(136, 136, 136));

        // Header — use accent-tinted color
        byte hAlpha = isLight ? (byte)180 : (byte)230;
        double hBase = isLight ? 60 : 220;
        HeaderTitle.Foreground = new SolidColorBrush(Color.FromArgb(
            hAlpha, B(hBase, accent.R, 0.4), B(hBase, accent.G, 0.4), B(hBase, accent.B, 0.4)));
        HeaderHint.Foreground = new SolidColorBrush(isLight
            ? Color.FromArgb((byte)140, (byte)100, (byte)100, (byte)100)
            : Color.FromArgb((byte)120, (byte)180, (byte)180, (byte)180));

        // Separator tinted with accent
        SeparatorBrush.Color = isLight
            ? Color.FromArgb(50, (byte)(accent.R * 0.4), (byte)(accent.G * 0.4), (byte)(accent.B * 0.4))
            : Color.FromArgb(35, (byte)(accent.R * 0.35 + 30), (byte)(accent.G * 0.35 + 30), (byte)(accent.B * 0.35 + 30));

        // Selection — use accent with low opacity
        Resources["SelectBg"] = new SolidColorBrush(Color.FromArgb((byte)(isLight ? 25 : 45), accent.R, accent.G, accent.B));
        Resources["HoverBg"] = new SolidColorBrush(Color.FromArgb((byte)(isLight ? 12 : 20), accent.R, accent.G, accent.B));

        // Accent brush (badges, buttons)
        Resources["AccentBrush"] = new SolidColorBrush(accent);
        Resources["DotBrush"] = new SolidColorBrush(isLight
            ? Color.FromArgb(80, 0, 0, 0)
            : Color.FromArgb(85, 255, 255, 255));

        // Glow — accent-colored, visible
        RootBorder.Effect = new DropShadowEffect
        {
            Color = accent,
            BlurRadius = isLight ? 12 : 22,
            ShadowDepth = 0,
            Opacity = isLight ? 0.25 : 0.50
        };

        // Also update app-level accent for Settings dialog
        Application.Current.Resources["AccentBrush"] = new SolidColorBrush(accent);
    }

    private static byte B(double a, double b, double t)
    {
        return (byte)(a + (b - a) * t);
    }

    // ── Closing → hide to tray (unless installer is running) ──

    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // If setup/installer is running, allow real close for update
        if (IsInstallerRunning())
        {
            // Clean shutdown — installer will replace files
            _hotkey.Uninstall();
            System.Windows.Application.Current.Shutdown();
            return;
        }

        // Normal behavior: hide to tray instead of closing
        e.Cancel = true;
        this.Hide();
    }

    private static bool IsInstallerRunning()
    {
        try
        {
            var setupProcs = System.Diagnostics.Process.GetProcessesByName("setup");
            // Also check for msiexec (in case of MSI install)
            var msiProcs = System.Diagnostics.Process.GetProcessesByName("msiexec");
            return setupProcs.Length > 0 || msiProcs.Length > 0;
        }
        catch
        {
            return false;
        }
    }

    // ── Data ──────────────────────────────────────────────────

    private void LoadEntries()
    {
        Entries.Clear();
        var items = _storage.Load();
        for (int i = 0; i < items.Count; i++)
            items[i].Order = i;
        foreach (var item in items)
            Entries.Add(item);
    }

    private void SaveEntries()
    {
        _storage.Save(Entries.ToList());
    }

    // ── Apply settings (theme) ────────────────────────────────

    public void ApplySettings(AppSettings settings)
    {
        _settings = settings;
        SetupTheming(); // Now updates app-level AccentBrush too
    }

    // ── Show / Hide ───────────────────────────────────────────

    private void OnHotkeyPressed()
    {
        Dispatcher.BeginInvoke(() => TogglePanel());
    }

    private void TogglePanel()
    {
        if (this.Visibility == Visibility.Visible)
            HidePanel();
        else
            ShowPanel();
    }

    public void ShowWindowFromTray()
    {
        ShowPanel();
    }

    private void ShowPanel()
    {
        _foregroundBeforeShow = NativeMethods.GetForegroundWindow();

        PositionAtCursor();
        this.Show();
        ApplyRoundedCorners(); // Ensure rounded after layout
        this.Activate();
        EntryListBox.Focus();
    }

    private void HidePanel()
    {
        this.Hide();
    }

    private void PositionAtCursor()
    {
        NativeMethods.GetCursorPos(out var pt);

        var hMonitor = NativeMethods.MonitorFromPoint(pt, NativeMethods.MONITOR_DEFAULTTONEAREST);
        var monitorInfo = new NativeMethods.MONITORINFO();
        monitorInfo.cbSize = Marshal.SizeOf(monitorInfo);
        NativeMethods.GetMonitorInfo(hMonitor, ref monitorInfo);
        var wa = monitorInfo.rcWork;

        // Adaptive height: header (36) + rows (40 each, max 12 visible) + padding
        int count = Math.Max(Entries.Count, 1); // at least 1 row for empty state
        int rowsVisible = Math.Min(count, 12);
        int winHeight = 42 + rowsVisible * 40; // 42 = header + padding
        this.Height = winHeight;
        this.Width = 420;

        // Preferred: below-right of cursor
        int x = pt.X + 8;
        int y = pt.Y + 20;

        // Push left if overflows right edge
        if (x + 420 > wa.Right)
            x = wa.Right - 420 - 4;

        // Push above if overflows bottom edge
        if (y + winHeight > wa.Bottom)
            y = pt.Y - winHeight - 8;

        // Final clamp to work area
        if (x < wa.Left)     x = wa.Left + 4;
        if (y < wa.Top)      y = wa.Top + 4;
        if (x + 420 > wa.Right)  x = wa.Right - 420 - 4;
        if (y + winHeight > wa.Bottom) y = wa.Bottom - winHeight - 4;

        this.Left = x;
        this.Top = y;
    }

    // ── Window events ─────────────────────────────────────────

    private void Window_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        ApplyRoundedCorners();
    }

    private void ApplyRoundedCorners()
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero) return;

        if (!NativeMethods.GetWindowRect(hwnd, out var rect)) return;
        int w = rect.Right - rect.Left;
        int h = rect.Bottom - rect.Top;
        if (w <= 0 || h <= 0) return;

        int r = 20; // corner radius in physical pixels
        var region = NativeMethods.CreateRoundRectRgn(0, 0, w + 1, h + 1, r, r);
        NativeMethods.SetWindowRgn(hwnd, region, true);
    }

    private void Window_Deactivated(object? sender, EventArgs e)
    {
        if (_preventAutoHide) return;

        Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!_preventAutoHide && this.Visibility == Visibility.Visible)
                HidePanel();
        }), System.Windows.Threading.DispatcherPriority.Background);
    }

    // ── Keyboard shortcuts ────────────────────────────────────

    private void Window_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (ShortcutKeys.TryGetValue(e.Key, out int idx) && idx < Entries.Count)
        {
            EntryListBox.SelectedIndex = idx;
            EntryListBox.ScrollIntoView(Entries[idx]);
            PasteEntry(Entries[idx]);
            e.Handled = true;
            return;
        }

        bool ctrlDown = (Keyboard.Modifiers & ModifierKeys.Control) != 0;

        if (e.Key == Key.Escape)
        {
            HidePanel();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Delete && EntryListBox.SelectedItem is ClipboardEntry delEntry)
        {
            DeleteEntry(delEntry);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Enter && EntryListBox.SelectedItem is ClipboardEntry selEntry)
        {
            PasteEntry(selEntry);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.N && ctrlDown)
        {
            CreateOrEditEntry();
            e.Handled = true;
            return;
        }

        if (e.Key == Key.E && ctrlDown && EntryListBox.SelectedItem is ClipboardEntry editEntry)
        {
            CreateOrEditEntry(editEntry);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Up && EntryListBox.SelectedIndex > 0)
        {
            EntryListBox.SelectedIndex--;
            EntryListBox.ScrollIntoView(Entries[EntryListBox.SelectedIndex]);
            e.Handled = true;
        }
        else if (e.Key == Key.Down && EntryListBox.SelectedIndex < Entries.Count - 1)
        {
            EntryListBox.SelectedIndex++;
            EntryListBox.ScrollIntoView(Entries[EntryListBox.SelectedIndex]);
            e.Handled = true;
        }
    }

    // ── List interactions ─────────────────────────────────────

    private void EntryListBox_PreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement fe && fe.DataContext is ClipboardEntry entry)
        {
            EntryListBox.SelectedItem = entry;
            PasteEntry(entry);
            e.Handled = true;
        }
    }

    private void EntryListBox_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is FrameworkElement fe && fe.DataContext is ClipboardEntry entry)
        {
            CreateOrEditEntry(entry);
            e.Handled = true;
        }
    }

    private void EntryListBox_MouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        if ((e.OriginalSource as FrameworkElement)?.DataContext is ClipboardEntry entry)
        {
            EntryListBox.SelectedItem = entry;

            var menu = new ContextMenu();
            var editItem = new MenuItem { Header = "编辑 (Ctrl+E)" };
            editItem.Click += (_, _) => CreateOrEditEntry(entry);
            var deleteItem = new MenuItem { Header = "删除 (Del)" };
            deleteItem.Click += (_, _) => DeleteEntry(entry);
            menu.Items.Add(editItem);
            menu.Items.Add(new Separator());
            menu.Items.Add(deleteItem);
            menu.IsOpen = true;
        }
    }

    // ── Drag ──────────────────────────────────────────────────

    private void RootBorder_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource == RootBorder)
            this.DragMove();
    }

    private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        this.DragMove();
    }

    // ── Paste ─────────────────────────────────────────────────

    private void PasteEntry(ClipboardEntry entry)
    {
        var targetHwnd = _foregroundBeforeShow;

        ClipboardService.SetText(entry.Value);
        HidePanel();

        if (targetHwnd != IntPtr.Zero)
        {
            Task.Run(() => ClipboardService.PasteToForeground(targetHwnd));
        }
    }

    // ── Create / Edit ─────────────────────────────────────────

    private void CreateOrEditEntry(ClipboardEntry? existing = null)
    {
        _preventAutoHide = true;

        var dialog = new EntryDialog
        {
            Owner = this,
            WindowStartupLocation = WindowStartupLocation.CenterOwner
        };

        if (existing != null)
        {
            dialog.Title = "编辑条目";
            dialog.KeyText = existing.Key;
            dialog.ValueText = existing.Value;
        }
        else
        {
            dialog.Title = "新建条目";
        }

        var result = dialog.ShowDialog();
        _preventAutoHide = false;

        if (result == true)
        {
            if (existing != null)
            {
                existing.Key = dialog.KeyText?.Trim() ?? "";
                existing.Value = dialog.ValueText ?? "";
                var idx = Entries.IndexOf(existing);
                Entries.RemoveAt(idx);
                Entries.Insert(idx, existing);
            }
            else
            {
                var entry = new ClipboardEntry
                {
                    Key = dialog.KeyText?.Trim() ?? "",
                    Value = dialog.ValueText ?? "",
                    Order = Entries.Count
                };
                Entries.Add(entry);
            }
            SaveEntries();
        }

        this.Activate();
        EntryListBox.Focus();
    }

    private void DeleteEntry(ClipboardEntry entry)
    {
        Entries.Remove(entry);
        for (int i = 0; i < Entries.Count; i++)
            Entries[i].Order = i;
        SaveEntries();
    }
}
