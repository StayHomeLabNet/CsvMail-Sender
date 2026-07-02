using System.Text;

namespace CsvMailSender.Services;

internal static class CsvEncodingDetector
{
    public static Encoding Detect(byte[] bytes)
    {
        if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
        {
            return new UTF8Encoding(encoderShouldEmitUTF8Identifier: true, throwOnInvalidBytes: true);
        }

        if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
        {
            return new UTF32Encoding(false, true, true);
        }

        if (bytes.Length >= 4 && bytes[0] == 0x00 && bytes[1] == 0x00 && bytes[2] == 0xFE && bytes[3] == 0xFF)
        {
            return new UTF32Encoding(true, true, true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
        {
            return new UnicodeEncoding(false, true, true);
        }

        if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
        {
            return new UnicodeEncoding(true, true, true);
        }

        if (LooksLikeUtf16Le(bytes))
        {
            return new UnicodeEncoding(false, false, true);
        }

        if (LooksLikeUtf16Be(bytes))
        {
            return new UnicodeEncoding(true, false, true);
        }

        var utf8 = new UTF8Encoding(false, true);
        if (CanDecode(bytes, utf8))
        {
            return utf8;
        }

        if (bytes.Contains((byte)0x1B))
        {
            var iso2022Jp = Encoding.GetEncoding(
                50220,
                EncoderFallback.ExceptionFallback,
                DecoderFallback.ExceptionFallback);

            if (CanDecode(bytes, iso2022Jp))
            {
                return iso2022Jp;
            }
        }

        var eucJp = Encoding.GetEncoding(
            51932,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
        if (CanDecode(bytes, eucJp))
        {
            return eucJp;
        }

        var shiftJis = Encoding.GetEncoding(
            932,
            EncoderFallback.ExceptionFallback,
            DecoderFallback.ExceptionFallback);
        if (CanDecode(bytes, shiftJis))
        {
            return shiftJis;
        }

        return Encoding.Default;
    }

    private static bool CanDecode(byte[] bytes, Encoding encoding)
    {
        try
        {
            _ = encoding.GetString(bytes);
            return true;
        }
        catch (DecoderFallbackException)
        {
            return false;
        }
    }

    private static bool LooksLikeUtf16Le(byte[] bytes)
    {
        if (bytes.Length < 4)
        {
            return false;
        }

        var evenNulls = 0;
        var oddNulls = 0;
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == 0)
            {
                if (i % 2 == 0)
                {
                    evenNulls++;
                }
                else
                {
                    oddNulls++;
                }
            }
        }

        return oddNulls > evenNulls * 2 && oddNulls > bytes.Length / 6;
    }

    private static bool LooksLikeUtf16Be(byte[] bytes)
    {
        if (bytes.Length < 4)
        {
            return false;
        }

        var evenNulls = 0;
        var oddNulls = 0;
        for (var i = 0; i < bytes.Length; i++)
        {
            if (bytes[i] == 0)
            {
                if (i % 2 == 0)
                {
                    evenNulls++;
                }
                else
                {
                    oddNulls++;
                }
            }
        }

        return evenNulls > oddNulls * 2 && evenNulls > bytes.Length / 6;
    }
}
