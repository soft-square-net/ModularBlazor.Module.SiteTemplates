using soft.square.net.ModularBlazor.Abstractions;
using soft.square.net.ModularBlazor.Abstractions.Shell;

// The admin pages of SiteTemplates: the editor of the public site's page templates, and the history of its versions with
// restore. Open to every signed-in user: the API decides (sitetemplates.read to look, sitetemplates.manage to change).
[assembly: ClientModule(Name = "SiteTemplates", Layout = "default", RoutePrefixes = new[] { "sitetemplates" },
    Dependencies = new[] { "WebApi.Modules.SiteTemplates.Client" }, Styles = new[] { "sitetemplates.css" })]

[assembly: MenuLink("sitetemplates", "Site templates", "sitetemplates", Icon = "layout-template", Order = 56)]
