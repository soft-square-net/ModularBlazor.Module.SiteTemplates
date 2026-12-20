using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Web.Configurations;

public static class ServiceConfigs
{
    /// <summary>
    /// Everything the module registers, in the module's own container (never the host's): settings, data access, any
    /// services the use cases share, and the mediator with every handler.
    /// </summary>
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<SiteTemplatesOptions>(settings.GetSection("SiteTemplates"));
        services.AddInfrastructureServices();

        services.AddSingleton(TimeProvider.System);
        services.AddScoped<TemplatesReader>();

        services.AddMediatorSourceGen();
        return services;
    }
}
