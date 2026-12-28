using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web.Templates;

/// <summary>GET /templates: the current templates (version 0: none saved yet).</summary>
public sealed class Get : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapGet("/", async (ISender sender, CancellationToken ct) => (await sender.Send(new GetTemplatesQuery(), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Read)
            .WithName("SiteTemplates_Get")
            .WithSummary("The tenant's templates, one per page kind that has one.");
}

/// <summary>PUT /templates: save the templates as the next version; <c>version</c> is the version the editor opened. Without
/// <c>sections</c> the sections' own templates stay as they are.</summary>
public sealed class Save : IEndpoint
{
    public sealed record TemplatesSave(int Version, IReadOnlyDictionary<string, PageTemplate>? Templates, string? Comment = null,
        IReadOnlyDictionary<string, PageTemplate>? Sections = null);

    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapPut("/", async (TemplatesSave save, ISender sender, CancellationToken ct) =>
                (await sender.Send(new SaveTemplatesCommand(save.Version,
                    new SiteTemplateSet
                    {
                        Templates = save.Templates ?? new Dictionary<string, PageTemplate>(),
                        Sections = save.Sections ?? new Dictionary<string, PageTemplate>()
                    }, save.Comment, KeepSections: save.Sections is null), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Manage)
            .WithName("SiteTemplates_Save")
            .WithSummary("Save the templates as a new version (400 when invalid, 409 when someone saved since).");
}

/// <summary>GET /templates/history: the change history, newest first.</summary>
public sealed class ListHistory : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapGet("/history", async (ISender sender, CancellationToken ct, int page = 1, int pageSize = 20) =>
                (await sender.Send(new ListTemplatesHistoryQuery(page, pageSize), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Manage)
            .WithName("SiteTemplates_ListHistory")
            .WithSummary("Who changed the templates, and when.");
}

/// <summary>GET /templates/history/{version}: one saved version.</summary>
public sealed class GetVersion : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapGet("/history/{version:int}", async (int version, ISender sender, CancellationToken ct) =>
                (await sender.Send(new GetTemplatesVersionQuery(version), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Manage)
            .WithName("SiteTemplates_GetVersion")
            .WithSummary("One saved version of the templates.");
}

/// <summary>POST /templates/restore/{version}: save an earlier version again, as the newest.</summary>
public sealed class Restore : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapPost("/restore/{version:int}", async (int version, ISender sender, CancellationToken ct) =>
                (await sender.Send(new RestoreTemplatesVersionCommand(version), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Manage)
            .WithName("SiteTemplates_Restore")
            .WithSummary("Restore an earlier version: it is saved again as the newest, so the history only grows.");
}
