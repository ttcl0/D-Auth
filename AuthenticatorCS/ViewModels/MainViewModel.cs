using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.Versioning;
using System.Windows.Input;
using System.Windows.Threading;
using Authenticator.Core;
using Authenticator.Views;

namespace Authenticator.ViewModels;

[SupportedOSPlatform("windows")]
internal sealed class MainViewModel : ViewModelBase, IDisposable
{
    private readonly Vault _vault;
    private readonly DispatcherTimer _timer;

    public ObservableCollection<AccountViewModel> Accounts { get; } = [];

    private AccountViewModel? _selected;
    public AccountViewModel? Selected
    {
        get => _selected;
        set
        {
            Set(ref _selected, value);
            Notify(nameof(HasSelection));
        }
    }

    public bool HasSelection => _selected is not null;

    private string _search = string.Empty;
    public string Search
    {
        get => _search;
        set { Set(ref _search, value); ApplySearch(); }
    }

    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set => Set(ref _statusMessage, value);
    }

    public ICommand CopyCommand { get; }
    public ICommand AddManualCommand { get; }
    public ICommand ScanQrCommand { get; }
    public ICommand DeleteCommand { get; }
    public ICommand RenameCommand { get; }
    public ICommand ExportSecretsCommand { get; }

    internal MainViewModel(Vault vault)
    {
        _vault = vault;

        CopyCommand = new RelayCommand(CopySelected, () => HasSelection);
        AddManualCommand = new RelayCommand(AddManual);
        ScanQrCommand = new RelayCommand(ScanQr);
        DeleteCommand = new RelayCommand(DeleteSelected, () => HasSelection);
        RenameCommand = new RelayCommand(RenameSelected, () => HasSelection);
        ExportSecretsCommand = new RelayCommand(ExportSecrets);

        Reload();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) };
        _timer.Tick += (_, _) => TickAll();
        _timer.Start();
    }

    private void TickAll()
    {
        foreach (var a in Accounts) a.Tick();
    }

    private void Reload()
    {
        var prev = Selected?.Id;
        Accounts.Clear();
        foreach (var rec in _vault.Accounts)
        {
            var vm = new AccountViewModel(rec);
            vm.Tick();
            Accounts.Add(vm);
        }
        Selected = Accounts.FirstOrDefault(a => a.Id == prev);
        ApplySearch();
    }

    private void ApplySearch()
    {
        var term = _search.Trim();
        if (string.IsNullOrEmpty(term)) return;

        var match = Accounts.FirstOrDefault(a =>
            a.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
            a.Issuer.Contains(term, StringComparison.OrdinalIgnoreCase));

        if (match is not null) Selected = match;
    }

    private void CopySelected()
    {
        if (Selected is null) return;
        var code = Selected.RawCode();
        if (string.IsNullOrEmpty(code)) return;
        WpfClipboard.SetText(code);
        Flash("Copied to clipboard");
    }

    private void AddManual()
    {
        var dlg = new AddAccountDialog { Owner = WpfApp.Current.MainWindow };
        if (dlg.ShowDialog() != true) return;
        var result = dlg.Result!;

        if (!Totp.Validate(result.Secret, result.Digits, result.Period))
        {
            WpfMsgBox.Show("Invalid TOTP secret key.", "Error", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Error);
            return;
        }

        try
        {
            _vault.Add(new AccountRecord(0, result.Name, result.Issuer, result.Secret, result.Digits, result.Period));
            Reload();
            Selected = Accounts.FirstOrDefault(a => a.Name == result.Name);
            Flash($"Added \"{result.Name}\"");
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE"))
        {
            WpfMsgBox.Show($"An account named \"{result.Name}\" already exists.", "Duplicate", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Warning);
        }
    }

    private void ScanQr()
    {
        Flash("Scanning screen for QR code…");
        var found = QrScanner.ScanScreen();
        if (found is null)
        {
            Flash("No QR code found on screen.");
            return;
        }

        var dlg = new AddAccountDialog(found) { Owner = WpfApp.Current.MainWindow };
        if (dlg.ShowDialog() != true) { Flash("Cancelled."); return; }
        var result = dlg.Result!;

        try
        {
            _vault.Add(new AccountRecord(0, result.Name, result.Issuer, result.Secret, result.Digits, result.Period));
            Reload();
            Selected = Accounts.FirstOrDefault(a => a.Name == result.Name);
            Flash($"Added \"{result.Name}\" via QR scan");
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE"))
        {
            WpfMsgBox.Show($"An account named \"{result.Name}\" already exists.", "Duplicate", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Warning);
        }
    }

    private void DeleteSelected()
    {
        if (Selected is null) return;
        var r = WpfMsgBox.Show(
            $"Delete \"{Selected.Name}\"? This cannot be undone.",
            "Confirm Delete", WpfMsgBoxBtn.YesNo, WpfMsgBoxImg.Warning);
        if (r != WpfMsgBoxRes.Yes) return;
        var name = Selected.Name;
        _vault.Delete(Selected.Id);
        Reload();
        Flash($"Deleted \"{name}\"");
    }

    private void RenameSelected()
    {
        if (Selected is null) return;
        var dlg = new RenameDialog(Selected.Name) { Owner = WpfApp.Current.MainWindow };
        if (dlg.ShowDialog() != true) return;
        var newName = dlg.NewName;
        if (string.IsNullOrWhiteSpace(newName) || newName == Selected.Name) return;
        try
        {
            _vault.Rename(Selected.Id, newName);
            Reload();
            Selected = Accounts.FirstOrDefault(a => a.Name == newName);
            Flash($"Renamed to \"{newName}\"");
        }
        catch (Exception ex) when (ex.Message.Contains("UNIQUE"))
        {
            WpfMsgBox.Show($"An account named \"{newName}\" already exists.", "Duplicate", WpfMsgBoxBtn.OK, WpfMsgBoxImg.Warning);
        }
    }

    private void ExportSecrets()
    {
        var dlg = new ExportSecretsDialog(_vault.Accounts) { Owner = WpfApp.Current.MainWindow };
        dlg.ShowDialog();
    }

    private void Flash(string msg)
    {
        StatusMessage = msg;
        var t = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        t.Tick += (_, _) => { StatusMessage = string.Empty; t.Stop(); };
        t.Start();
    }

    public void Dispose()
    {
        _timer.Stop();
        _vault.Dispose();
    }
}
