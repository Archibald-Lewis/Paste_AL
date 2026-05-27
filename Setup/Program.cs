using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace Setup;

public partial class App : Application
{
    [STAThread]
    static void Main()
    {
        var app = new App();
        app.Run();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var window = new InstallerWindow();
        window.Show();

        Task.Run(() => RunInstall(window));
    }

    static void KillRunningInstances()
    {
        try
        {
            var procs = Process.GetProcessesByName("Paste_AL");
            foreach (var proc in procs)
            {
                // Skip ourselves (setup.exe might be named setup, not Paste_AL)
                if (proc.Id == Environment.ProcessId) continue;

                try
                {
                    // Try graceful close first
                    if (!proc.HasExited)
                    {
                        proc.CloseMainWindow();
                        if (!proc.WaitForExit(2000))
                        {
                            // Force kill after timeout
                            proc.Kill();
                            proc.WaitForExit(2000);
                        }
                    }
                }
                catch
                {
                    // If any of the above fails, try force kill
                    try { proc.Kill(); } catch { }
                }
                finally
                {
                    proc.Dispose();
                }
            }
        }
        catch { }
    }

    static void RunInstall(InstallerWindow window)
    {
        try
        {
            window.Report("Preparing...", 0);

            string installDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Paste_AL");

            // 0. Kill running Paste_AL if present (allows in-place update)
            window.Report("Closing running instances...", 5);
            KillRunningInstances();

            // 1. Extract embedded payload.zip to temp
            window.Report("Extracting files...", 10);
            var asm = Assembly.GetExecutingAssembly();
            var resourceName = asm.GetManifestResourceNames().First(n => n.EndsWith("payload.zip"));

            string tempZip = Path.GetTempFileName();
            using (var stream = asm.GetManifestResourceStream(resourceName)!)
            using (var fs = File.Create(tempZip))
            {
                stream.CopyTo(fs);
            }

            // 2. Extract to install directory
            window.Report("Installing...", 30);
            if (Directory.Exists(installDir))
            {
                // Clean up old install
                try { Directory.Delete(installDir, true); } catch { }
                Thread.Sleep(500);
            }
            Directory.CreateDirectory(installDir);

            using (var zip = ZipFile.OpenRead(tempZip))
            {
                int total = zip.Entries.Count;
                int current = 0;
                foreach (var entry in zip.Entries)
                {
                    var destPath = Path.Combine(installDir, entry.FullName);
                    var destDir = Path.GetDirectoryName(destPath)!;
                    if (!Directory.Exists(destDir))
                        Directory.CreateDirectory(destDir);

                    if (!string.IsNullOrEmpty(entry.Name))
                    {
                        entry.ExtractToFile(destPath, true);
                    }

                    current++;
                    int pct = 30 + (int)(60.0 * current / total);
                    window.Report($"Installing... ({current}/{total})", pct);
                }
            }

            // Clean up temp zip
            try { File.Delete(tempZip); } catch { }

            // 3. Create shortcuts
            window.Report("Creating shortcuts...", 93);

            string exePath = Path.Combine(installDir, "Paste_AL.exe");
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                "Paste_AL");

            CreateShortcut(Path.Combine(desktopDir, "Paste_AL.lnk"), exePath, installDir);
            Directory.CreateDirectory(startMenuDir);
            CreateShortcut(Path.Combine(startMenuDir, "Paste_AL.lnk"), exePath, installDir);

            // 4. Done
            window.Report("Installation complete!", 100);

            Thread.Sleep(800);

            // Launch the app
            window.Dispatcher.Invoke(() =>
            {
                try
                {
                    Process.Start(new ProcessStartInfo(exePath)
                    {
                        WorkingDirectory = installDir,
                        UseShellExecute = true
                    });
                }
                catch { }
                window.Close();
            });
        }
        catch (Exception ex)
        {
            window.Dispatcher.Invoke(() =>
            {
                MessageBox.Show($"Installation failed:\n{ex.Message}", "Paste_AL Setup",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                window.Close();
            });
        }
    }

    static void CreateShortcut(string shortcutPath, string targetPath, string workingDir)
    {
        try
        {
            // Use WScript Shell COM to create shortcuts
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            shortcut.TargetPath = targetPath;
            shortcut.WorkingDirectory = workingDir;
            shortcut.Description = "Paste_AL - Clipboard Manager";
            shortcut.Save();

            Marshal.ReleaseComObject(shortcut);
            Marshal.ReleaseComObject(shell);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Shortcut creation failed: {ex.Message}");
        }
    }
}

/// <summary>
/// Simple WPF window showing install progress.
/// </summary>
public class InstallerWindow : Window
{
    private readonly System.Windows.Controls.ProgressBar _progress;
    private readonly System.Windows.Controls.TextBlock _status;

    public InstallerWindow()
    {
        Title = "Paste_AL Setup";
        Width = 400;
        Height = 180;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        ResizeMode = ResizeMode.NoResize;
        WindowStyle = WindowStyle.SingleBorderWindow;

        var grid = new System.Windows.Controls.Grid { Margin = new Thickness(20) };
        grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(10) });
        grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });
        grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = new GridLength(20) });
        grid.RowDefinitions.Add(new System.Windows.Controls.RowDefinition { Height = GridLength.Auto });

        var title = new System.Windows.Controls.TextBlock
        {
            Text = "Installing Paste_AL...",
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Margin = new Thickness(0, 0, 0, 12)
        };
        System.Windows.Controls.Grid.SetRow(title, 0);
        grid.Children.Add(title);

        _status = new System.Windows.Controls.TextBlock
        {
            Text = "Preparing...",
            FontSize = 12,
            Foreground = new SolidColorBrush(Color.FromRgb(100, 100, 100))
        };
        System.Windows.Controls.Grid.SetRow(_status, 2);
        grid.Children.Add(_status);

        _progress = new System.Windows.Controls.ProgressBar
        {
            Height = 6,
            Minimum = 0,
            Maximum = 100,
            Value = 0
        };
        System.Windows.Controls.Grid.SetRow(_progress, 4);
        grid.Children.Add(_progress);

        Content = grid;
    }

    public void Report(string message, int percent)
    {
        Dispatcher.Invoke(() =>
        {
            _status.Text = message;
            _progress.Value = percent;
        }, DispatcherPriority.Background);
    }
}
