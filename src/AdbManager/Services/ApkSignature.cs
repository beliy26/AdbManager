using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using AdbManager.Apk;

namespace AdbManager.Services;

/// <summary>
/// Кем подписан APK (ЧистыйТВ 1.0.12): сертификаты из блока подписи v2/v3 и из META-INF (v1).
/// Сверяем сертификат с закреплённым, саму подпись проверяет Android при установке.
/// </summary>
public static class ApkSignature
{
    /// <summary>LeanKey (github.com/yuliskov/LeanKeyboard): сертификат автора, SHA-256 — как в ЧистомТВ.</summary>
    public const string LeanKeyCert = "955ef7b51f8fb9e4036678471a9edea0bbb3bb9b02753f796d9d6bf19dc2002d";

    /// <summary>
    /// Ключи Google, которыми подписан Gboard: SHA-256 ключа 58:E1:C4:13… (им же подписаны сервисы Google)
    /// и SHA-1 обоих ключей — второй APKMirror называет только по SHA-1.
    /// </summary>
    private static readonly HashSet<string> GoogleSha256 = ["1975b2f17177bc89a5dff31f9e64a6cae281a53dc1d1d59b1d147fe1c82afa00"];
    private static readonly HashSet<string> GoogleSha1 = ["38918a453d07199354f8b19af05ec6562ced5788", "58e1c4133f7441ec3d2c270270a14802da47ba0e"];

    public const string GboardPackage = "com.google.android.inputmethod.latin";

    /// <summary>SHA-256 сертификатов APK (v2/v3 и v1).</summary>
    public static HashSet<string> CertHashes(string path) =>
        Certificates(path).Select(c => Hex(SHA256.HashData(c))).ToHashSet();

    /// <summary>
    /// Gboard человек скачивает сам, поэтому проверяем до установки: обычный APK (не сборка из нескольких файлов),
    /// в манифесте пакет Gboard, подписан Google. null — всё в порядке, иначе — что сказать.
    /// </summary>
    public static string? GboardProblem(string path)
    {
        var name = Path.GetFileName(path);
        try
        {
            using var zip = ZipFile.OpenRead(path);
            var manifest = zip.GetEntry("AndroidManifest.xml");
            if (manifest is null)
                return zip.Entries.Any(e => e.FullName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                    ? Res.Format("GboardBundleFormat", name)
                    : Res.Format("GboardNotApkFormat", name);
            if (ReadPackage(manifest) != GboardPackage)
                return Res.Format("GboardWrongPackageFormat", name);
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ArgumentException or IndexOutOfRangeException)
        {
            return Res.Format("GboardNotApkFormat", name);
        }

        var signed = Certificates(path).Any(c => GoogleSha256.Contains(Hex(SHA256.HashData(c))) || GoogleSha1.Contains(Hex(SHA1.HashData(c))));
        return signed ? null : Res.Format("GboardNotGoogleFormat", name);
    }

    public static bool HasPackage(string path, string expectedPackage)
    {
        using var zip = ZipFile.OpenRead(path);
        return zip.GetEntry("AndroidManifest.xml") is { } manifest && ReadPackage(manifest) == expectedPackage;
    }

    private static string? ReadPackage(ZipArchiveEntry manifest)
    {
        if (manifest.Length is <= 0 or > 4 * 1024 * 1024) return null;
        var bytes = new byte[(int)manifest.Length];
        using var stream = manifest.Open();
        stream.ReadExactly(bytes);
        var root = AxmlParser.Parse(bytes);
        return root.Name == "manifest" ? root.Attr("package")?.Raw : null;
    }

    private static string Hex(byte[] hash) => Convert.ToHexString(hash).ToLowerInvariant();

    /// <summary>Сертификаты (DER) из блока подписи v2/v3 и из META-INF/*.RSA|DSA|EC (у части сборок Google нет v2/v3).</summary>
    public static List<byte[]> Certificates(string path)
    {
        var result = new List<byte[]>();
        try
        {
            using var f = File.OpenRead(path);
            ReadSigningBlock(f, result);
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or IndexOutOfRangeException or EndOfStreamException) { }

        try
        {
            using var zip = ZipFile.OpenRead(path);
            foreach (var e in zip.Entries.Where(e => System.Text.RegularExpressions.Regex.IsMatch(e.FullName, @"^META-INF/[^/]+\.(RSA|DSA|EC)$",
                         System.Text.RegularExpressions.RegexOptions.IgnoreCase)))
            {
                using var ms = new MemoryStream();
                using (var s = e.Open()) s.CopyTo(ms);
                // PKCS#7 из META-INF: X509CertificateLoader его не читает, остаётся Import.
#pragma warning disable SYSLIB0057
                var certs = new X509Certificate2Collection();
                certs.Import(ms.ToArray());
#pragma warning restore SYSLIB0057
                result.AddRange(certs.Select(c => c.RawData));
            }
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or CryptographicException) { }
        return result;
    }

    private const uint V2 = 0x7109871a;
    private const uint V3 = 0xf05368c0;

    private static byte[] ReadAt(Stream f, long from, int n)
    {
        var b = new byte[n];
        f.Position = from;
        f.ReadExactly(b);
        return b;
    }

    // Читаем только хвост файла и сам блок подписи.
    private static void ReadSigningBlock(Stream f, List<byte[]> result)
    {
        var tailSize = (int)Math.Min(f.Length, 65557);
        var tail = ReadAt(f, f.Length - tailSize, tailSize);
        var eocd = -1;
        for (var i = tailSize - 22; i >= 0; i--)
            if (BitConverter.ToUInt32(tail, i) == 0x06054b50) { eocd = i; break; }
        if (eocd < 0) return;

        long cd = BitConverter.ToUInt32(tail, eocd + 16);
        if (cd < 24) return;
        var footer = ReadAt(f, cd - 24, 24);
        if (Encoding.ASCII.GetString(footer, 8, 16) != "APK Sig Block 42") return;
        var blockSize = BitConverter.ToInt64(footer, 0);
        if (blockSize < 24 || blockSize > 16 * 1024 * 1024 || blockSize + 8 > cd) return;
        var b = ReadAt(f, cd - blockSize - 8, (int)blockSize + 8);

        // Пары «длина (8) | id (4) | значение» между размером блока и подвалом.
        var end = b.Length - 24;
        var pos = 8;
        while (end - pos >= 12)
        {
            var len = BitConverter.ToInt64(b, pos);
            if (len < 4 || len > end - pos - 8) break;
            var id = BitConverter.ToUInt32(b, pos + 8);
            if (id is V2 or V3 or 0x1b93ad61) Signers(b.AsSpan(pos + 12, (int)len - 4), result);
            pos += 8 + (int)len;
        }
    }

    // signers: последовательность signer → signed data → digests, certificates (каждое — с префиксом длины).
    private static void Signers(ReadOnlySpan<byte> value, List<byte[]> result)
    {
        if (!TryReadField(ref value, out var signers)) return;
        while (TryReadField(ref signers, out var signer))
        {
            if (TryReadField(ref signer, out var signedData) && TryReadField(ref signedData, out _) &&
                TryReadField(ref signedData, out var certificates) && TryReadField(ref certificates, out var first) &&
                !first.IsEmpty)
                result.Add(first.ToArray());
        }
    }

    private static bool TryReadField(ref ReadOnlySpan<byte> data, out ReadOnlySpan<byte> field)
    {
        field = default;
        if (data.Length < 4) return false;
        var length = BitConverter.ToUInt32(data);
        if (length > data.Length - 4) return false;
        field = data.Slice(4, (int)length);
        data = data[(4 + (int)length)..];
        return true;
    }
}
