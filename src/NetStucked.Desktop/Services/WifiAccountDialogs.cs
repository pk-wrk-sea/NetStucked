using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using NetStucked.Core;
using NetStucked.Desktop.Behaviors;

namespace NetStucked.Desktop.Services;

public interface IWifiAccountDialogs
{
    EnterpriseCredentials? Edit(WifiProfile profile, bool canReveal);
    bool RevealRequested { get; }
    void Reveal(WifiProfile profile, EnterpriseCredentials credentials);
    void Close();
}

public sealed class WifiAccountDialogs : IWifiAccountDialogs
{
    private Window? _active;
    public bool RevealRequested { get; private set; }

    public EnterpriseCredentials? Edit(WifiProfile profile, bool canReveal)
    {
        RevealRequested = false;
        var window = Create("Change User/Pass");
        var content = (StackPanel)window.Content;
        content.Children.Add(new TextBlock { Text = profile.Ssid + " · " + profile.Name + " · " + profile.Security, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        var account = new TextBox { MaxLength = 513 };
        Watermark.SetText(account, @"user, user@domain or DOMAIN\user");
        var password = new PasswordBox { MaxLength = profile.Personal ? 64 : 256 };
        if (!profile.Personal) AddField(content, "Username", account);
        AddField(content, "Password", password);
        content.Children.Add(new TextBlock
        {
            Text = profile.Personal
                ? "Enter a new 8–63 character ASCII passphrase." + (profile.Security == "WPA2-Personal" ? " A 64-digit hex key is also accepted." : "") +
                    (profile.PerUser ? " Windows stores it for this profile." : " This changes the Windows profile for all users.")
                : "Windows applies this profile’s security settings. A protected copy is saved in Windows Credential Manager for password viewing.",
            TextWrapping = TextWrapping.Wrap, Margin = new(0, 10, 0, 0)
        });
        var row = Actions(content);
        if (canReveal)
        {
            var reveal = new Button { Content = "View saved account", Margin = new(0, 0, 6, 0) };
            reveal.Click += (_, _) => { RevealRequested = true; window.DialogResult = false; };
            row.Children.Add(reveal);
        }
        var save = new Button { Content = "Save", IsDefault = true, IsEnabled = false };
        save.SetResourceReference(FrameworkElement.StyleProperty, "PrimaryButton");
        row.Children.Add(save);
        row.Children.Add(new Button { Content = "Cancel", IsCancel = true, Margin = new(6, 0, 0, 0) });
        account.TextChanged += (_, _) => UpdateSave();
        password.PasswordChanged += (_, _) => UpdateSave();
        EnterpriseCredentials? submitted = null;
        save.Click += (_, _) =>
        {
            string username = "", domain = "";
            if (!profile.Personal && !EnterpriseCredentials.TrySplitAccount(account.Text, out username, out domain)) return;
            submitted = new(username, password.Password, domain, true);
            window.DialogResult = true;
        };
        window.Loaded += (_, _) => (profile.Personal ? (Control)password : account).Focus();
        try { return Show(window) == true ? submitted : null; }
        finally { password.Clear(); account.Clear(); }

        void UpdateSave()
        {
            using var secret = password.SecurePassword;
            save.IsEnabled = profile.Personal
                ? secret.Length is >= 8 and <= 63 && password.Password.All(c => c is >= ' ' and <= '~') ||
                  profile.Security == "WPA2-Personal" && secret.Length == 64 && password.Password.All(Uri.IsHexDigit)
                : EnterpriseCredentials.TrySplitAccount(account.Text, out _, out _) && secret.Length > 0;
        }
    }

    public void Reveal(WifiProfile profile, EnterpriseCredentials credentials)
    {
        var window = Create("Saved Wi-Fi account");
        var content = (StackPanel)window.Content;
        content.Children.Add(new TextBlock { Text = profile.Ssid, TextWrapping = TextWrapping.Wrap });
        var account = new TextBox { Text = credentials.Domain.Length == 0 ? credentials.Username : credentials.Domain + "\\" + credentials.Username, IsReadOnly = true };
        AddField(content, "Username", account);
        var password = new TextBox { IsReadOnly = true, IsUndoEnabled = false, Visibility = Visibility.Collapsed, ContextMenu = null };
        CommandManager.AddPreviewCanExecuteHandler(password, (_, args) =>
        {
            if (args.Command == ApplicationCommands.Copy || args.Command == ApplicationCommands.Cut)
            { args.CanExecute = false; args.Handled = true; }
        });
        AutomationProperties.SetName(password, "Saved password");
        content.Children.Add(password);
        var row = Actions(content);
        var reveal = new Button { Content = "Show password" };
        var close = new Button { Content = "Close", IsCancel = true, Margin = new(6, 0, 0, 0) };
        row.Children.Add(reveal);
        row.Children.Add(close);
        reveal.Click += (_, _) =>
        {
            if (password.Visibility == Visibility.Visible) Hide();
            else { password.Text = credentials.Password; password.Visibility = Visibility.Visible; reveal.Content = "Hide password"; }
        };
        window.Deactivated += (_, _) => Hide();
        try { Show(window); }
        finally { Hide(); account.Clear(); }

        void Hide()
        {
            password.Clear();
            password.Visibility = Visibility.Collapsed;
            reveal.Content = "Show password";
        }
    }

    public void Close() => _active?.Close();

    private bool? Show(Window window)
    {
        _active = window;
        try { return window.ShowDialog(); }
        finally { _active = null; }
    }

    private static Window Create(string title)
    {
        var window = new Window
        {
            Owner = Application.Current.MainWindow, Title = title, Width = 450, SizeToContent = SizeToContent.Height,
            ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Content = new StackPanel { Margin = new Thickness(16) }
        };
        ThemeService.ApplyWindow(window);
        WindowWorkArea.LimitDialog(window);
        return window;
    }

    private static void AddField(StackPanel content, string label, Control field)
    {
        content.Children.Add(new TextBlock { Text = label, Margin = new(0, 8, 0, 3) });
        AutomationProperties.SetName(field, label);
        content.Children.Add(field);
    }

    private static StackPanel Actions(StackPanel content)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new(0, 12, 0, 0) };
        content.Children.Add(row);
        return row;
    }
}
