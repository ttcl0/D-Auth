using System.Windows;
using Authenticator.Core;

namespace Authenticator.Views;

public partial class AddAccountDialog : Window
{
    internal OtpAuthUri? Result { get; private set; }

    internal AddAccountDialog(OtpAuthUri? prefill = null)
    {
        InitializeComponent();
        if (prefill is not null)
        {
            TbName.Text   = prefill.Name;
            TbIssuer.Text = prefill.Issuer;
            TbSecret.Text = prefill.Secret;
            TbDigits.Text = prefill.Digits.ToString();
            TbPeriod.Text = prefill.Period.ToString();
        }
        TbName.Focus();
    }

    private void Add_Click(object sender, RoutedEventArgs e)
    {
        TbError.Text = string.Empty;

        var name   = TbName.Text.Trim();
        var issuer = TbIssuer.Text.Trim();
        var secret = TbSecret.Text.Trim().Replace(" ", "").Replace("-", "");

        if (string.IsNullOrWhiteSpace(name))   { TbError.Text = "Account name is required."; return; }
        if (string.IsNullOrWhiteSpace(secret)) { TbError.Text = "Secret key is required."; return; }

        if (!int.TryParse(TbDigits.Text, out var digits) || digits is < 6 or > 8)
        { TbError.Text = "Digits must be 6, 7, or 8."; return; }

        if (!int.TryParse(TbPeriod.Text, out var period) || period < 10)
        { TbError.Text = "Period must be at least 10 seconds."; return; }

        if (!Totp.Validate(secret, digits, period))
        { TbError.Text = "Invalid secret key — not a valid Base32 TOTP secret."; return; }

        Result = new OtpAuthUri(name, issuer, secret.ToUpperInvariant(), digits, period);
        DialogResult = true;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
        => DialogResult = false;
}
