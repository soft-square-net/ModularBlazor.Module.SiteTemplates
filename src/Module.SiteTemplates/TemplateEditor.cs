using soft.square.net.WebApi.Modules.SiteTemplates.Client;

namespace soft.square.net.Module.SiteTemplates;

/// <summary>The closed lists the server validates against (a test keeps them equal to Core's).</summary>
public static class EditorLists
{
    public const string Home = "home", Section = "section", Tag = "tag", Author = "author", PostType = "kind", Post = "post";
    public const string Main = "main", Posts = "posts", Widgets = "widgets", Text = "text";
    public const string Latest = "latest", Term = "term", Kind = "kind", Concept = "concept", Page = "page";
    public static readonly IReadOnlyList<string> Kinds = [Home, Section, Tag, Author, PostType, Post];
    public static readonly IReadOnlyList<string> Types = [Main, Posts, Widgets, Text];
    public static readonly IReadOnlyList<string> Sources = [Latest, Term, Kind, Concept, Page];
    public static readonly IReadOnlyList<string> Views = ["card", "teaser", "list-item"];
    public static readonly IReadOnlyList<string> Blocks = ["lead", "list", "digest", "cards", "feature", "carousel", "reel"];
    public const int MaxSections = 40, MaxRows = 12, MaxRegionsPerRow = 4, MaxRegions = 12, MaxPosts = 20, MaxPageSize = 100;

    /// <summary>
    /// The editor's key of a section's own template ("section:sport"). Everything below takes it as it takes a page kind:
    /// such a page has the rules of <see cref="Section"/>.
    /// </summary>
    public static string PageOf(string section) => $"{Section}:{section}";

    /// <summary>The section a template is for alone; null for a page kind's.</summary>
    public static string? SectionOf(string page) => page.StartsWith(Section + ":", StringComparison.Ordinal) ? page[(Section.Length + 1)..] : null;

    public static string KindOf(string page) => SectionOf(page) is null ? page : Section;

    public static IReadOnlyList<string> AreasOf(string kind) => KindOf(kind) switch
    {
        Home => ["home.sidebar", "home.after-list"],
        Section => ["section.sidebar"],
        Tag => ["tag.sidebar"],
        Post => ["post.sidebar", "post.after-body"],
        _ => []
    };

    /// <summary>Where a list on a page of this kind can take its posts: a home page and a post have none of their own.</summary>
    public static IReadOnlyList<string> SourcesOf(string kind) => kind is Home or Post ? [.. Sources.Where(s => s != Page)] : Sources;

    /// <summary>What a page of this kind is about, as a source of posts; null for the home page and a post.</summary>
    public static string? SubjectOf(string kind) => KindOf(kind) switch
    {
        Section => Term, Tag => Concept, Author => Author, PostType => Kind, _ => null
    };

    /// <summary>
    /// Where the preview reads a list's posts: those of the page itself are its subject's, the one chosen for the preview
    /// (null until there is one, and then nothing is read).
    /// </summary>
    public static (string Source, string? Value) PreviewSource(string kind, RegionModel region, string? subject) =>
        region.Type != Main && region.Source != Page ? (region.Source, region.Value)
        : SubjectOf(kind) is { } own ? (own, subject) : (Latest, null);

    /// <summary>A source that needs no choice of what exactly.</summary>
    public static bool IsWhole(string source) => source is Latest or Page;

    /// <summary>The blocks a page of this kind can hold.</summary>
    public static IReadOnlyList<string> TypesOf(string kind) =>
        AreasOf(kind).Count > 0 ? Types : [.. Types.Where(t => t != Widgets)];
}

/// <summary>One region as the editor shows it: flat fields for Arabic and English; other languages ride along untouched.</summary>
public sealed class RegionModel
{
    public string Id { get; set; } = "";
    public string Type { get; set; } = EditorLists.Posts;
    public int Width { get; set; } = 12;
    public string? Display { get; set; }
    /// <summary>One of <see cref="EditorLists.Blocks"/>; null or empty: a plain list of the view.</summary>
    public string? Block { get; set; }
    public int? Limit { get; set; }
    public string Source { get; set; } = EditorLists.Latest;
    public string? Value { get; set; }
    public string? Area { get; set; }
    public string? TitleAr { get; set; }
    public string? TitleEn { get; set; }
    public string? TextAr { get; set; }
    public string? TextEn { get; set; }

    internal Dictionary<string, string> OtherTitles { get; set; } = [];
    internal Dictionary<string, string> OtherTexts { get; set; } = [];

    public bool IsList => Type is EditorLists.Main or EditorLists.Posts;
    public bool HasTitle => Type is EditorLists.Posts or EditorLists.Text;
}

public sealed class RowModel
{
    public List<RegionModel> Regions { get; } = [];

    /// <summary>The twelfths no region uses yet.</summary>
    public int Free => Math.Max(0, 12 - Regions.Sum(r => r.Width));
}

/// <summary>A region of the preview and, for a list, the titles it would show.</summary>
public sealed record PreviewCell(RegionModel Region, IReadOnlyList<PreviewPost> Posts, bool Hidden = false);

/// <param name="Picture">Whether it has a picture: a block that opens with a large story prefers one.</param>
public sealed record PreviewPost(string Id, string Title, bool Picture = false);

/// <summary>
/// The templates editor's state, with no Blazor in it: load the templates, change the rows and regions of a page kind, then
/// build the save request. The server judges what is valid and its messages are shown as they are.
/// </summary>
public sealed class TemplateEditor
{
    private static readonly string[] Own = ["ar", "en"];

    public int Version { get; private set; }

    /// <summary>The rows of each template: by page kind, and by <see cref="EditorLists.PageOf"/> for a section's own.</summary>
    public Dictionary<string, List<RowModel>> Pages { get; } = [];

    public bool Has(string kind) => Pages.ContainsKey(kind);

    /// <summary>The sections with a template of their own, in order.</summary>
    public IReadOnlyList<string> Sections => [.. Pages.Keys.Select(EditorLists.SectionOf).OfType<string>().Order(StringComparer.Ordinal)];

    /// <summary>Gives a section a template of its own that starts as a copy of the default one.</summary>
    public void Customize(string section) =>
        Pages[EditorLists.PageOf(section)] = ToRows(new PageTemplate { Rows = ToTemplate(EditorLists.Section, Pages[EditorLists.Section]).Rows });

    public void Load(TemplatesDto dto)
    {
        Version = dto.Version;
        Pages.Clear();
        foreach (var (kind, template) in dto.Templates) Pages[kind] = ToRows(template);
        foreach (var (section, template) in dto.Sections ?? new Dictionary<string, PageTemplate>()) Pages[EditorLists.PageOf(section)] = ToRows(template);
    }

    private static List<RowModel> ToRows(PageTemplate template)
    {
        var rows = new List<RowModel>();
        foreach (var row in template.Rows ?? [])
        {
            var model = new RowModel();
            model.Regions.AddRange((row.Regions ?? []).Select(ToModel));
            rows.Add(model);
        }
        return rows;
    }

    /// <summary>A first template: the page's list alone, or beside its sidebar.</summary>
    public void Start(string kind, bool sidebar)
    {
        Pages[kind] = [];
        var row = AddRow(kind);
        Add(kind, row, EditorLists.Main).Width = sidebar ? 8 : 12;
        if (sidebar && EditorLists.AreasOf(kind).Count > 0) Add(kind, row, EditorLists.Widgets);
    }

    public void RemoveTemplate(string kind) => Pages.Remove(kind);

    public RowModel AddRow(string kind)
    {
        var row = new RowModel();
        Pages[kind].Add(row);
        return row;
    }

    public void RemoveRow(string kind, RowModel row) => Pages[kind].Remove(row);

    public void MoveRow(string kind, RowModel row, int by) => Move(Pages[kind], row, by);

    public static void MoveRegion(RowModel row, RegionModel region, int by) => Move(row.Regions, region, by);

    public int Count(string kind) => Pages.TryGetValue(kind, out var rows) ? rows.Sum(r => r.Regions.Count) : 0;

    public bool CanAdd(string kind, RowModel row) => row.Regions.Count < EditorLists.MaxRegionsPerRow && Count(kind) < EditorLists.MaxRegions;

    /// <summary>A new region takes the free width of its row; in a full row it takes a third from the widest.</summary>
    public RegionModel Add(string kind, RowModel row, string type)
    {
        var free = row.Free;
        if (free == 0 && row.Regions.Count > 0)
        {
            var widest = row.Regions.MaxBy(r => r.Width)!;
            free = Math.Max(1, widest.Width / 3);
            widest.Width -= free;
        }
        var region = new RegionModel
        {
            Id = NewId(kind, type),
            Type = type,
            Width = free == 0 ? 12 : free,
            Limit = type == EditorLists.Posts ? 6 : null,
            Area = type == EditorLists.Widgets ? FreeArea(kind) : null
        };
        row.Regions.Add(region);
        return region;
    }

    /// <summary>A free id like "posts-2", unique in the page kind's template.</summary>
    public string NewId(string kind, string type)
    {
        var taken = Pages[kind].SelectMany(r => r.Regions).Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        for (var n = 1; ; n++)
            if (!taken.Contains($"{type}-{n}")) return $"{type}-{n}";
    }

    private string FreeArea(string kind)
    {
        var used = Pages[kind].SelectMany(r => r.Regions).Select(r => r.Area).ToHashSet();
        var areas = EditorLists.AreasOf(kind);
        return areas.FirstOrDefault(a => !used.Contains(a)) ?? areas.FirstOrDefault() ?? "";
    }

    /// <summary>
    /// The page kind's rows with the posts each list would show, as the site does it: a post shows once, in a row the block
    /// that opens with a large story picks first and prefers one with a picture, and a list with no posts left is marked as
    /// hidden. <paramref name="postsOf"/> gives the posts a region asks from, null when they were not read.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<PreviewCell>> Preview(string kind, Func<RegionModel, IReadOnlyList<PreviewPost>?> postsOf)
    {
        var shown = new HashSet<string>(StringComparer.Ordinal);
        var rows = new List<IReadOnlyList<PreviewCell>>();
        var pages = Pages.GetValueOrDefault(kind) ?? [];
        var pageSize = pages.SelectMany(r => r.Regions).FirstOrDefault(r => r.Type == EditorLists.Main)?.Limit ?? DefaultPageSize;
        foreach (var row in pages)
        {
            var cells = new Dictionary<RegionModel, PreviewCell>();
            foreach (var region in row.Regions.OrderBy(r => r.Block switch { "lead" => 0, "feature" or "digest" => 1, _ => 2 }))
            {
                IReadOnlyList<PreviewPost> posts = [];
                var hidden = false;
                if (region.IsList && !(kind == EditorLists.Post && region.Type == EditorLists.Main) && postsOf(region) is { } all)
                {
                    // The main list is its first page less what was shown above it; a posts region skips and goes on.
                    posts = region.Type == EditorLists.Main
                        ? [.. all.Take(pageSize).Where(p => !shown.Contains(p.Id))]
                        : Pick(region, region.Source == EditorLists.Page ? [.. all.Take(pageSize)] : all, shown);
                    shown.UnionWith(posts.Select(p => p.Id));
                    hidden = posts.Count == 0;
                }
                cells[region] = new(region, posts, hidden);
            }
            if (cells.Count > 0) rows.Add([.. row.Regions.Select(r => cells[r])]);
        }
        return rows;
    }

    /// <summary>The site's own numbers: its page size unless configured, and how far a block looks for a picture.</summary>
    private const int DefaultPageSize = 20, PictureReach = 12;

    private static IReadOnlyList<PreviewPost> Pick(RegionModel region, IReadOnlyList<PreviewPost> all, HashSet<string> shown)
    {
        var limit = region.Limit ?? 6;
        var fresh = all.Where(p => !shown.Contains(p.Id));
        // A section's block that would stand half empty shows again what the page had already.
        if (!string.IsNullOrEmpty(region.Block) && !EditorLists.IsWhole(region.Source)) fresh = fresh.Concat(all.Where(p => shown.Contains(p.Id)));
        if (region.Block is not ("lead" or "digest" or "feature")) return [.. fresh.Take(limit)];
        var near = fresh.Take(limit + PictureReach).ToList();
        if (near.FindIndex(p => p.Picture) is > 0 and var i)
        {
            var first = near[i];
            near.RemoveAt(i);
            near.Insert(0, first);
        }
        return [.. near.Take(limit)];
    }

    public TemplatesSave ToSave(string? comment) => new()
    {
        Version = Version,
        Comment = string.IsNullOrWhiteSpace(comment) ? null : comment.Trim(),
        Templates = Pages.Where(p => EditorLists.SectionOf(p.Key) is null).ToDictionary(p => p.Key, p => ToTemplate(p.Key, p.Value)),
        Sections = Sections.ToDictionary(s => s, s => ToTemplate(EditorLists.Section, Pages[EditorLists.PageOf(s)]))
    };

    private static PageTemplate ToTemplate(string kind, List<RowModel> rows) => new()
    {
        Rows = rows.Where(r => r.Regions.Count > 0)
            .Select(r => new TemplateRow { Regions = r.Regions.Select(m => ToRegion(kind, m)).ToList() }).ToList()
    };

    private static void Move<T>(List<T> list, T item, int by)
    {
        var from = list.IndexOf(item);
        var to = from + by;
        if (from < 0 || to < 0 || to >= list.Count) return;
        list.RemoveAt(from);
        list.Insert(to, item);
    }

    private static RegionModel ToModel(Region r)
    {
        IDictionary<string, string> title = r.Title ?? new Dictionary<string, string>();
        IDictionary<string, string> text = r.Text ?? new Dictionary<string, string>();
        return new RegionModel
        {
            Id = r.Id ?? "", Type = r.Type ?? EditorLists.Posts, Width = r.Width ?? 12, Display = r.Display, Block = r.Block, Limit = r.Limit,
            Source = r.Source?.Kind ?? EditorLists.Latest, Value = r.Source?.Value, Area = r.Area,
            TitleAr = title.TryGetValue("ar", out var a) ? a : null, TitleEn = title.TryGetValue("en", out var e) ? e : null,
            TextAr = text.TryGetValue("ar", out var ta) ? ta : null, TextEn = text.TryGetValue("en", out var te) ? te : null,
            OtherTitles = title.Where(p => !Own.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value),
            OtherTexts = text.Where(p => !Own.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value)
        };
    }

    /// <summary>Only what the region's type takes: what was typed for another type is not sent.</summary>
    private static Region ToRegion(string kind, RegionModel r)
    {
        var region = new Region { Id = r.Id, Type = r.Type, Width = r.Width };
        if (r.IsList && !(kind == EditorLists.Post && r.Type == EditorLists.Main))
        {
            region.Display = Clean(r.Display);
            region.Block = Clean(r.Block);
            region.Limit = r.Limit;
        }
        if (r.Type == EditorLists.Posts)
            region.Source = new RegionSource { Kind = r.Source, Value = EditorLists.IsWhole(r.Source) ? null : Clean(r.Value) };
        if (r.Type == EditorLists.Widgets) region.Area = r.Area;
        if (r.HasTitle) region.Title = Words(r.TitleAr, r.TitleEn, r.OtherTitles);
        if (r.Type == EditorLists.Text) region.Text = Words(r.TextAr, r.TextEn, r.OtherTexts);
        return region;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static Dictionary<string, string>? Words(string? ar, string? en, Dictionary<string, string> others)
    {
        var all = new Dictionary<string, string>(others);
        if (Clean(ar) is { } a) all["ar"] = a;
        if (Clean(en) is { } e) all["en"] = e;
        return all.Count > 0 ? all : null;
    }
}
