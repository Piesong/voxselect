using System;

namespace VoxSelect.Core;

/// <summary>
/// Single place for product identity and outbound links. Personalize these values before publishing.
/// </summary>
public static class Branding
{
    public const string ProductName = "VoxSelect";
    public const string Tagline = "Select. Press. Listen.";

    /// <summary>Derived from the assembly version so the csproj remains the single source of truth.</summary>
    public static string Version { get; } = ReadVersion();

    // PERSONALIZE BEFORE PUBLISHING: your GitHub account and repository.
    public const string GitHubOwner = "Piesong";
    public const string GitHubRepo = "voxselect";

    // PERSONALIZE BEFORE PUBLISHING: your real sponsorship page (GitHub Sponsors, Ko-fi, etc.).
    public const string DonateUrl = "https://ko-fi.com/piesong";

    // Optional RSA public key XML for update-manifest.sig verification.
    // Generate a key pair with scripts\generate-update-key.ps1 and paste the public key here.
    // Leave empty to disable detached-manifest verification.
    public const string UpdateManifestPublicKeyXml = "";

    public const string LicenseName = "MIT";

    public static string GitHubUrl => $"https://github.com/{GitHubOwner}/{GitHubRepo}";
    public static string IssuesUrl => GitHubUrl + "/issues";
    public static string ReleasesUrl => GitHubUrl + "/releases";
    public static string LatestReleaseApiUrl => $"https://api.github.com/repos/{GitHubOwner}/{GitHubRepo}/releases/latest";
    public static string PrivacyUrl => GitHubUrl + "/blob/main/docs/PRIVACY.md";
    public static string SecurityUrl => GitHubUrl + "/blob/main/SECURITY.md";

    public static bool IsRepositoryConfigured =>
        !string.IsNullOrWhiteSpace(GitHubOwner) &&
        GitHubOwner.IndexOf("YOUR_", StringComparison.OrdinalIgnoreCase) < 0 &&
        !string.IsNullOrWhiteSpace(GitHubRepo);

    public static bool IsDonationConfigured =>
        Uri.TryCreate(DonateUrl, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        DonateUrl.IndexOf("YOUR_", StringComparison.OrdinalIgnoreCase) < 0;

    public static string VersionLabel => "v" + Version;

    private static string ReadVersion()
    {
        var version = typeof(Branding).Assembly.GetName().Version;
        return version == null
            ? "1.0.0"
            : $"{version.Major}.{version.Minor}.{version.Build}";
    }
}
