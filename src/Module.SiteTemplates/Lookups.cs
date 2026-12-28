using System.Net.Http.Json;
using System.Text.Json;

namespace soft.square.net.Module.SiteTemplates;

/// <summary>A value a picker suggests, with the words shown beside it.</summary>
public sealed record Suggestion(string Value, string Label);

/// <summary>
/// What the editor's pickers and preview read from other modules, over the gateway with the reader's token. Each is only a
/// help: a module that is absent, or refuses, gives an empty list and the value can still be typed.
/// </summary>
public sealed class Lookups(HttpClient http)
{
    /// <summary>The site's sections by their paths, in Arabic where the Content module's categories name them so.</summary>
    public async Task<IReadOnlyList<Suggestion>> SectionsAsync(string language)
    {
        var arabic = language == "ar" ? await ArabicNamesAsync() : new Dictionary<int, string>();
        return await ReadAsync("api/taxonomies/terms?scheme=sections&limit=100", root => SectionPaths(root, arabic));
    }

    /// <summary>Each term with its path, a name of the path replaced where the term has an Arabic one.</summary>
    public static IEnumerable<Suggestion> SectionPaths(JsonElement root, IReadOnlyDictionary<int, string> arabic)
    {
        var terms = Items(root).ToList();
        var parents = terms.Where(t => Number(t, "id") is not null).ToDictionary(t => Number(t, "id")!.Value, t => Number(t, "parentId"));
        foreach (var term in terms)
        {
            var path = term.TryGetProperty("pathNames", out var names) ? Items(names).Select(n => n.GetString() ?? "").ToArray() : [];
            var renamed = false;
            // From the term up to its topmost section; a section above that is not in the answer keeps its name.
            var id = Number(term, "id");
            for (var i = path.Length - 1; i >= 0 && id is { } at; i--)
            {
                if (arabic.TryGetValue(at, out var name)) (path[i], renamed) = (name, true);
                id = parents.GetValueOrDefault(at);
            }
            yield return new Suggestion(Text(term, "slug"), renamed ? string.Join(" \u203a ", path) : Text(term, "path"));
        }
    }

    /// <summary>
    /// The Arabic names of section terms, by term id: a term has one name, and the Content module's categories filed under
    /// it have one per language (Module.Content labels the site's cards by the same rule). Empty when they cannot be read.
    /// </summary>
    private async Task<IReadOnlyDictionary<int, string>> ArabicNamesAsync()
    {
        try
        {
            using var json = await http.GetFromJsonAsync<JsonDocument>("api/content/categories");
            return json is null ? new Dictionary<int, string>() : ArabicNames(json.RootElement);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException)
        {
            return new Dictionary<int, string>();
        }
    }

    public static IReadOnlyDictionary<int, string> ArabicNames(JsonElement categories) => Items(categories)
        .Where(c => Number(c, "termId") is not null && Text(c, "nameAr").Trim().Length > 0 && Text(c, "nameAr") != Text(c, "nameEn"))
        .GroupBy(c => Number(c, "termId")!.Value).ToDictionary(g => g.Key, g => Text(g.OrderBy(c => Text(c, "id"), StringComparer.Ordinal).First(), "nameAr").Trim());

    /// <summary>The site's sections as a tree, in their order; null when they cannot be read.</summary>
    public async Task<SectionTree?> SectionTreeAsync()
    {
        try
        {
            var names = ArabicNamesAsync();
            using var json = await http.GetFromJsonAsync<JsonDocument>("api/taxonomies/schemes/sections");
            var arabic = await names;
            if (json is null || !json.RootElement.TryGetProperty("terms", out var terms)) return null;
            var language = Text(json.RootElement, "language");
            return new SectionTree(language.Length > 0 ? language : "en",
                [.. Items(terms).Where(t => Text(t, "slug").Length > 0).OrderBy(t => Number(t, "position") ?? 0)
                    .Select(t => new SectionNode(Number(t, "id") ?? 0, Number(t, "parentId"), Text(t, "slug"), Text(t, "name"),
                        arabic.GetValueOrDefault(Number(t, "id") ?? 0)))]);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException)
        {
            return null;
        }
    }

    public Task<IReadOnlyList<Suggestion>> ConceptsAsync() => ReadAsync("api/keywords/concepts?page=1&pageSize=100",
        root => root.TryGetProperty("items", out var items)
            ? Items(items).Select(c => new Suggestion(Text(c, "slug"), Text(c, "name")))
            : []);

    public Task<IReadOnlyList<Suggestion>> KindsAsync() => ReadAsync("api/content/public/kinds",
        root => Items(root).Select(k => new Suggestion(Text(k, "key"), Text(k, "urlPrefix"))));

    /// <summary>The newest published posts a list would draw from, in a language; null when they cannot be read.</summary>
    public async Task<IReadOnlyList<PreviewPost>?> PostsAsync(string language, string source, string? value)
    {
        var id = Uri.EscapeDataString(value ?? "");
        var path = source switch
        {
            EditorLists.Term => $"/terms/{id}?",
            EditorLists.Concept => $"/concepts/{id}?",
            EditorLists.Kind => $"?kind={id}&",
            EditorLists.Author => $"/authors/{id}?",
            _ => "?"
        };
        if (source != EditorLists.Latest && value is null or "" or "." or "..") return null;
        try
        {
            using var json = await http.GetFromJsonAsync<JsonDocument>($"api/content/public/lists/{language}{path}pageSize=100");
            return json is not null && json.RootElement.TryGetProperty("items", out var items)
                ? [.. Items(items).Select(i => new PreviewPost(Text(i, "publicId"), Text(i, "title"),
                    i.TryGetProperty("leadImage", out var image) && image.ValueKind == JsonValueKind.Object))]
                : null;
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<Suggestion>> ReadAsync(string url, Func<JsonElement, IEnumerable<Suggestion>> read)
    {
        try
        {
            using var json = await http.GetFromJsonAsync<JsonDocument>(url);
            return json is null ? [] : [.. read(json.RootElement).Where(s => s.Value.Length > 0)];
        }
        catch (Exception e) when (e is HttpRequestException or JsonException or NotSupportedException or TaskCanceledException)
        {
            return [];
        }
    }

    private static IEnumerable<JsonElement> Items(JsonElement node) =>
        node.ValueKind == JsonValueKind.Array ? node.EnumerateArray() : [];

    private static int? Number(JsonElement node, string name) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n)
            ? n
            : null;

    private static string Text(JsonElement node, string name) =>
        node.ValueKind == JsonValueKind.Object && node.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString() ?? ""
            : "";
}
