using System.Runtime.Versioning;
using System.Threading.Tasks;
using System.Windows;
using Authenticator.Core;
using Authenticator.ViewModels;
using Windows.Security.Credentials.UI;
using WinKey = System.Windows.Input.Key;
using WinKeyArgs = System.Windows.Input.KeyEventArgs;

namespace Authenticator.Views;

[SupportedOSPlatform("windows")]
public partial class UnlockWindow : Window
{
    private readonly Vault _vault;
    private readonly UnlockViewModel _vm;

    internal UnlockWindow(Vault vault)
    {
        _vault = vault;
        _vm = new UnlockViewModel
        {
            IsNewVault = !vault.VaultExists(),
            HasHello   = !vault.VaultExists() ? false : vault.HelloKeyExists()
        };
        InitializeComponent();
        DataContext = _vm;
        BtnUnlock.Content = _vm.IsNewVault ? "Create Vault & Continue" : "Unlock";
        PbPassword.Focus();
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var availability = await UserConsentVerifier.CheckAvailabilityAsync();
        bool helloAvailable = availability == UserConsentVerifierAvailability.Available;

        if (_vm.IsNewVault)
        {
            if (helloAvailable)
            {
                // New vault + Hello available → Hello-only setup mode; no password needed.
                _vm.IsHelloSetup = true;
                _vm.HasHello     = true;
                // Don't auto-trigger — let the user click (they need to read the UI first).
            }
            // else: Hello unavailable → fall through to password form.
        }
        else if (_vm.HasHello)
        {
            // Existing vault with a saved Hello key → auto-trigger.
            await Task.Delay(150);
            await TryWindowsHelloAsync();
        }
    }

    [SupportedOSPlatform("windows10.0.17763.0")]
    private void Hello_Click(object sender, RoutedEventArgs e)
        => _ = TryWindowsHelloAsync();

    [SupportedOSPlatform("windows10.0.17763.0")]
    private async Task TryWindowsHelloAsync()
    {
        if (BtnHello is not null) BtnHello.IsEnabled = false;

        var result = _vm.IsHelloSetup
            ? await _vault.SetupWithHelloAsync()
            : await _vault.TryUnlockWithHelloAsync();

        if (BtnHello is not null) BtnHello.IsEnabled = true;

        if (result == HelloUnlockResult.Success)
        {
            DialogResult = true;
            return;
        }

        if (result == HelloUnlockResult.NotAvailable)
        {
            // Hello not available → drop out of Hello-only setup mode and show password form.
            _vm.IsHelloSetup = false;
            _vm.HasHello     = false;
        }

        // Cancelled or Error: leave the form visible for retry / fallback.
        PbPassword.Focus();
    }

    private void Unlock_Click(object sender, RoutedEventArgs e) => TryUnlock();

    private void Password_KeyDown(object sender, WinKeyArgs e)
    {
        if (e.Key == WinKey.Enter) TryUnlock();
    }

    private void TryUnlock()
    {
        _vm.Password        = PbPassword.Password;
        _vm.ConfirmPassword = PbConfirm.Password;

        if (!_vm.TryUnlock(_vault, out var err))
        {
            _vm.ErrorMessage = err;
            PbPassword.Clear();
            PbConfirm.Clear();
            PbPassword.Focus();
            return;
        }

        DialogResult = true;
    }
}
