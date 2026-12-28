using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;

/// <summary>The main menu in one language: what Module.Site draws in every page's header.</summary>
public sealed record GetPublicMenuQuery(string? Language) : IQuery<Result<PublicMenu>>;

public sealed record PublicMenuSubEntry(string Term, string Title);

public sealed record PublicMenuEntry(string Term, string Title, IReadOnlyList<PublicMenuSubEntry> Entries);

public sealed record PublicMenu(int Version, IReadOnlyList<PublicMenuEntry> Entries);

public sealed class GetPublicMenuHandler(TemplatesReader reader) : IQueryHandler<GetPublicMenuQuery, Result<PublicMenu>>
{
    public async ValueTask<Result<PublicMenu>> Handle(GetPublicMenuQuery query, CancellationToken ct)
    {
        var current = await reader.CurrentAsync(ct);
        if (current.Menu is not { } menu) return Result<PublicMenu>.NotFound("No menu: the site shows its home page's sections.");
        var language = query.Language ?? "";
        return new PublicMenu(current.Version, [.. menu.Entries.Select(e => new PublicMenuEntry(e.Term, Label(e.Title, language, e.Term),
            [.. (e.Entries ?? []).Select(s => new PublicMenuSubEntry(s.Term, Label(s.Title, language, s.Term)))]))]);
    }

    /// <summary>The language's label; without one another language's (a chosen section is never left out for want of a word).</summary>
    private static string Label(IReadOnlyDictionary<string, string> title, string language, string term) =>
        GetPublicTemplateHandler.In(title, language) ?? title.GetValueOrDefault("en")
        ?? title.OrderBy(t => t.Key, StringComparer.Ordinal).Select(t => t.Value).FirstOrDefault() ?? term;
}
