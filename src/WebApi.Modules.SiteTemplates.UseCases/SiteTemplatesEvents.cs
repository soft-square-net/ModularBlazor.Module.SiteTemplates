namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases;

/// <summary>
/// <c>sitetemplates.changed.v1</c>: a tenant's templates were saved, or an earlier version restored. Module.Site renews
/// its cache stamp for the tenant. Sent through the outbox once the save commits.
/// </summary>
public static class SiteTemplatesEvents
{
    public const string Changed = "sitetemplates.changed.v1";

    public const string Subject = "sitetemplates:templates";
}

/// <summary>The data of <see cref="SiteTemplatesEvents.Changed"/>.</summary>
public sealed record SiteTemplatesChanged(string Tenant, int Version);
