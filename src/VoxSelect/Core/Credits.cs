using System;
using System.Collections.Generic;

namespace VoxSelect.Core;

public sealed class CreditEntry
{
    public CreditEntry(string name, string roleKey, string? url = null)
    {
        Name = name;
        RoleKey = roleKey;
        Url = url;
    }

    public string Name { get; }
    public string RoleKey { get; }
    public string? Url { get; }
}

/// <summary>
/// Static acknowledgements shown on the Credits page. Edit this file and the
/// CONTRIBUTORS.md / SPONSORS.md files together when adding names.
/// </summary>
public static class Credits
{
    public static readonly IReadOnlyList<CreditEntry> Contributors = new[]
    {
        new CreditEntry("Piesong", "L.Credits.Role.Maintainer", "https://github.com/Piesong"),
        new CreditEntry("VoxSelect contributors", "L.Credits.Role.Contributors",
            "https://github.com/Piesong/voxselect/graphs/contributors"),
        new CreditEntry("Open-source community", "L.Credits.Role.Community")
    };

    public static readonly IReadOnlyList<CreditEntry> Sponsors = Array.Empty<CreditEntry>();
}
