namespace PacaRent.Core.Rules;

/// <summary>
/// Deteksi tipe gambar dari byte (bukan Content-Type klien) dan pembuangan metadata (EXIF/GPS, XMP, komentar, teks PNG)
/// tanpa dekode ulang piksel. Murni, tanpa dependensi.
/// </summary>
public static class ImageSanitizer
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public static string? Detect(byte[] b)
    {
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return "image/jpeg";
        if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47 && b[4] == 0x0D && b[5] == 0x0A && b[6] == 0x1A && b[7] == 0x0A) return "image/png";
        if (b.Length >= 12 && b[0] == 'R' && b[1] == 'I' && b[2] == 'F' && b[3] == 'F' && b[8] == 'W' && b[9] == 'E' && b[10] == 'B' && b[11] == 'P') return "image/webp";
        return null;
    }

    /// <summary>Mengembalikan null jika struktur file rusak (ditolak, bukan disimpan apa adanya).</summary>
    public static byte[]? Strip(byte[] data, string contentType) => contentType switch
    {
        "image/jpeg" => StripJpeg(data),
        "image/png" => StripPng(data),
        "image/webp" => StripWebp(data),
        _ => null,
    };

    private static byte[]? StripJpeg(byte[] d)
    {
        var o = new MemoryStream(d.Length);
        o.Write(d, 0, 2); // SOI
        var i = 2;
        while (i + 4 <= d.Length)
        {
            if (d[i] != 0xFF) return null;
            var marker = d[i + 1];
            if (marker == 0xDA) { o.Write(d, i, d.Length - i); return o.ToArray(); } // SOS: sisanya data piksel
            if (marker == 0xD9) { o.Write(d, i, d.Length - i); return o.ToArray(); }
            var len = (d[i + 2] << 8) | d[i + 3];
            if (len < 2 || i + 2 + len > d.Length) return null;
            // Buang APP1..APP15 (EXIF, XMP, ICC dll) dan COM. Pertahankan APP0 (JFIF) dan APP14 (Adobe, perlu warna).
            var drop = (marker is >= 0xE1 and <= 0xED or 0xEF) || marker == 0xFE;
            if (!drop) o.Write(d, i, 2 + len);
            i += 2 + len;
        }
        return null; // tidak ketemu SOS
    }

    private static byte[]? StripPng(byte[] d)
    {
        var o = new MemoryStream(d.Length);
        o.Write(d, 0, 8);
        var i = 8;
        var sawEnd = false;
        while (i + 12 <= d.Length)
        {
            var len = (d[i] << 24) | (d[i + 1] << 16) | (d[i + 2] << 8) | d[i + 3];
            if (len < 0 || i + 12L + len > d.Length) return null;
            var type = System.Text.Encoding.ASCII.GetString(d, i + 4, 4);
            var drop = type is "tEXt" or "iTXt" or "zTXt" or "eXIf" or "tIME";
            if (!drop) o.Write(d, i, 12 + len);
            i += 12 + len;
            if (type == "IEND") { sawEnd = true; break; }
        }
        return sawEnd ? o.ToArray() : null;
    }

    private static byte[]? StripWebp(byte[] d)
    {
        var o = new MemoryStream(d.Length);
        o.Write(d, 0, 12);
        var i = 12;
        while (i + 8 <= d.Length)
        {
            var size = d[i + 4] | (d[i + 5] << 8) | (d[i + 6] << 16) | (d[i + 7] << 24);
            if (size < 0) return null;
            var padded = size + (size & 1);
            if (i + 8L + padded > d.Length) return null;
            var fourcc = System.Text.Encoding.ASCII.GetString(d, i, 4);
            if (fourcc is not ("EXIF" or "XMP "))
            {
                o.Write(d, i, 8 + padded);
            }
            i += 8 + padded;
        }

        var result = o.ToArray();
        // VP8X: bersihkan flag EXIF (0x08) dan XMP (0x04) karena chunk-nya sudah dibuang.
        if (result.Length >= 21 && result[12] == 'V' && result[13] == 'P' && result[14] == '8' && result[15] == 'X') result[20] &= 0xF3;
        var riffSize = result.Length - 8;
        result[4] = (byte)riffSize; result[5] = (byte)(riffSize >> 8); result[6] = (byte)(riffSize >> 16); result[7] = (byte)(riffSize >> 24);
        return result;
    }
}
