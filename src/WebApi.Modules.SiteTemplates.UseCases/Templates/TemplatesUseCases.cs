using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

/// <summary>A version of the templates as the API shows it. <see cref="Version"/> 0: never saved, no templates.</summary>
public sealed record TemplatesDto(int Version, IReadOnlyDictionary<string, PageTemplate> Templates, DateTimeOffset? UpdatedAt, string? UpdatedBy,
    SiteMenu? Menu = null, IReadOnlyDictionary<string, PageTemplate>? Sections = null)
{
    public static TemplatesDto Of(int version, SiteTemplateSet set, DateTimeOffset? at, string? by) => 
        new(version, set.Templates, at, by, set.Menu, set.Sections);
}

public sealed record TemplatesVersionSummary(int Version, string SavedBy, DateTimeOffset SavedAt, string? Comment);

public sealed record TemplatesVersionPage(IReadOnlyList<TemplatesVersionSummary> Items, int Page, int PageSize, int Total);

/// <summary>The saved versions, read without loading the aggregate (Infrastructure).</summary>
public interface ITemplatesHistory
{
    Task<TemplatesVersionPage> ListAsync(int page, int pageSize, CancellationToken ct);
    Task<TemplatesDto?> GetAsync(int version, CancellationToken ct);
}

/// <summary>The tenant's current templates; none (version 0) until the first save.</summary>
public sealed class TemplatesReader(IReadRepository<TemplatesDocument> documents)
{
    public async Task<TemplatesDto> CurrentAsync(CancellationToken ct)
    {
        var document = await documents.FirstOrDefaultAsync(new CurrentTemplatesSpec(), ct);
        return document is null
            ? TemplatesDto.Of(0, new SiteTemplateSet(), null, null)
            : TemplatesDto.Of(document.Version, document.Read(), document.UpdatedAt, document.UpdatedBy);
    }
}

public sealed record GetTemplatesQuery : IQuery<Result<TemplatesDto>>;

public sealed record ListTemplatesHistoryQuery(int Page, int PageSize) : IQuery<Result<TemplatesVersionPage>>;

public sealed record GetTemplatesVersionQuery(int Version) : IQuery<Result<TemplatesDto>>;

/// <summary>
/// Save the templates as their next version; the main menu stays as it is (<see cref="SaveMenuCommand"/>). <paramref name="BasedOn"/> is the version the editor opened (0 before the
/// first save); when someone saved since, it is refused (409) so it cannot undo their change.
/// <paramref name="KeepSections"/>: the sections' own templates stay too (a client from before them does not send any).
/// </summary>
public sealed record SaveTemplatesCommand(int BasedOn, SiteTemplateSet Templates, string? Comment, bool KeepSections = false) : ICommand<Result<TemplatesDto>>;

/// <summary>Save an earlier version again, as the newest one (the history only grows).</summary>
public sealed record RestoreTemplatesVersionCommand(int Version) : ICommand<Result<TemplatesDto>>;

public sealed class TemplatesQueryHandlers(TemplatesReader reader, ITemplatesHistory history, IOptions<SiteTemplatesOptions> options) :
    IQueryHandler<GetTemplatesQuery, Result<TemplatesDto>>,
    IQueryHandler<ListTemplatesHistoryQuery, Result<TemplatesVersionPage>>,
    IQueryHandler<GetTemplatesVersionQuery, Result<TemplatesDto>>
{
    public async ValueTask<Result<TemplatesDto>> Handle(GetTemplatesQuery query, CancellationToken ct) => await reader.CurrentAsync(ct);

    public async ValueTask<Result<TemplatesVersionPage>> Handle(ListTemplatesHistoryQuery query, CancellationToken ct)
    {
        var size = Math.Clamp(query.PageSize, 1, Math.Max(1, options.Value.MaxPageSize));
        return await history.ListAsync(Math.Max(1, query.Page), size, ct);
    }

    public async ValueTask<Result<TemplatesDto>> Handle(GetTemplatesVersionQuery query, CancellationToken ct) =>
        await history.GetAsync(query.Version, ct) is { } found
            ? found
            : Result<TemplatesDto>.NotFound($"There is no templates version {query.Version}.");
}

public sealed class SaveTemplatesHandler(IRepository<TemplatesDocument> documents, IAccessScopes access, IIntegrationEvents events,
    ITenantContext tenant, TimeProvider clock) :
    ICommandHandler<SaveTemplatesCommand, Result<TemplatesDto>>
{
    public async ValueTask<Result<TemplatesDto>> Handle(SaveTemplatesCommand command, CancellationToken ct)
    {
        if (access.UserId is not { Length: > 0 } me) return Result<TemplatesDto>.Unauthorized("Sign in first.");
        if (command.Templates is not { Templates: not null, Sections: not null }) return Result<TemplatesDto>.Invalid(new ValidationError("Send the templates."));
        var problems = command.Templates.Validate();
        if (problems.Count > 0) return Result<TemplatesDto>.Invalid([.. problems.Select(p => new ValidationError(p))]);
        if (command.Comment is { Length: > TemplatesDocument.CommentMaxLength })
            return Result<TemplatesDto>.Invalid(new ValidationError($"The comment is at most {TemplatesDocument.CommentMaxLength} characters."));

        var document = await documents.FirstOrDefaultAsync(new TrackedTemplatesSpec(), ct);
        var saved = document?.Read() ?? new SiteTemplateSet();
        var templates = command.Templates with { Menu = saved.Menu, Sections = command.KeepSections ? saved.Sections : command.Templates.Sections };
        return await SaveAsync(documents, events, tenant, document, command.BasedOn, templates, me, clock.GetUtcNow(), command.Comment, ct);
    }

    /// <summary>The save both commands share: the next version, the event in the same save as the templates.</summary>
    internal static async Task<Result<TemplatesDto>> SaveAsync(IRepository<TemplatesDocument> documents, IIntegrationEvents events,
        ITenantContext tenant, TemplatesDocument? document, int basedOn, SiteTemplateSet templates, string by, DateTimeOffset now,
        string? comment, CancellationToken ct)
    {
        var current = document?.Version ?? 0;
        if (basedOn != current)
            return Result<TemplatesDto>.Conflict(
                $"The templates changed since you opened them (you had version {basedOn}, they are now {current}). Reload and make your change again.");

        TemplatesDocumentVersion saved;
        if (document is null)
        {
            document = TemplatesDocument.Create(templates, by, now, comment);
            saved = document.Versions.Single();
            events.Publish(SiteTemplatesEvents.Changed, new SiteTemplatesChanged(tenant.Required.Id, saved.Number), SiteTemplatesEvents.Subject);
            await documents.AddAsync(document, ct);
        }
        else
        {
            saved = document.Save(basedOn, templates, by, now, comment);
            events.Publish(SiteTemplatesEvents.Changed, new SiteTemplatesChanged(tenant.Required.Id, saved.Number), SiteTemplatesEvents.Subject);
            await documents.UpdateAsync(document, ct);
        }
        return TemplatesDto.Of(saved.Number, saved.Read(), saved.SavedAt, saved.SavedBy);
    }
}

public sealed class RestoreTemplatesVersionHandler(IRepository<TemplatesDocument> documents, ITemplatesHistory history, IAccessScopes access,
    IIntegrationEvents events, ITenantContext tenant, TimeProvider clock) :
    ICommandHandler<RestoreTemplatesVersionCommand, Result<TemplatesDto>>
{
    public async ValueTask<Result<TemplatesDto>> Handle(RestoreTemplatesVersionCommand command, CancellationToken ct)
    {
        if (access.UserId is not { Length: > 0 } me) return Result<TemplatesDto>.Unauthorized("Sign in first.");
        var missing = Result<TemplatesDto>.NotFound($"There is no templates version {command.Version}.");
        if (await history.GetAsync(command.Version, ct) is not { } old) return missing;
        if (await documents.FirstOrDefaultAsync(new TrackedTemplatesSpec(), ct) is not { } document) return missing;

        var templates = new SiteTemplateSet { Templates = old.Templates, Menu = old.Menu, Sections = old.Sections ?? new Dictionary<string, PageTemplate>() };
        var problems = templates.Validate(); // an old version is checked against today's rules
        if (problems.Count > 0) return Result<TemplatesDto>.Invalid([.. problems.Select(p => new ValidationError(p))]);
        return await SaveTemplatesHandler.SaveAsync(documents, events, tenant, document, document.Version, templates, me, clock.GetUtcNow(),
            $"Restored from version {command.Version}.", ct);
    }
}
