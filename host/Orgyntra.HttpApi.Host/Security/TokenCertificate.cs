using System;
using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Orgyntra.Security;

/// <summary>
/// The certificate that signs and encrypts tokens. It lives in a mounted directory, so people stay signed in when the
/// container is replaced; the first start creates it.
/// </summary>
public static class TokenCertificate
{
    public static void CreateIfMissing(string path, string passphrase)
    {
        if (string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(passphrase))
        {
            throw new InvalidOperationException("Auth:CertificatePath and Auth:CertificatePassphrase must be set.");
        }

        if (File.Exists(path))
        {
            return;
        }

        using var key = RSA.Create(3072);
        var request = new CertificateRequest("CN=Orgyntra tokens", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
        var now = DateTimeOffset.UtcNow;
        using var certificate = request.CreateSelfSigned(now.AddMinutes(-5), now.AddYears(3));

        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        // Written aside and moved, so a crash cannot leave half a file that every later start would fail on.
        var temporary = path + ".new";
        File.WriteAllBytes(temporary, certificate.Export(X509ContentType.Pfx, passphrase));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(temporary, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        }

        File.Move(temporary, path);
    }
}
