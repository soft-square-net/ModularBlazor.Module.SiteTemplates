using Carter;
using soft.square.net.WebApi.Modules.SiteTemplates.Web.Public;
using soft.square.net.WebApi.Modules.SiteTemplates.Web.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web;

/// <summary>The module's routes under <c>/api/sitetemplates</c>.</summary>
public sealed class SiteTemplatesRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Problem details for domain rules and lost races, on the module's own group.
        var templates = app.MapGroup("/templates").WithTags("Templates").AddEndpointFilter<SiteTemplatesProblemsFilter>();
        Get.Map(templates);
        Save.Map(templates);
        ListHistory.Map(templates);
        GetVersion.Map(templates);
        Restore.Map(templates);

        SaveMenu.Map(app.MapGroup("").WithTags("Menu").AddEndpointFilter<SiteTemplatesProblemsFilter>());

        var open = app.MapGroup("/public").WithTags("Public");
        GetPage.Map(open);
        GetPublicMenu.Map(open);
    }
}
