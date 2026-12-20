using soft.square.net.Module.SiteTemplates;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UnitTests;

public class EditorRules
{
    private static SiteTemplateSet Server(TemplateEditor editor) => SiteTemplatesJson.Read(
        System.Text.Json.JsonSerializer.Serialize(new { templates = editor.ToSave(null).Templates },
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));

    [Fact]
    public void The_editors_lists_are_the_servers()
    {
        EditorLists.Kinds.ShouldBe(PageKinds.All);
        EditorLists.Types.ShouldBe(RegionTypes.All);
        EditorLists.Sources.ShouldBe(SourceKinds.All);
        foreach (var kind in PageKinds.All)
            EditorLists.AreasOf(kind).ShouldBe(PageKinds.WidgetAreasOf(kind), ignoreOrder: true);
    }

    [Theory]
    [InlineData("home")]
    [InlineData("section")]
    [InlineData("tag")]
    public void What_the_editor_starts_and_adds_is_valid(string kind)
    {
        var editor = new TemplateEditor();
        editor.Start(kind, sidebar: true);
        editor.Add(kind, editor.AddRow(kind), EditorLists.Posts);
        var row = editor.AddRow(kind);
        editor.Add(kind, row, EditorLists.Text).TextAr = "نص";
        editor.Add(kind, row, EditorLists.Posts);
        editor.Add(kind, row, EditorLists.Posts);
        editor.AddRow(kind); // an empty row is not sent

        row.Regions.Sum(r => r.Width).ShouldBe(12);
        editor.CanAdd(kind, row).ShouldBeFalse();
        Server(editor).Validate().ShouldBeEmpty();
    }

    [Fact]
    public void Only_what_a_block_takes_is_sent()
    {
        var editor = new TemplateEditor();
        editor.Start("home", sidebar: false);
        var region = editor.Add("home", editor.AddRow("home"), EditorLists.Posts);
        (region.Value, region.Area, region.TextAr, region.TitleAr) = ("left over", "home.sidebar", "left over", "  ");

        var sent = editor.ToSave("  note ").Templates!["home"].Rows!.ElementAt(1).Regions!.Single();

        (sent.Area, sent.Text, sent.Title, sent.Source!.Value).ShouldBe((null, null, null, null));
    }

    [Fact]
    public void The_preview_shows_a_post_once()
    {
        var editor = new TemplateEditor();
        editor.Start("home", sidebar: false);
        var top = editor.Add("home", editor.AddRow("home"), EditorLists.Posts);
        top.Limit = 2;
        editor.MoveRow("home", editor.Pages["home"][1], -1);
        PreviewPost[] posts = [new("a", "A"), new("b", "B"), new("c", "C")];

        var rows = editor.Preview("home", _ => posts);

        rows[0].Single().Posts.Select(p => p.Id).ShouldBe(["a", "b"]);
        rows[1].Single().Posts.Select(p => p.Id).ShouldBe(["c"]);

        editor.MoveRow("home", editor.Pages["home"][0], 1); // the page list takes the one post first
        var nothingLeft = editor.Preview("home", _ => [posts[0]]);
        nothingLeft[1].Single().Hidden.ShouldBeTrue();
    }
}
