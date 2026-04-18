# Desktop Authenticator

A Windows desktop TOTP authenticator built with WPF (.NET 10). Stores your 2FA secret keys in an AES-256-GCM encrypted vault, protected by Windows Hello (PIN, fingerprint, or face).

## Features

- **Windows Hello authentication** — unlock with PIN, fingerprint, or face scan; no master password needed
- **TOTP code generation** — standard 6-digit 30-second codes compatible with Google Authenticator, Authy, etc.
- **QR code scanning** — add accounts by scanning a QR code from your screen
- **Encrypted vault** — secrets stored locally with AES-256-GCM encryption
- **Export secrets** — view raw TOTP secret keys (requires Windows Hello re-verification)
- **Rename / delete accounts**

## Requirements

- Windows 10 (1803+) or Windows 11
- .NET 10 runtime
- Windows Hello set up on your device (PIN, fingerprint, or face)

## Building

```
dotnet build AuthenticatorCS/Authenticator.csproj -c Release
```

Output: `AuthenticatorCS/bin/Release/net10.0-windows10.0.17763.0/Authenticator.exe`

## First Run

On first launch the app will prompt you to set up the vault with Windows Hello. After verifying, a vault is created and encrypted with a randomly generated key secured by your Windows Hello credential. No master password is required.

## Data Storage

The vault and keys are stored in `%LOCALAPPDATA%\Authenticator2FA\` on your machine. These files are never included in this repository.

## Credits

This file was made and brought to you by TTCL (https://github.com/ttcl0) and DignityDC (https://github.com/dignitydc)
