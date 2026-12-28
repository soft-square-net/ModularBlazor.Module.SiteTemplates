using System.Text.RegularExpressions;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

/// <summary>The page kinds a template can be made for (a closed list).</summary>
public static class PageKinds
{
    public const string Home = "home", Section = "section", Tag = "tag", Author = "author", Kind = "kind";

    /// <summary>A post that has no design of its own: its main region is the article.</summary>
    public const string Post = "post";

    public static IReadOnlyList<string> All { get; } = [Home, Section, Tag, Author, Kind, Post];

    /// <summary>The Widgets module's areas a template of this kind may place (its contract with Module.Site).</summary>
    public static IReadOnlyList<string> WidgetAreasOf(string kind) => kind switch
    {
        Home => ["home.after-list", "home.sidebar"],
        Section => ["section.sidebar"],
        Tag => ["tag.sidebar"],
        Post => ["post.sidebar", "post.after-body"],
        _ => []
    };

    /// <summary>
    /// Where a list on a page of this kind may take its posts. The page's own posts are only for a page about something: on
    /// the home page they are the latest ones, and a post has none.
    /// </summary>
    public static IReadOnlyList<string> SourcesOf(string kind) =>
        kind is Home or Post ? [.. SourceKinds.All.Where(s => s != SourceKinds.Page)] : SourceKinds.All;
}

public static class RegionTypes
{
    /// <summary>The page's own list, with paging (on a post page, the article): exactly one in a template.</summary>
    public const string Main = "main";

    /// <summary>A fixed list of posts from a <see cref="RegionSource"/>.</summary>
    public const string Posts = "posts";

    /// <summary>One of the Widgets module's areas.</summary>
    public const string Widgets = "widgets";

    /// <summary>A heading and plain text.</summary>
    public const string Text = "text";

    public static IReadOnlyList<string> All { get; } = [Main, Posts, Widgets, Text];
}

public static class SourceKinds
{
    public const string Latest = "latest", Term = "term", Kind = "kind", Concept = "concept";

    /// <summary>The posts of the page itself: of the section, topic, author or post kind it is about.</summary>
    public const string Page = "page";

    public static IReadOnlyList<string> All { get; } = [Latest, Term, Kind, Concept, Page];
}

/// <summary>How a list's posts are laid out. Module.Site draws these itself, from each post's title, summary, picture and date.</summary>
public static class ListBlocks
{
    /// <summary>One large story: picture, headline and summary.</summary>
    public const string Lead = "lead";

    /// <summary>Headlines with their summaries, one under the other.</summary>
    public const string List = "list";

    /// <summary>A story with its picture, then headlines.</summary>
    public const string Digest = "digest";

    /// <summary>A grid of equal picture cards.</summary>
    public const string Cards = "cards";

    /// <summary>A wide picture beside its story and further headlines.</summary>
    public const string Feature = "feature";

    /// <summary>Cards in one line that scrolls sideways.</summary>
    public const string Carousel = "carousel";

    /// <summary>The same on a dark band across the page.</summary>
    public const string Reel = "reel";

    public static IReadOnlyList<string> All { get; } = [Lead, List, Digest, Cards, Feature, Carousel, Reel];
}

/// <summary>Where a <c>posts</c> region takes its posts: all of them, a section term, a post kind, a concept or the page's own.</summary>
public sealed record RegionSource
{
    public string Kind { get; init; } = "";

    /// <summary>The term's or concept's id (or slug), or the post kind's key; null for <c>latest</c> and <c>page</c>.</summary>
    public string? Value { get; init; }
}

/// <summary>One region of a row. Which properties it takes depends on its <see cref="Type"/>.</summary>
public sealed record Region
{
    public string Id { get; init; } = "";
    public string Type { get; init; } = "";

    /// <summary>Width in twelfths of the row (a phone stacks the regions).</summary>
    public int Width { get; init; } = 12;

    /// <summary><c>main</c>, <c>posts</c>: the list view (null: the site's own).</summary>
    public string? Display { get; init; }

    /// <summary><c>main</c>, <c>posts</c>: one of <see cref="ListBlocks"/>; null: a plain list of the view.</summary>
    public string? Block { get; init; }

    /// <summary><c>main</c>: items per page. <c>posts</c>: how many posts.</summary>
    public int? Limit { get; init; }

    /// <summary><c>posts</c>.</summary>
    public RegionSource? Source { get; init; }

    /// <summary><c>widgets</c>.</summary>
    public string? Area { get; init; }

    /// <summary><c>posts</c>, <c>text</c>: a heading per language.</summary>
    public IReadOnlyDictionary<string, string>? Title { get; init; }

    /// <summary><c>text</c>: plain text per language.</summary>
    public IReadOnlyDictionary<string, string>? Text { get; init; }
}

public sealed record TemplateRow
{
    public IReadOnlyList<Region> Regions { get; init; } = [];
}

public sealed record PageTemplate
{
    public IReadOnlyList<TemplateRow> Rows { get; init; } = [];
}

/// <summary>
/// A tenant's site templates: at most one per page kind. A kind without one keeps the site's built-in page. One
/// document, saved as a whole and versioned. Plain data with its own validation; it never holds HTML, CSS or script.
/// </summary>
public sealed partial record SiteTemplateSet
{
    public const int MaxSections = 40;
    public const int MaxRows = 12;
    public const int MaxRegionsPerRow = 4;
    public const int MaxRegionsPerTemplate = 12;
    public const int RowWidth = 12;
    public const int MaxPosts = 20;
    public const int MaxPageSize = 100;
    public const int MaxLanguages = 12;
    public const int IdMaxLength = 40;
    public const int DisplayMaxLength = 64;
    public const int SourceMaxLength = 100;
    public const int TitleMaxLength = 100;
    public const int TextMaxLength = 1000;

    public IReadOnlyDictionary<string, PageTemplate> Templates { get; init; } = new Dictionary<string, PageTemplate>();

    /// <summary>
    /// The sections with a template of their own, by the term's slug; every other section has the
    /// <see cref="PageKinds.Section"/> template of <see cref="Templates"/>, the default.
    /// </summary>
    public IReadOnlyDictionary<string, PageTemplate> Sections { get; init; } = new Dictionary<string, PageTemplate>();

    /// <summary>The main menu; null: none was made, the site shows its home page's sections.</summary>
    public SiteMenu? Menu { get; init; }

    [GeneratedRegex("^[a-z][a-z0-9]*(?:-[a-z0-9]+)*$")]
    private static partial Regex KeyPattern();

    [GeneratedRegex("^[a-z]{2,3}(?:-[A-Za-z0-9]{2,8})*$")]
    private static partial Regex LanguagePattern();

    /// <summary>What is wrong with the templates, one message each; empty when they can be saved.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();
        foreach (var (kind, template) in Templates)
        {
            if (!PageKinds.All.Contains(kind))
                problems.Add($"'{kind}' is not a page kind ({string.Join(", ", PageKinds.All)}).");
            else
                Check(problems, kind, kind, template);
        }
        if (Sections.Count > MaxSections) problems.Add($"at most {MaxSections} sections have a template of their own.");
        foreach (var (term, template) in Sections)
        {
            if (!IsAddressPart(term)) problems.Add($"name the section of a template, at most {SourceMaxLength} characters.");
            else Check(problems, $"{PageKinds.Section} '{term}'", PageKinds.Section, template);
        }
        if (Menu is not null) CheckMenu(problems, Menu);
        return problems;
    }

    private static void CheckMenu(List<string> problems, SiteMenu menu)
    {
        void Add(string message) => problems.Add($"menu: {message}");

        if (menu.Entries is not { } entries) { Add("send its entries."); return; }
        if (entries.Count > SiteMenu.MaxEntries) Add($"at most {SiteMenu.MaxEntries} sections.");
        var terms = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries)
        {
            if (entry is null) { Add("an entry is empty."); continue; }
            CheckEntry(entry.Term, entry.Title);
            if (entry.Entries is { Count: > SiteMenu.MaxSubEntries }) Add($"'{entry.Term}': at most {SiteMenu.MaxSubEntries} sub-sections.");
            foreach (var sub in entry.Entries ?? [])
            {
                if (sub is null) { Add("an entry is empty."); continue; }
                CheckEntry(sub.Term, sub.Title);
            }
        }

        void CheckEntry(string? term, IReadOnlyDictionary<string, string>? title)
        {
            if (!IsAddressPart(term)) { Add($"name the section, at most {SourceMaxLength} characters."); return; }
            if (!terms.Add(term!)) Add($"'{term}' is in the menu twice.");
            if (title is not { Count: > 0 }) Add($"'{term}': write its title.");
            else CheckWords(Add, $"'{term}'", "title", title, TitleMaxLength);
        }
    }

    private static void Check(List<string> problems, string page, string kind, PageTemplate? template)
    {
        void Add(string message) => problems.Add($"{page}: {message}");

        if (template?.Rows is not { Count: > 0 } rows) { Add("a template needs rows."); return; }
        if (rows.Count > MaxRows) Add($"at most {MaxRows} rows.");
        var ids = new HashSet<string>(StringComparer.Ordinal);
        var areas = new HashSet<string>(StringComparer.Ordinal);
        int total = 0, mains = 0;
        foreach (var row in rows)
        {
            if (row?.Regions is not { Count: > 0 } regions) { Add("a row needs a region."); continue; }
            if (regions.Count > MaxRegionsPerRow) Add($"a row holds at most {MaxRegionsPerRow} regions.");
            if (regions.Sum(r => (long)(r?.Width ?? 0)) > RowWidth) Add($"the widths of a row add up to at most {RowWidth}.");
            foreach (var region in regions)
            {
                if (region is null) { Add("a region is empty."); continue; }
                total++;
                if (region.Id is not { Length: > 0 and <= IdMaxLength } || !KeyPattern().IsMatch(region.Id))
                    Add($"a region id is lowercase words joined by '-', at most {IdMaxLength} characters.");
                else if (!ids.Add(region.Id)) Add($"the id '{region.Id}' is used twice.");
                if (region.Type == RegionTypes.Main) mains++;
                CheckRegion(Add, kind, region, areas);
            }
        }
        if (total > MaxRegionsPerTemplate) Add($"at most {MaxRegionsPerTemplate} regions.");
        if (mains != 1) Add("a template has exactly one main region.");
    }

    private static void CheckRegion(Action<string> add, string kind, Region region, HashSet<string> areas)
    {
        var name = $"region '{region.Id}'";
        if (region.Width is < 1 or > RowWidth) add($"{name}: the width is 1 to {RowWidth}.");
        if (!RegionTypes.All.Contains(region.Type)) { add($"{name}: '{region.Type}' is not a region type."); return; }
        var list = region.Type is RegionTypes.Main or RegionTypes.Posts;

        if (region.Display is { } display && (!list || display.Length > DisplayMaxLength || !KeyPattern().IsMatch(display)))
            add($"{name}: only a list takes a view, a key of lowercase words joined by '-'.");

        if (region.Block is { } block && (!list || !ListBlocks.All.Contains(block)))
            add(list ? $"{name}: the layout is one of {string.Join(", ", ListBlocks.All)}." : $"{name}: only a list takes a layout.");

        if (kind == PageKinds.Post && region.Type == RegionTypes.Main && (region.Display is not null || region.Limit is not null))
            add($"{name}: the article takes no view or number of posts.");
        if (kind == PageKinds.Post && region.Type == RegionTypes.Main && region.Block is not null)
            add($"{name}: the article takes no layout.");

        var max = region.Type == RegionTypes.Main ? MaxPageSize : MaxPosts;
        if (region.Limit is { } limit && (!list || limit < 1 || limit > max))
            add(list ? $"{name}: the number of posts is 1 to {max}." : $"{name}: only a list takes a number of posts.");

        if (region.Type == RegionTypes.Posts) CheckSource(add, kind, name, region.Source);
        else if (region.Source is not null) add($"{name}: only a posts region takes a source.");

        if (region.Type == RegionTypes.Widgets)
        {
            if (PageKinds.WidgetAreasOf(kind).Count == 0)
                add($"{name}: this page has no widget areas.");
            else if (region.Area is null || !PageKinds.WidgetAreasOf(kind).Contains(region.Area))
                add($"{name}: the area is one of {string.Join(", ", PageKinds.WidgetAreasOf(kind))}.");
            else if (!areas.Add(region.Area)) add($"{name}: the area '{region.Area}' is placed twice.");
        }
        else if (region.Area is not null) add($"{name}: only a widgets region takes an area.");

        if (region.Title is not null && region.Type is not (RegionTypes.Posts or RegionTypes.Text))
            add($"{name}: only posts and text regions take a title.");
        else CheckWords(add, name, "title", region.Title, TitleMaxLength);

        if (region.Type != RegionTypes.Text)
        {
            if (region.Text is not null) add($"{name}: only a text region takes text.");
        }
        else if (region.Text is not { Count: > 0 }) add($"{name}: write its text.");
        else CheckWords(add, name, "text", region.Text, TextMaxLength);
    }

    private static void CheckSource(Action<string> add, string kind, string name, RegionSource? source)
    {
        if (source is null || !PageKinds.SourcesOf(kind).Contains(source.Kind))
            add($"{name}: choose a source ({string.Join(", ", PageKinds.SourcesOf(kind))}).");
        else if (source.Kind is SourceKinds.Latest or SourceKinds.Page)
        {
            if (source.Value is not null) add($"{name}: the {(source.Kind == SourceKinds.Latest ? "latest" : "page's own")} posts take no value.");
        }
        // The value goes into an address Module.Site asks Content for.
        else if (!IsAddressPart(source.Value))
            add($"{name}: name the {source.Kind}, at most {SourceMaxLength} characters.");
    }

    private static bool IsAddressPart(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= SourceMaxLength && value is not ("." or "..")
        && !value.Any(c => char.IsControl(c) || c is '/' or '\\' or '?' or '#' or '%');

    private static void CheckWords(Action<string> add, string name, string what, IReadOnlyDictionary<string, string>? words, int max)
    {
        if (words is null) return;
        if (words.Count > MaxLanguages) add($"{name}: at most {MaxLanguages} languages.");
        foreach (var (language, value) in words)
        {
            if (!LanguagePattern().IsMatch(language)) add($"{name}: '{language}' is not a language code.");
            if (string.IsNullOrWhiteSpace(value) || value.Length > max) add($"{name}: the {what} is 1 to {max} characters.");
            else if (value.Contains('<') || value.Contains('>')) add($"{name}: the {what} is plain text, without < or >.");
        }
    }
}
