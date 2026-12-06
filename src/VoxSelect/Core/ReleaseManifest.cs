using System;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace VoxSelect.Core;

public sealed class ReleaseManifest
{
    public string Version { get; set; } = string.Empty;
    public string Channel { get; set; } = "stable";
    public string PublishedAt { get; set; } = string.Empty;
    public Dictionary<string, string> Assets { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public static class ReleaseManifestVerifier
{
    /// <summary>
    /// Verifies a detached RSA-SHA256 signature over the exact manifest bytes.
    /// The public key is embedded in Branding.UpdateManifestPublicKeyXml.
    /// </summary>
    public static bool Verify(byte[] manifestBytes, byte[] signature, string publicKeyXml)
    {
        if (manifestBytes == null || manifestBytes.Length == 0 ||
            signature == null || signature.Length == 0 ||
            string.IsNullOrWhiteSpace(publicKeyXml))
        {
            return false;
        }

        try
        {
            using var rsa = new RSACryptoServiceProvider();
            rsa.PersistKeyInCsp = false;
            rsa.FromXmlString(publicKeyXml);
            return rsa.VerifyData(manifestBytes, CryptoConfig.MapNameToOID("SHA256"), signature);
        }
        catch (CryptographicException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
