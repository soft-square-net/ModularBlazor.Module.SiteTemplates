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
        EditorLists.Blocks.ShouldBe(ListBlocks.All);
        EditorLists.MaxRegionsPerRow.ShouldBe(SiteTemplateSet.MaxRegionsPerRow);
        foreach (var kind in PageKinds.All)
        {
            EditorLists.AreasOf(kind).ShouldBe(PageKinds.WidgetAreasOf(kind), ignoreOrder: true);
            EditorLists.SourcesOf(kind).ShouldBe(PageKinds.SourcesOf(kind));
        }
    }

    [Theory]
    [InlineData("home")]
    [InlineData("section")]
    [InlineData("tag")]
    [InlineData("author")]
    [InlineData("kind")]
    [InlineData("post")]
    public void What_the_editor_starts_and_adds_is_valid(string kind)
    {
        var editor = new TemplateEditor();
        editor.Start(kind, sidebar: true);
        editor.Add(kind, editor.AddRow(kind), EditorLists.Posts);
        var row = editor.AddRow(kind);
        editor.Add(kind, row, EditorLists.Text).TextAr = "نص";
        editor.Add(kind, row, EditorLists.Posts);
        editor.Add(kind, row, EditorLists.Posts);
        editor.Add(kind, row, EditorLists.Posts);
        editor.AddRow(kind); // an empty row is not sent

        row.Regions.Sum(r => r.Width).ShouldBe(12);
        editor.CanAdd(kind, row).ShouldBeFalse();
        Server(editor).Validate().ShouldBeEmpty();
    }

    [Fact]
    public void A_post_page_takes_no_view_of_its_article_and_an_author_page_no_widgets()
    {
        var editor = new TemplateEditor();
        editor.Start("post", sidebar: true);
        var article = editor.Pages["post"][0].Regions[0];
        (article.Display, article.Limit) = ("card", 5);

        var sent = editor.ToSave(null).Templates!["post"].Rows!.First().Regions!.First();

        (sent.Display, sent.Limit).ShouldBe((null, null));
        EditorLists.TypesOf("author").ShouldNotContain(EditorLists.Widgets);
        var server = SiteTemplatesJson.Read("""{"templates":{"author":{"rows":[{"regions":[{"id":"main-1","type":"main","width":8},{"id":"w","type":"widgets","width":4,"area":"home.sidebar"}]}]},"post":{"rows":[{"regions":[{"id":"main-1","type":"main","limit":5}]}]}}}""");
        server.Validate().ShouldBe(["author: region 'w': this page has no widget areas.", "post: region 'main-1': the article takes no view or number of posts."]);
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
    public void The_pages_own_posts_are_sent_without_a_value()
    {
        var editor = new TemplateEditor();
        editor.Start("section", sidebar: false);
        var region = editor.Add("section", editor.AddRow("section"), EditorLists.Posts);
        (region.Source, region.Value) = (EditorLists.Page, "left over");

        var sent = editor.ToSave(null).Templates!["section"].Rows!.ElementAt(1).Regions!.Single();

        (sent.Source!.Kind, sent.Source.Value).ShouldBe(("page", null));
        Server(editor).Validate().ShouldBeEmpty();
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

    [Fact]
    public void A_layout_is_kept_for_a_list_and_checked()
    {
        var editor = new TemplateEditor();
        editor.Start("home", sidebar: false);
        var region = editor.Add("home", editor.AddRow("home"), EditorLists.Posts);
        region.Block = "lead";
        editor.ToSave(null).Templates!["home"].Rows!.ElementAt(1).Regions!.Single().Block.ShouldBe("lead");
        region.Block = "";
        editor.ToSave(null).Templates!["home"].Rows!.ElementAt(1).Regions!.Single().Block.ShouldBeNull();

        SiteTemplatesJson.Read("""{"templates":{"home":{"rows":[{"regions":[{"id":"main-1","type":"main","block":"cards","width":8},{"id":"t","type":"text","width":4,"block":"lead","text":{"en":"Hi"}}]},{"regions":[{"id":"p","type":"posts","block":"wall","source":{"kind":"latest"}}]}]}}}""")
            .Validate().ShouldBe(["home: region 't': only a list takes a layout.",
                "home: region 'p': the layout is one of lead, list, digest, cards, feature, carousel, reel."]);
    }
}
