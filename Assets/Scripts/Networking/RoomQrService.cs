using System;
using UnityEngine;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace StrikeZone
{
    /// <summary>
    /// Encodes and decodes StrikeZone room join codes using real ISO QR codes via ZXing.Net (MIT).
    /// Zero System.Drawing dependencies — works identically on Windows & Android (IL2CPP).
    /// </summary>
    public static class RoomQrService
    {
        public const string PayloadPrefix = "STRIKEZONE:";

        public static Texture2D GenerateQrTexture(string joinCode, int sizePx = 256)
        {
            if (string.IsNullOrWhiteSpace(joinCode)) return null;
            string payload = PayloadPrefix + joinCode.Trim().ToUpperInvariant();

            var writer = new QRCodeWriter();
            var hints = new System.Collections.Generic.Dictionary<EncodeHintType, object>
            {
                { EncodeHintType.MARGIN, 2 },
                { EncodeHintType.ERROR_CORRECTION, ZXing.QrCode.Internal.ErrorCorrectionLevel.M }
            };
            BitMatrix matrix = writer.encode(payload, BarcodeFormat.QR_CODE, sizePx, sizePx, hints);

            Texture2D tex = new Texture2D(matrix.Width, matrix.Height, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color32[] pixels = new Color32[matrix.Width * matrix.Height];
            Color32 black = new Color32(10, 12, 16, 255);
            Color32 white = new Color32(255, 255, 255, 255);

            for (int y = 0; y < matrix.Height; y++)
            {
                int flipY = matrix.Height - 1 - y;
                for (int x = 0; x < matrix.Width; x++)
                    pixels[flipY * matrix.Width + x] = matrix[x, y] ? black : white;
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            return tex;
        }

        public static bool TryDecodeQrFromPixels(Color32[] pixels, int width, int height, out string joinCode)
        {
            joinCode = null;
            if (pixels == null || width <= 0 || height <= 0 || pixels.Length < width * height)
                return false;

            try
            {
                var reader = new BarcodeReaderGeneric
                {
                    AutoRotate = true,
                    Options = new DecodingOptions
                    {
                        PossibleFormats = new[] { BarcodeFormat.QR_CODE },
                        TryHarder = false
                    }
                };
                // Convert bottom-up Unity Color32[] -> top-down raw RGB24 bytes for RGBLuminanceSource
                byte[] rgb = new byte[width * height * 3];
                for (int y = 0; y < height; y++)
                {
                    int srcRow = (height - 1 - y) * width;
                    int dstRow = y * width * 3;
                    for (int x = 0; x < width; x++)
                    {
                        Color32 c = pixels[srcRow + x];
                        int j = dstRow + x * 3;
                        rgb[j] = c.r;
                        rgb[j + 1] = c.g;
                        rgb[j + 2] = c.b;
                    }
                }
                var lum = new RGBLuminanceSource(rgb, width, height, RGBLuminanceSource.BitmapFormat.RGB24);
                Result res = reader.Decode(lum);
                if (res != null && !string.IsNullOrWhiteSpace(res.Text))
                {
                    joinCode = ExtractRoomCode(res.Text);
                    return !string.IsNullOrEmpty(joinCode);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RoomQrService] Decode error: {ex.Message}");
            }
            return false;
        }

        public static string ExtractRoomCode(string rawQrText)
        {
            if (string.IsNullOrWhiteSpace(rawQrText)) return null;
            string s = rawQrText.Trim().ToUpperInvariant();
            if (s.StartsWith(PayloadPrefix, StringComparison.Ordinal))
                s = s.Substring(PayloadPrefix.Length).Trim();
            // Keep only alphanumeric characters typical of Unity Relay 6-char codes
            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9'))
                    sb.Append(c);
            }
            string clean = sb.ToString();
            return clean.Length >= 4 && clean.Length <= 10 ? clean : null;
        }
    }
}
