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
    public Task<IReadOnlyList<Suggestion>> SectionsAsync() => ReadAsync("api/taxonomies/terms?scheme=sections&limit=100",
        root => Items(root).Select(t => new Suggestion(Text(t, "slug"), Text(t, "path"))));

    /// <summary>The site's sections as a tree, in their order; null when they cannot be read.</summary>
    public async Task<SectionTree?> SectionTreeAsync()
    {
        try
        {
            using var json = await http.GetFromJsonAsync<JsonDocument>("api/taxonomies/schemes/sections");
            if (json is null || !json.RootElement.TryGetProperty("terms", out var terms)) return null;
            var language = Text(json.RootElement, "language");
            return new SectionTree(language.Length > 0 ? language : "en",
                [.. Items(terms).Where(t => Text(t, "slug").Length > 0).OrderBy(t => Number(t, "position") ?? 0)
                    .Select(t => new SectionNode(Number(t, "id") ?? 0, Number(t, "parentId"), Text(t, "slug"), Text(t, "name")))]);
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
