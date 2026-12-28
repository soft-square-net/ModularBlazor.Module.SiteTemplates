using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web.Templates;

/// <summary>PUT /menu: save the main menu as the next version of the templates document; the page templates stay as they are.</summary>
public sealed class SaveMenu : IEndpoint
{
    public sealed record MenuSave(int Version, SiteMenu? Menu, string? Comment = null);

    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapPut("/menu", async (MenuSave save, ISender sender, CancellationToken ct) =>
                (await sender.Send(new SaveMenuCommand(save.Version, save.Menu, save.Comment), ct)).ToOkResult())
            .RequirePermission(SiteTemplatesPermissions.Manage)
            .WithName("SiteTemplates_SaveMenu")
            .WithSummary("Save the main menu as a new version; without a menu the site goes back to its home page's sections.");
}

/// <summary>GET /public/menu?lang=: the main menu (anonymous). 404 problem "No menu: ..." when none was saved. Never cached, as the public page.</summary>
public sealed class GetPublicMenu : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapGet("/menu", async (HttpContext http, ISender sender, CancellationToken ct, string? lang = null) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await sender.Send(new GetPublicMenuQuery(lang), ct)).ToOkResult();
            })
            .AllowAnonymous()
            .WithName("SiteTemplates_GetPublicMenu")
            .WithSummary("The public site's main menu, in one language.");
}
