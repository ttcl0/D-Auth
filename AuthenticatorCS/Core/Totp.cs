using System;
using System.Security.Cryptography;
using System.Text;

namespace Authenticator.Core;

internal static class Totp
{
    internal static string Generate(string base32Secret, int digits = 6, int period = 30)
    {
        var key = Base32.Decode(base32Secret.Trim().ToUpperInvariant().Replace(" ", "").Replace("-", ""));
        var counter = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / period;
        return Compute(key, counter, digits);
    }

    internal static bool Validate(string base32Secret, int digits = 6, int period = 30)
    {
        try
        {
            Generate(base32Secret, digits, period);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static string Compute(byte[] key, long counter, int digits)
    {
        var msg = BitConverter.GetBytes(counter);
        if (BitConverter.IsLittleEndian) Array.Reverse(msg);

        using var hmac = new HMACSHA1(key);
        var hash = hmac.ComputeHash(msg);

        var offset = hash[^1] & 0x0F;
        var code = ((hash[offset] & 0x7F) << 24)
                 | ((hash[offset + 1] & 0xFF) << 16)
                 | ((hash[offset + 2] & 0xFF) << 8)
                 | (hash[offset + 3] & 0xFF);

        return (code % (int)Math.Pow(10, digits)).ToString().PadLeft(digits, '0');
    }

    internal static double SecondsRemaining(int period = 30)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / 1000.0;
        return period - (now % period);
    }
}

internal static class Base32
{
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    internal static byte[] Decode(string input)
    {
        var bits = 0;
        var value = 0;
        var index = 0;
        var output = new byte[input.Length * 5 / 8];

        foreach (var ch in input)
        {
            var pos = Alphabet.IndexOf(ch);
            if (pos < 0) throw new FormatException($"Invalid Base32 character: {ch}");
            value = (value << 5) | pos;
            bits += 5;
            if (bits >= 8)
            {
                output[index++] = (byte)(value >> (bits - 8));
                bits -= 8;
            }
        }

        return output[..index];
    }
}
