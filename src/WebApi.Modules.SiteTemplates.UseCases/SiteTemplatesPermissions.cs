namespace soft.square.net.WebApi.Modules.SiteTemplates.UseCases;

/// <summary>The module's permissions; admins grant them per tenant.</summary>
public static class SiteTemplatesPermissions
{
    public const string Read = "sitetemplates.read";
    public const string Manage = "sitetemplates.manage";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "See the templates of the public site's pages."),
        new(Manage, "Change the templates of the public site's pages, see their history and restore an earlier version.")
    ];
}
