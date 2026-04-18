using Authenticator.Core;

namespace Authenticator.ViewModels;

internal sealed class UnlockViewModel : ViewModelBase
{
    private bool _hasHello;
    public bool HasHello
    {
        get => _hasHello;
        set => Set(ref _hasHello, value);
    }

    private bool _isHelloSetup;
    /// <summary>True when this is a new vault AND Windows Hello is available — password form is hidden.</summary>
    public bool IsHelloSetup
    {
        get => _isHelloSetup;
        set
        {
            Set(ref _isHelloSetup, value);
            Notify(nameof(ShowPasswordForm));
            Notify(nameof(HelloButtonText));
        }
    }

    /// <summary>False when Hello setup mode is active (hides the entire password form).</summary>
    public bool ShowPasswordForm => !_isHelloSetup;

    public string HelloButtonText => _isHelloSetup
        ? "Set Up with Windows Hello"
        : "Continue with Windows Hello";

    private string _password = string.Empty;
    public string Password
    {
        get => _password;
        set => Set(ref _password, value);
    }

    private string _errorMessage = string.Empty;
    public string ErrorMessage
    {
        get => _errorMessage;
        set => Set(ref _errorMessage, value);
    }

    private bool _isNewVault;
    public bool IsNewVault
    {
        get => _isNewVault;
        set => Set(ref _isNewVault, value);
    }

    private string _confirmPassword = string.Empty;
    public string ConfirmPassword
    {
        get => _confirmPassword;
        set => Set(ref _confirmPassword, value);
    }

    internal bool TryUnlock(Vault vault, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrEmpty(_password))
        {
            error = "Password cannot be empty.";
            return false;
        }

        if (_isNewVault)
        {
            if (_password.Length < 8)
            {
                error = "Master password must be at least 8 characters.";
                return false;
            }
            if (_password != _confirmPassword)
            {
                error = "Passwords do not match.";
                return false;
            }
        }

        try
        {
            vault.Unlock(_password);
            return true;
        }
        catch (System.UnauthorizedAccessException)
        {
            error = "Incorrect password.";
            return false;
        }
        catch (System.Exception ex)
        {
            error = $"Failed to open vault: {ex.Message}";
            return false;
        }
    }
}
