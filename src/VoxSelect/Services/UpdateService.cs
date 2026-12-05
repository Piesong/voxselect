using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using VoxSelect.Core;

namespace VoxSelect.Services;

/// <summary>
/// Checks the GitHub Releases API. It never downloads or executes an update automatically;
/// the user is sent to the release page after a positive check.
/// </summary>
public sealed class UpdateService : IDisposable
{
    private const int MaxResponseBytes = 256 * 1024;
    private readonly ILogService _log;
    private readonly HttpClient _client;
    private readonly bool _ownsClient;
    private readonly JavaScriptSerializer _serializer = new() { MaxJsonLength = MaxResponseBytes };

    public UpdateService(ILogService log, HttpMessageHandler? handler = null)
    {
        _log = log;
        _ownsClient = handler == null;
        _client = handler == null ? new HttpClient() : new HttpClient(handler, disposeHandler: false);
        _client.Timeout = TimeSpan.FromSeconds(12);
        _client.DefaultRequestHeaders.UserAgent.ParseAdd(
            $"VoxSelect/{Branding.Version} (+{Branding.GitHubUrl})");
        _client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public async Task<UpdateCheckResult> CheckAsync(CancellationToken cancellationToken)
    {
        if (!Branding.IsRepositoryConfigured)
        {
            return UpdateCheckResult.NotConfigured(
                "The update repository has not been configured by the maintainer yet.");
        }

        try
        {
            using var response = await _client
                .GetAsync(Branding.LatestReleaseApiUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                _log.Warn("Update check returned HTTP " + (int)response.StatusCode + ".");
                return UpdateCheckResult.Failed("The release server returned an error. Try again later.");
            }

            var json = await ReadLimitedAsync(response, cancellationToken).ConfigureAwait(false);
            var data = _serializer.Deserialize<Dictionary<string, object>>(json);
            if (data == null)
            {
                return UpdateCheckResult.Failed("The release response was empty.");
            }

            var tag = GetString(data, "tag_name");
            var title = GetString(data, "name");
            var notes = GetString(data, "body");
            var url = GetString(data, "html_url");
            var prerelease = GetBool(data, "prerelease");
            var draft = GetBool(data, "draft");
            if (draft || prerelease || string.IsNullOrWhiteSpace(tag))
            {
                return UpdateCheckResult.UpToDate();
            }

            if (!Uri.TryCreate(url, UriKind.Absolute, out var releaseUri) ||
                releaseUri.Scheme != Uri.UriSchemeHttps ||
                !releaseUri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase) ||
                !releaseUri.AbsolutePath.StartsWith($"/{Branding.GitHubOwner}/{Branding.GitHubRepo}/releases/",
                    StringComparison.OrdinalIgnoreCase))
            {
                _log.Warn("Update response contained an unexpected release URL.");
                return UpdateCheckResult.Failed("The release response was not valid.");
            }

            if (!VersionComparer.IsNewer(Branding.Version, tag))
            {
                return UpdateCheckResult.UpToDate();
            }

            var version = tag.TrimStart('v', 'V');
            return UpdateCheckResult.Available(new UpdateInfo
            {
                Version = version,
                TagName = tag,
                Title = string.IsNullOrWhiteSpace(title) ? tag : title,
                Notes = Truncate(notes, 4000),
                ReleaseUrl = releaseUri.AbsoluteUri,
                PublishedAt = DateTimeOffset.TryParse(GetString(data, "published_at"), out var published)
                    ? published
                    : null
            });
        }
        catch (OperationCanceledException)
        {
            return UpdateCheckResult.Failed("The update check timed out.");
        }
        catch (Exception ex)
        {
            _log.Warn("Update check failed.", ex);
            return UpdateCheckResult.Failed("Could not reach the release server.");
        }
    }

    private static async Task<string> ReadLimitedAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
        using var memory = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var read = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
            if (read == 0)
            {
                break;
            }

            if (memory.Length + read > MaxResponseBytes)
            {
                throw new InvalidDataException("Release response was too large.");
            }

            memory.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(memory.ToArray());
    }

    private static string GetString(IReadOnlyDictionary<string, object> data, string key) =>
        data.TryGetValue(key, out var value) ? value as string ?? string.Empty : string.Empty;

    private static bool GetBool(IReadOnlyDictionary<string, object> data, string key) =>
        data.TryGetValue(key, out var value) && value is bool boolean && boolean;

    private static string Truncate(string value, int max) =>
        string.IsNullOrEmpty(value) || value.Length <= max ? value : value.Substring(0, max) + "…";

    public void Dispose()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }
    }
}
