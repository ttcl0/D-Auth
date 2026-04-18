using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.Versioning;
using System.Web;
using ZXing;
using ZXing.Common;
using ZXing.Windows.Compatibility;
using ZXing.Common.Detector;

namespace Authenticator.Core;

[SupportedOSPlatform("windows")]
internal static class QrScanner
{
    internal static OtpAuthUri? ScanScreen()
    {
        var screens = GetAllScreenBitmaps();
        foreach (var bmp in screens)
        {
            var result = TryDecode(bmp);
            bmp.Dispose();
            if (result is not null)
                return result;
        }
        return null;
    }

    internal static OtpAuthUri? ScanBitmap(Bitmap bmp)
        => TryDecode(bmp);

    private static OtpAuthUri? TryDecode(Bitmap bmp)
    {
        var func = new BitmapLuminanceSource(bmp);
        var hybrid = new HybridBinarizer(func);
        var binaryBmp = new BinaryBitmap(hybrid);

        var hints = new System.Collections.Generic.Dictionary<DecodeHintType, object>
        {
            [DecodeHintType.TRY_HARDER] = true,
            [DecodeHintType.POSSIBLE_FORMATS] = new System.Collections.Generic.List<BarcodeFormat> { BarcodeFormat.QR_CODE }
        };

        var reader = new ZXing.QrCode.QRCodeReader();
        ZXing.Result? result;
        try { result = reader.decode(binaryBmp, hints); }
        catch { result = null; }

        if (result is null) return null;
        return ParseOtpAuth(result.Text);
    }

    private static List<Bitmap> GetAllScreenBitmaps()
    {
        var list = new List<Bitmap>();
        foreach (var screen in System.Windows.Forms.Screen.AllScreens)
        {
            var b = screen.Bounds;
            var bmp = new Bitmap(b.Width, b.Height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.CopyFromScreen(b.Location, System.Drawing.Point.Empty, b.Size);
            list.Add(bmp);
        }
        return list;
    }

    private static OtpAuthUri? ParseOtpAuth(string uri)
    {
        if (!uri.StartsWith("otpauth://totp/", StringComparison.OrdinalIgnoreCase))
            return null;

        try
        {
            var u = new Uri(uri);
            var label = Uri.UnescapeDataString(u.AbsolutePath.TrimStart('/'));
            var query = HttpUtility.ParseQueryString(u.Query);

            var secret = query["secret"];
            if (string.IsNullOrWhiteSpace(secret)) return null;

            var issuer = query["issuer"] ?? string.Empty;
            var name = label.Contains(':') ? label.Split(':', 2)[1].Trim() : label;
            if (!string.IsNullOrWhiteSpace(issuer) && !name.Contains(issuer))
                name = $"{issuer} ({name})";

            if (!int.TryParse(query["digits"] ?? "6", out var digits) || digits is < 6 or > 8) digits = 6;
            if (!int.TryParse(query["period"] ?? "30", out var period) || period <= 0) period = 30;

            return new(name.Trim(), issuer.Trim(), secret.Trim().ToUpperInvariant(), digits, period);
        }
        catch
        {
            return null;
        }
    }
}

internal sealed record OtpAuthUri(string Name, string Issuer, string Secret, int Digits, int Period);
