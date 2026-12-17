using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace NetStucked.Desktop.ViewModels;

public sealed partial class CaptureViewModel : ObservableObject
{
    [ObservableProperty] private string _status = "";

    [RelayCommand]
    private void Open()
    {
        var directory = Path.Combine(AppContext.BaseDirectory, "Capture");
        string[] assets = ["index.html", "app.js", "nat.js", "pcap.js", "capture.css"];
        if (assets.Any(name => !File.Exists(Path.Combine(directory, name))))
        {
            Status = "Capture files are missing. Restore the complete application package.";
            return;
        }

        try
        {
            using var browser = Process.Start(new ProcessStartInfo(Path.Combine(directory, "index.html")) { UseShellExecute = true });
            Status = "";
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            Status = "Unable to open the analyzer. Open Capture/index.html with a current browser.";
        }
    }
}
