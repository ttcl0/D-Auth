using System.Collections.Generic;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using System.Windows;
using Authenticator.Core;
using Windows.Security.Credentials.UI;

namespace Authenticator.Views;

public partial class ExportSecretsDialog : Window
{
    private readonly IReadOnlyList<AccountRecord> _accounts;

    internal ExportSecretsDialog(IReadOnlyList<AccountRecord> accounts)
    {
        _accounts = accounts;
        InitializeComponent();
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var available = await UserConsentVerifier.CheckAvailabilityAsync();
        if (available != UserConsentVerifierAvailability.Available)
        {
            // Windows Hello not available on this device — show secrets directly.
            ShowSecrets();
            return;
        }

        await Task.Delay(150);
        await TryWindowsHelloAsync();
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private void Hello_Click(object sender, RoutedEventArgs e)
        => _ = TryWindowsHelloAsync();

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async Task TryWindowsHelloAsync()
    {
        BtnHello.IsEnabled = false;
        ErrorBorder.Visibility = Visibility.Collapsed;

        var result = await UserConsentVerifier.RequestVerificationAsync(
            "Verify your identity to view 2FA secret keys");

        if (result == UserConsentVerificationResult.Verified)
        {
            ShowSecrets();
            return;
        }

        BtnHello.IsEnabled = true;
        ErrorText.Text = result switch
        {
            UserConsentVerificationResult.DeviceNotPresent => "Windows Hello is not set up on this device.",
            UserConsentVerificationResult.Canceled         => "Verification was cancelled. Please try again.",
            _                                              => "Verification failed. Please try again."
        };
        ErrorBorder.Visibility = Visibility.Visible;
    }

    private void ShowSecrets()
    {
        AccountList.ItemsSource  = _accounts;
        HelloOverlay.Visibility  = Visibility.Collapsed;
        SecretsContent.Visibility = Visibility.Visible;
    }

    private void CopySecret_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string secret)
            WpfClipboard.SetText(secret);
    }

    private void Close_Click(object sender, RoutedEventArgs e)
        => Close();
}
