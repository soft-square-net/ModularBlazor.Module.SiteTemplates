namespace soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

/// <summary>
/// The public site's main menu: the sections an editor chose, in their order, each with the sub-sections of its dropdown.
/// Two levels, never deeper. No entries: the site has no menu.
/// </summary>
public sealed record SiteMenu
{
    public const int MaxEntries = 12;
    public const int MaxSubEntries = 20;

    public IReadOnlyList<MenuEntry> Entries { get; init; } = [];
}

/// <summary>A section in the menu.</summary>
public sealed record MenuEntry
{
    /// <summary>The section term's slug (or id).</summary>
    public string Term { get; init; } = "";

    /// <summary>The label per language; a language without one shows another language's.</summary>
    public IReadOnlyDictionary<string, string> Title { get; init; } = new Dictionary<string, string>();

    /// <summary>The dropdown; null or empty: a plain link.</summary>
    public IReadOnlyList<MenuSubEntry>? Entries { get; init; }
}

/// <summary>A sub-section in an entry's dropdown.</summary>
public sealed record MenuSubEntry
{
    public string Term { get; init; } = "";
    public IReadOnlyDictionary<string, string> Title { get; init; } = new Dictionary<string, string>();
}
