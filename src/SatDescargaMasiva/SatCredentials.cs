using System;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SatDescargaMasiva;

public class SatCredentials : IDisposable
{
    private bool _disposed;

    public string Rfc { get; }
    public X509Certificate2 Certificate { get; }

    public SatCredentials(string rfc, X509Certificate2 certificate)
    {
        Rfc = rfc ?? throw new ArgumentNullException(nameof(rfc));
        Certificate = certificate ?? throw new ArgumentNullException(nameof(certificate));
    }

    public static SatCredentials FromBytes(string rfc, byte[] cerBytes, byte[] keyBytes, string password)
    {
        if (cerBytes == null) throw new ArgumentNullException(nameof(cerBytes));
        if (keyBytes == null) throw new ArgumentNullException(nameof(keyBytes));
        if (password == null) throw new ArgumentNullException(nameof(password));

        using var rsa = RSA.Create();
        rsa.ImportEncryptedPkcs8PrivateKey(password.ToCharArray(), keyBytes, out _);
        
#if NET9_0_OR_GREATER
        var cert = X509CertificateLoader.LoadCertificate(cerBytes);
#else
#pragma warning disable SYSLIB0057
        var cert = new X509Certificate2(cerBytes);
#pragma warning restore SYSLIB0057
#endif
        var certWithKey = cert.CopyWithPrivateKey(rsa);
        
        return new SatCredentials(rfc, certWithKey);
    }

    public static SatCredentials FromBase64(string rfc, string cerBase64, string keyBase64, string password)
    {
        if (string.IsNullOrEmpty(cerBase64)) throw new ArgumentNullException(nameof(cerBase64));
        if (string.IsNullOrEmpty(keyBase64)) throw new ArgumentNullException(nameof(keyBase64));

        byte[] cerBytes = Convert.FromBase64String(cerBase64);
        byte[] keyBytes = Convert.FromBase64String(keyBase64);

        return FromBytes(rfc, cerBytes, keyBytes, password);
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Certificate.Dispose();
            }
            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }
}
