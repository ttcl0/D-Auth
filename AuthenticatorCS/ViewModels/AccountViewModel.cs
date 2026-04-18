using System;
using Authenticator.Core;

namespace Authenticator.ViewModels;

internal sealed class AccountViewModel(AccountRecord rec) : ViewModelBase
{
    internal AccountRecord Record { get; private set; } = rec;

    public long Id => Record.Id;
    public string Issuer => Record.Issuer;
    public int Digits => Record.Digits;
    public int Period => Record.Period;

    private string _name = rec.Name;
    public string Name
    {
        get => _name;
        set => Set(ref _name, value);
    }

    private string _code = "--- ---";
    public string Code
    {
        get => _code;
        private set => Set(ref _code, value);
    }

    private double _progress;
    public double Progress
    {
        get => _progress;
        private set => Set(ref _progress, value);
    }

    private int _secondsLeft;
    public int SecondsLeft
    {
        get => _secondsLeft;
        private set => Set(ref _secondsLeft, value);
    }

    private bool _isExpiring;
    public bool IsExpiring
    {
        get => _isExpiring;
        private set => Set(ref _isExpiring, value);
    }

    private bool _isUrgent;
    public bool IsUrgent
    {
        get => _isUrgent;
        private set => Set(ref _isUrgent, value);
    }

    internal void Tick()
    {
        try
        {
            var raw = Totp.Generate(Record.Secret, Record.Digits, Record.Period);
            Code = raw.Length >= 6 ? $"{raw[..(raw.Length / 2)]} {raw[(raw.Length / 2)..]}" : raw;
        }
        catch
        {
            Code = "INVALID";
        }

        var rem = Totp.SecondsRemaining(Record.Period);
        Progress = rem / Record.Period * 100.0;
        SecondsLeft = Math.Max(1, (int)Math.Ceiling(rem));
        IsExpiring = rem <= 10;
        IsUrgent = rem <= 5;
    }

    internal string RawCode()
    {
        try { return Totp.Generate(Record.Secret, Record.Digits, Record.Period); }
        catch { return string.Empty; }
    }
}
