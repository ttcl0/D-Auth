using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Versioning;
using System.Threading.Tasks;
using Windows.Security.Credentials.UI;

namespace Authenticator.Core;

internal enum HelloUnlockResult { Success, NotAvailable, Cancelled, Error }

[SupportedOSPlatform("windows")]
internal sealed class Vault : IDisposable
{
    private static readonly string DbPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Authenticator2FA", "vault.db");

    private readonly VaultDatabase _db = new();

    internal void Unlock(string password)
    {
        var key = KeyStore.DeriveOrLoad(password);
        var dir = Path.GetDirectoryName(DbPath)!;
        Directory.CreateDirectory(dir);
        _db.Open(DbPath, key);
    }

    internal bool VaultExists() => KeyStore.VaultExists();
    internal bool HelloKeyExists() => KeyStore.HelloKeyExists();

    [SupportedOSPlatform("windows10.0.17763.0")]
    internal async Task<HelloUnlockResult> TryUnlockWithHelloAsync()
    {
        try
        {
            var available = await UserConsentVerifier.CheckAvailabilityAsync();
            if (available != UserConsentVerifierAvailability.Available)
                return HelloUnlockResult.NotAvailable;

            var result = await UserConsentVerifier.RequestVerificationAsync("Unlock 2FA Authenticator");
            if (result != UserConsentVerificationResult.Verified)
                return HelloUnlockResult.Cancelled;

            var key = KeyStore.LoadHelloKey();
            var dir = Path.GetDirectoryName(DbPath)!;
            Directory.CreateDirectory(dir);
            _db.Open(DbPath, key);
            return HelloUnlockResult.Success;
        }
        catch
        {
            return HelloUnlockResult.Error;
        }
    }

    /// <summary>First-time setup: verifies with Windows Hello then creates the vault (no password needed).</summary>
    [SupportedOSPlatform("windows10.0.17763.0")]
    internal async Task<HelloUnlockResult> SetupWithHelloAsync()
    {
        try
        {
            var available = await UserConsentVerifier.CheckAvailabilityAsync();
            if (available != UserConsentVerifierAvailability.Available)
                return HelloUnlockResult.NotAvailable;

            var result = await UserConsentVerifier.RequestVerificationAsync("Set up 2FA Authenticator with Windows Hello");
            if (result != UserConsentVerificationResult.Verified)
                return HelloUnlockResult.Cancelled;

            var key = KeyStore.SetupHelloVault();
            var dir = Path.GetDirectoryName(DbPath)!;
            Directory.CreateDirectory(dir);
            _db.Open(DbPath, key);
            return HelloUnlockResult.Success;
        }
        catch
        {
            return HelloUnlockResult.Error;
        }
    }

    internal IReadOnlyList<AccountRecord> Accounts => _db.LoadAll();

    internal void Add(AccountRecord rec) => _db.Insert(rec);
    internal void Delete(long id) => _db.Delete(id);
    internal void Rename(long id, string name) => _db.Rename(id, name);

    public void Dispose() => _db.Dispose();
}
