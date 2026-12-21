using System.Windows;
using NetStucked.Core;
namespace NetStucked.Desktop.Views;

public partial class RemoteProfileDialog : Window
{
    private readonly RemoteProfile? _old;
    public RemoteProfile? Profile { get; private set; }
    public string Password => Secret.Password;
    public void ClearPassword() => Secret.Clear();
    public RemoteProfileDialog(RemoteProfile? profile)
    {
        InitializeComponent();
        Owner = Application.Current.MainWindow;
        Platform.ItemsSource = Enum.GetValues<CiscoPlatform>();
        Platform.SelectedItem = profile?.Platform ?? CiscoPlatform.IOSXE;
        _old = profile;
        Hint.Text = "Password is stored only in Windows Credential Manager.";
        if (profile == null) return;
        Hint.Text += " Leave blank to keep it for the same endpoint and account.";
        DeviceName.Text = profile.Name; Address.Text = profile.Address; Port.Text = profile.Port.ToString();
        Account.Text = profile.Username; SourceName.Text = profile.Source; Vrf.Text = profile.Vrf;
    }
    private void Save(object sender, RoutedEventArgs args)
    {
        int.TryParse(Port.Text, out int port);
        bool same = _old != null && _old.Address == Address.Text.Trim() && port == _old.Port;
        if (Password.Length == 0 && (!same || Account.Text.Trim() != _old!.Username))
        { Hint.Text = "Enter a password for this endpoint and user."; return; }
        var p = new RemoteProfile(Password.Length > 0 ? Guid.NewGuid() : _old!.Id, DeviceName.Text.Trim(), Address.Text.Trim(), port,
            (CiscoPlatform)Platform.SelectedItem, Account.Text.Trim(), SourceName.Text.Trim(), Vrf.Text.Trim(), same ? _old!.Fingerprint : "");
        try { p.Validate(); } catch (ArgumentException ex) { Hint.Text = ex.Message; return; }
        Profile = p; DialogResult = true;
    }
}
