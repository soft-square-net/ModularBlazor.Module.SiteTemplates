using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

/// <summary>
/// Save the main menu alone, as the next version: the page templates stay as they are. A null <paramref name="Menu"/> goes
/// back to the site's own (the home page's sections). <paramref name="BasedOn"/> as in <see cref="SaveTemplatesCommand"/>.
/// </summary>
public sealed record SaveMenuCommand(int BasedOn, SiteMenu? Menu, string? Comment) : ICommand<Result<TemplatesDto>>;

public sealed class SaveMenuHandler(IRepository<TemplatesDocument> documents, IAccessScopes access, IIntegrationEvents events,
    ITenantContext tenant, TimeProvider clock) :
    ICommandHandler<SaveMenuCommand, Result<TemplatesDto>>
{
    public async ValueTask<Result<TemplatesDto>> Handle(SaveMenuCommand command, CancellationToken ct)
    {
        if (access.UserId is not { Length: > 0 } me) return Result<TemplatesDto>.Unauthorized("Sign in first.");
        var problems = new SiteTemplateSet { Menu = command.Menu }.Validate();
        if (problems.Count > 0) return Result<TemplatesDto>.Invalid([.. problems.Select(p => new ValidationError(p))]);
        if (command.Comment is { Length: > TemplatesDocument.CommentMaxLength })
            return Result<TemplatesDto>.Invalid(new ValidationError($"The comment is at most {TemplatesDocument.CommentMaxLength} characters."));

        var document = await documents.FirstOrDefaultAsync(new TrackedTemplatesSpec(), ct);
        var set = (document?.Read() ?? new SiteTemplateSet()) with { Menu = command.Menu };
        return await SaveTemplatesHandler.SaveAsync(documents, events, tenant, document, command.BasedOn, set, me, clock.GetUtcNow(), command.Comment, ct);
    }
}
