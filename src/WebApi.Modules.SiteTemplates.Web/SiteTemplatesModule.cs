using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases;
using soft.square.net.WebApi.Modules.SiteTemplates.Web.Configurations;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web;

/// <summary>
/// The module: its manifest (id, name, version, route prefix, default settings, permissions) and its services.
/// This is the composition root (the Ardalis template's Program.cs): the runtime creates it, reads the manifest and
/// calls <see cref="ConfigureServices"/> on the module's own container; the endpoints are in
/// <see cref="SiteTemplatesRoutes"/>, mapped under <c>/api/sitetemplates</c>. Tenant data, schema "sitetemplates". Publishes <c>sitetemplates.changed.v1</c>.
/// </summary>
public sealed class SiteTemplatesModule : IRuntimeModule
{
    public ModuleManifest Manifest { get; } = new("sitetemplates", "SiteTemplates", "0.1.0", "sitetemplates")
    {
        Description = "SiteTemplates: how the public site's home, section and tag pages are laid out: rows of regions, each list with its own view, and the widget areas. Versioned, with history.",
        DefaultSettings = new Dictionary<string, string?> { ["SiteTemplates:MaxPageSize"] = "100" },
        Permissions = SiteTemplatesPermissions.All
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
