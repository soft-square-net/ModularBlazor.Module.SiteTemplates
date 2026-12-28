using soft.square.net.WebApi.Modules.SiteTemplates.Client;

namespace soft.square.net.Module.SiteTemplates;

/// <summary>A section term as the menu editor needs it.</summary>
/// <param name="NameAr">Its Arabic name, when it has one besides <paramref name="Name"/>.</param>
public sealed record SectionNode(int Id, int? ParentId, string Slug, string Name, string? NameAr = null);

/// <summary>The site's sections, in their own order, and the language their names are in.</summary>
public sealed record SectionTree(string Language, IReadOnlyList<SectionNode> Nodes);

/// <summary>A section the menu shows or could show, with its sub-sections.</summary>
public sealed class MenuRow
{
    public required string Term { get; init; }

    /// <summary>The section's own name.</summary>
    public required string Name { get; init; }

    /// <summary>Its own name in Arabic, when it has one.</summary>
    public string? NameAr { get; init; }

    /// <summary>The section's name for an editor who works in a language.</summary>
    public string NameIn(string language) => language == "ar" ? NameAr ?? Name : Name;

    public bool Shown { get; set; }
    public string? TitleAr { get; set; }
    public string? TitleEn { get; set; }

    /// <summary>In the menu, but no longer among the site's sections.</summary>
    public bool IsGone { get; init; }

    public List<MenuRow> Children { get; } = [];

    internal Dictionary<string, string> OtherTitles { get; init; } = [];

    /// <summary>The label in a language, as the site picks it.</summary>
    public string Label(string language) =>
        (language == "ar" ? Clean(TitleAr) ?? Clean(TitleEn) : Clean(TitleEn) ?? Clean(TitleAr)) ?? OtherTitles.Values.FirstOrDefault() ?? Name;

    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

/// <summary>
/// The main menu editor's state, with no Blazor in it: the site's sections as a tree of two levels, those in the menu first
/// and in its order. The server judges what is valid.
/// </summary>
public sealed class MenuEditor
{
    private string _language = "en";
    private List<MenuRow> _home = [];

    public int Version { get; private set; }

    /// <summary>False: no menu of its own, the site shows its home page's sections (<see cref="Rows"/> has them ticked).</summary>
    public bool Own { get; set; }

    public List<MenuRow> Rows { get; } = [];

    /// <summary>How many sections lie deeper than the menu goes.</summary>
    public int Deeper { get; private set; }

    /// <param name="sections">The site's sections; null when they cannot be read: only what the menu has is shown.</param>
    public void Load(TemplatesDto dto, SectionTree? sections)
    {
        Version = dto.Version;
        Own = dto.Menu is not null;
        Rows.Clear();
        _language = sections?.Language ?? "en";
        var nodes = sections?.Nodes ?? [];
        var known = TitlesOf(dto);
        _home = HomeSections(dto).Select(s => Row(s.Term, s.Term, s.Title, shown: true, gone: false)).ToList();
        var placed = new HashSet<int>();
        SectionNode? Find(string term) => nodes.FirstOrDefault(n => n.Slug == term) ?? nodes.FirstOrDefault(n => n.Id.ToString() == term);

        // What the menu has, first and in its order.
        var held = new List<(MenuRow Row, SectionNode? Node)>();
        MenuRow Hold(string term, IDictionary<string, string>? title)
        {
            var node = Find(term);
            if (node is not null) placed.Add(node.Id);
            var row = Row(term, node?.Name ?? term, title, shown: true, gone: sections is not null && node is null, node?.NameAr);
            held.Add((row, node));
            return row;
        }
        if (dto.Menu is { } menu)
            foreach (var entry in menu.Entries ?? [])
            {
                var row = Hold(entry.Term ?? "", entry.Title);
                foreach (var sub in entry.Entries ?? []) row.Children.Add(Hold(sub.Term ?? "", sub.Title));
                Rows.Add(row);
            }
        else
            foreach (var (term, title) in HomeSections(dto)) Rows.Add(Hold(term, title));

        // Then the rest of the site's sections, in their own order.
        foreach (var node in nodes.Where(n => n.ParentId is null && !placed.Contains(n.Id)))
        {
            placed.Add(node.Id);
            var row = Offer(node);
            Rows.Add(row);
            held.Add((row, node));
        }
        foreach (var (row, node) in held.Where(h => h.Node is not null && Rows.Contains(h.Row)))
            foreach (var child in nodes.Where(n => n.ParentId == node!.Id && placed.Add(n.Id)))
                row.Children.Add(Offer(child));
        Deeper = nodes.Count - placed.Count;

        MenuRow Offer(SectionNode node) => Row(node.Slug, node.Name,
            known.GetValueOrDefault(node.Slug) ?? NamesOf(node), shown: false, gone: false, node.NameAr);

        Dictionary<string, string> NamesOf(SectionNode node)
        {
            var names = new Dictionary<string, string> { [_language] = node.Name };
            if (node.NameAr is { } arabic) names.TryAdd("ar", arabic);
            return names;
        }
    }

    /// <summary>Puts a section in the menu, after those in it, or takes it out. A sub-section brings its section with it.</summary>
    public void Show(MenuRow row, bool shown)
    {
        var parent = Rows.FirstOrDefault(r => r.Children.Contains(row));
        var list = parent?.Children ?? Rows;
        if (!list.Remove(row)) return;
        row.Shown = shown;
        list.Insert(list.Count(r => r.Shown), row);
        if (shown && parent is { Shown: false }) Show(parent, true);
    }

    /// <summary>Whether a shown section can change places with the shown one before (-1) or after (1) it.</summary>
    public bool CanMove(MenuRow row, int by)
    {
        var list = ListOf(row);
        var to = list.IndexOf(row) + by;
        return row.Shown && to >= 0 && to < list.Count && list[to].Shown;
    }

    public void Move(MenuRow row, int by)
    {
        if (!CanMove(row, by)) return;
        var list = ListOf(row);
        var from = list.IndexOf(row);
        list.RemoveAt(from);
        list.Insert(from + by, row);
    }

    /// <summary>
    /// What the site shows: the ticked sections and, in each, the ticked sub-sections; without a menu of its own, the home
    /// page's sections, whatever was ticked before going back to them.
    /// </summary>
    public IEnumerable<MenuRow> Shown => Own ? Rows.Where(r => r.Shown) : _home;

    public MenuSave ToSave(string? comment) => new()
    {
        Version = Version,
        Comment = MenuRow.Clean(comment),
        Menu = !Own ? null : new SiteMenu
        {
            Entries = Shown.Select(r => new MenuEntry
            {
                Term = r.Term,
                Title = Words(r),
                Entries = r.Children.Where(c => c.Shown).Select(c => new MenuSubEntry { Term = c.Term, Title = Words(c) }).ToList()
            }).ToList()
        }
    };

    private List<MenuRow> ListOf(MenuRow row) => Rows.FirstOrDefault(r => r.Children.Contains(row))?.Children ?? Rows;

    private static MenuRow Row(string term, string name, IDictionary<string, string>? title, bool shown, bool gone, string? nameAr = null)
    {
        title ??= new Dictionary<string, string>();
        return new MenuRow
        {
            Term = term, Name = name, NameAr = nameAr, Shown = shown, IsGone = gone,
            TitleAr = title.TryGetValue("ar", out var ar) ? ar : null,
            TitleEn = title.TryGetValue("en", out var en) ? en : null,
            OtherTitles = title.Where(t => t.Key is not ("ar" or "en")).ToDictionary(t => t.Key, t => t.Value)
        };
    }

    /// <summary>A section left without a label keeps its own name.</summary>
    private Dictionary<string, string> Words(MenuRow row)
    {
        var words = new Dictionary<string, string>(row.OtherTitles);
        if (MenuRow.Clean(row.TitleAr) is { } ar) words["ar"] = ar;
        if (MenuRow.Clean(row.TitleEn) is { } en) words["en"] = en;
        if (words.Count == 0) words[_language] = row.Name;
        return words;
    }

    /// <summary>The menu the site makes without one of its own: the titled section lists of the home page (Module.Site's rule).</summary>
    private static IEnumerable<(string Term, IDictionary<string, string> Title)> HomeSections(TemplatesDto dto) =>
        SectionLists(dto, k => k == EditorLists.Home).DistinctBy(s => s.Term);

    /// <summary>The titles the page templates already give to sections: a first label for the menu.</summary>
    private static Dictionary<string, IDictionary<string, string>> TitlesOf(TemplatesDto dto) =>
        SectionLists(dto, _ => true).GroupBy(s => s.Term).ToDictionary(g => g.Key, g => g.First().Title);

    private static IEnumerable<(string Term, IDictionary<string, string> Title)> SectionLists(TemplatesDto dto, Func<string, bool> kinds) =>
        (dto.Templates ?? new Dictionary<string, PageTemplate>()).Where(t => kinds(t.Key))
            .SelectMany(t => t.Value.Rows ?? []).SelectMany(r => r.Regions ?? [])
            .Where(r => r.Type == EditorLists.Posts && r.Source is { Kind: EditorLists.Term, Value.Length: > 0 } && r.Title is { Count: > 0 })
            .Select(r => (r.Source!.Value!, r.Title!));
}
