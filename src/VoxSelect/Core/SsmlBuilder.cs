using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Text;

namespace VoxSelect.Core;

/// <summary>
/// Builds escaped SAPI SSML. Text is never concatenated into XML without escaping.
/// </summary>
public static class SsmlBuilder
{
    public const int MaxTextLength = 120000;
    private const int ChunkSize = 4000;

    public static string Sanitize(string? input, int maxLength = MaxTextLength)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var source = input!;
        var limit = Math.Max(1, Math.Min(maxLength, MaxTextLength));
        var builder = new StringBuilder(Math.Min(source.Length, limit));
        for (var i = 0; i < source.Length && builder.Length < limit; i++)
        {
            var c = source[i];
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < source.Length && char.IsLowSurrogate(source[i + 1]))
                {
                    if (builder.Length + 2 <= limit)
                    {
                        builder.Append(c);
                        builder.Append(source[++i]);
                    }
                }
                continue;
            }

            if (char.IsLowSurrogate(c))
            {
                continue;
            }

            if (c == '\r')
            {
                continue;
            }

            if (c == '\n' || c == '\t' || (c >= 0x20 && c != 0xFFFE && c != 0xFFFF))
            {
                builder.Append(c);
            }
        }

        return builder.ToString().Trim();
    }

    public static string Build(string? text, string? cultureName, int pitch)
    {
        var language = NormalizeCulture(cultureName);
        var sb = new StringBuilder();
        sb.Append("<speak version=\"1.0\" xmlns=\"http://www.w3.org/2001/10/synthesis\" xml:lang=\"")
            .Append(language)
            .Append("\">");
        sb.Append(BuildMarkup(text, pitch));
        sb.Append("</speak>");
        return sb.ToString();
    }

    /// <summary>
    /// Returns an SSML fragment for PromptBuilder.AppendSsmlMarkup. The fragment deliberately
    /// omits the outer speak element because PromptBuilder supplies that wrapper.
    /// </summary>
    public static string BuildMarkup(string? text, int pitch)
    {
        var safeText = Sanitize(text);
        var escaped = SecurityElement.Escape(safeText) ?? string.Empty;
        if (pitch == 0)
        {
            return escaped;
        }

        // SAPI honors prosody pitch percentages; its legacy <pitch> element is ignored.
        var clamped = Math.Max(-10, Math.Min(10, pitch));
        var percent = clamped * 5;
        return "<prosody pitch=\"" +
               (percent > 0 ? "+" : string.Empty) +
               percent.ToString(CultureInfo.InvariantCulture) +
               "%\">" + escaped + "</prosody>";
    }

    /// <summary>
    /// Splits long text at whitespace so each synthesis prompt stays small and cancellation is responsive.
    /// </summary>
    public static IReadOnlyList<string> ChunkText(string? text)
    {
        var safeText = Sanitize(text);
        if (safeText.Length == 0)
        {
            return Array.Empty<string>();
        }

        var chunks = new List<string>();
        var current = new StringBuilder();
        var words = safeText.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        foreach (var word in words)
        {
            if (word.Length > ChunkSize)
            {
                if (current.Length > 0)
                {
                    chunks.Add(current.ToString());
                    current.Clear();
                }

                for (var offset = 0; offset < word.Length; offset += ChunkSize)
                {
                    var length = Math.Min(ChunkSize, word.Length - offset);
                    chunks.Add(word.Substring(offset, length));
                }
                continue;
            }

            if (current.Length > 0 && current.Length + 1 + word.Length > ChunkSize)
            {
                chunks.Add(current.ToString());
                current.Clear();
            }

            if (current.Length > 0)
            {
                current.Append(' ');
            }
            current.Append(word);
        }

        if (current.Length > 0)
        {
            chunks.Add(current.ToString());
        }

        return chunks;
    }

    public static IReadOnlyList<string> BuildChunks(string? text, string? cultureName, int pitch) =>
        ChunkText(text).Select(chunk => Build(chunk, cultureName, pitch)).ToArray();

    public static string NormalizeCulture(string? cultureName)
    {
        if (string.IsNullOrWhiteSpace(cultureName) || cultureName!.Length > 35)
        {
            return "en-US";
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(cultureName);
            return string.IsNullOrWhiteSpace(culture.Name) ? "en-US" : culture.Name;
        }
        catch (CultureNotFoundException)
        {
            return "en-US";
        }
    }

}
