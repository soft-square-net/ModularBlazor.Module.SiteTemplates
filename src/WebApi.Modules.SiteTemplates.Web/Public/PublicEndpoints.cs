using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web.Public;

/// <summary>
/// GET /public/page?kind=&amp;lang=: the template of a public page (anonymous; tenant from the host or <c>X-Tenant</c>).
/// 404 problem "No template: ..." when the page kind has none. Never cached (<c>no-store</c>): Module.Site caches by the
/// tenant's stamp.
/// </summary>
public sealed class GetPage : IEndpoint
{
    public static RouteHandlerBuilder Map(IEndpointRouteBuilder group) =>
        group.MapGet("/page", async (HttpContext http, ISender sender, CancellationToken ct, string? kind = null, string? lang = null) =>
            {
                http.Response.Headers.CacheControl = "no-store";
                return (await sender.Send(new GetPublicTemplateQuery(kind, lang), ct)).ToOkResult();
            })
            .AllowAnonymous()
            .WithName("SiteTemplates_GetPublicPage")
            .WithSummary("The template of a public page kind, in one language.");
}
