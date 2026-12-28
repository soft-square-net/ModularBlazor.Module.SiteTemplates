using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;

/// <summary>The template of one page kind, in one language: what Module.Site asks for before it draws a page.</summary>
public sealed record GetPublicTemplateQuery(string? Kind, string? Language) : IQuery<Result<PublicTemplate>>;

/// <summary>A region with its heading and text picked for the asked language.</summary>
public sealed record PublicRegion(string Id, string Type, int Width, string? Display, string? Block, int? Limit, RegionSource? Source, string? Area,
    string? Title, string? Text);

public sealed record PublicRow(IReadOnlyList<PublicRegion> Regions);

public sealed record PublicTemplate(int Version, string Kind, IReadOnlyList<PublicRow> Rows);

public sealed class GetPublicTemplateHandler(TemplatesReader reader) : IQueryHandler<GetPublicTemplateQuery, Result<PublicTemplate>>
{
    public async ValueTask<Result<PublicTemplate>> Handle(GetPublicTemplateQuery query, CancellationToken ct)
    {
        var kind = query.Kind ?? "";
        if (!PageKinds.All.Contains(kind))
            return Result<PublicTemplate>.Invalid(new ValidationError($"'kind' is one of {string.Join(", ", PageKinds.All)}."));

        var current = await reader.CurrentAsync(ct);
        if (!current.Templates.TryGetValue(kind, out var template))
            return Result<PublicTemplate>.NotFound($"No template: the {kind} page has none.");

        var language = query.Language ?? "";
        var rows = new List<PublicRow>();
        foreach (var row in template.Rows)
        {
            var regions = new List<PublicRegion>();
            foreach (var region in row.Regions)
            {
                var text = In(region.Text, language);
                // A text region with nothing to say in this language is left out.
                if (region.Type == RegionTypes.Text && text is null) continue;
                regions.Add(new(region.Id, region.Type, region.Width, region.Display, region.Block, region.Limit, region.Source, region.Area,
                    In(region.Title, language), text));
            }
            if (regions.Count > 0) rows.Add(new(regions));
        }
        return new PublicTemplate(current.Version, kind, rows);
    }

    /// <summary>The words of a language ("ar-EG" falls back to "ar"); null when there are none.</summary>
    internal static string? In(IReadOnlyDictionary<string, string>? words, string language)
    {
        if (words is null) return null;
        return words.TryGetValue(language, out var exact)
            ? exact
            : words.GetValueOrDefault(language.Split('-', 2)[0].ToLowerInvariant());
    }
}
