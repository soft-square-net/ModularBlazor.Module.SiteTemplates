using soft.square.net.Module.SiteTemplates;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UnitTests;

public class EditorRules
{
    private static SiteTemplateSet Server(TemplateEditor editor) => SiteTemplatesJson.Read(
        System.Text.Json.JsonSerializer.Serialize(new { templates = editor.ToSave(null).Templates, sections = editor.ToSave(null).Sections },
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));

    [Fact]
    public void The_editors_lists_are_the_servers()
    {
        EditorLists.Kinds.ShouldBe(PageKinds.All);
        EditorLists.Types.ShouldBe(RegionTypes.All);
        EditorLists.Sources.ShouldBe(SourceKinds.All);
        EditorLists.Blocks.ShouldBe(ListBlocks.All);
        EditorLists.MaxSections.ShouldBe(SiteTemplateSet.MaxSections);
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
    public void A_sections_own_template_starts_as_a_copy_of_the_default_and_goes_its_own_way()
    {
        var editor = new TemplateEditor();
        editor.Start(EditorLists.Section, sidebar: true);
        editor.Pages[EditorLists.Section][0].Regions[0].Block = "cards";
        editor.Customize("sport");
        var sport = EditorLists.PageOf("sport");

        editor.Pages[sport][0].Regions[0].Block.ShouldBe("cards");
        editor.Pages[sport][0].Regions[1].Area.ShouldBe("section.sidebar");
        editor.Pages[sport][0].Regions[0].Block = "list";
        editor.Add(sport, editor.AddRow(sport), EditorLists.Posts).Source = EditorLists.Page;
        editor.Pages[EditorLists.Section][0].Regions[0].Block.ShouldBe("cards");

        var saved = Server(editor);
        saved.Validate().ShouldBeEmpty();
        saved.Templates.Keys.ShouldBe(["section"]);
        saved.Sections["sport"].Rows.Count.ShouldBe(2);
        saved.Sections["sport"].Rows[0].Regions[0].Block.ShouldBe("list");

        // The preview of a section's own list reads that section.
        EditorLists.PreviewSource(sport, editor.Pages[sport][1].Regions[0], "sport").ShouldBe((EditorLists.Term, "sport"));
        editor.RemoveTemplate(sport);
        Server(editor).Sections.ShouldBeEmpty();
    }

    [Fact]
    public void Sections_templates_come_back_as_saved()
    {
        var dto = System.Text.Json.JsonSerializer.Deserialize<soft.square.net.WebApi.Modules.SiteTemplates.Client.TemplatesDto>(
            """{"version":3,"templates":{},"sections":{"sport":{"rows":[{"regions":[{"id":"main","type":"main","width":12,"title":null}]}]}}}""",
            new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        var editor = new TemplateEditor();
        editor.Load(dto);

        editor.Sections.ShouldBe(["sport"]);
        editor.Has(EditorLists.Section).ShouldBeFalse();
        Server(editor).Sections["sport"].Rows[0].Regions[0].Id.ShouldBe("main");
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

    [Theory]
    [InlineData("section", "term", "culture")]
    [InlineData("tag", "concept", "culture")]
    [InlineData("author", "author", "culture")]
    [InlineData("kind", "kind", "culture")]
    [InlineData("home", "latest", null)]
    public void The_preview_reads_the_pages_own_posts_from_its_subject(string kind, string source, string? value)
    {
        EditorLists.PreviewSource(kind, new RegionModel { Type = "main" }, "culture").ShouldBe((source, value));
        if (value is not null) EditorLists.PreviewSource(kind, new RegionModel { Source = "page" }, "culture").ShouldBe((source, value));
        EditorLists.PreviewSource(kind, new RegionModel { Source = "latest" }, "culture").ShouldBe(("latest", null));
        EditorLists.PreviewSource(kind, new RegionModel { Source = "term", Value = "sport" }, "culture").ShouldBe(("term", "sport"));
    }

    [Fact]
    public void A_section_preview_fills_its_blocks_as_the_site_does()
    {
        var editor = new TemplateEditor();
        editor.Start("section", sidebar: false);
        var top = editor.AddRow("section");
        var beside = editor.Add("section", top, EditorLists.Posts);
        (beside.Source, beside.Block, beside.Limit) = ("page", "digest", 2);
        var lead = editor.Add("section", top, EditorLists.Posts);
        (lead.Source, lead.Block, lead.Limit) = ("page", "lead", 1);
        editor.MoveRow("section", top, -1);
        editor.Add("section", editor.AddRow("section"), EditorLists.Posts).Limit = 2; // the latest posts
        PreviewPost[] own = [new("a", "A"), new("b", "B", Picture: true), new("c", "C"), new("d", "D", Picture: true)];
        PreviewPost[] latest = [new("x", "X"), new("a", "A"), new("y", "Y")];

        var rows = editor.Preview("section", r => r.Type == "main" || r.Source == "page" ? own : latest);

        string Ids(int row, int cell) => string.Concat(rows[row][cell].Posts.Select(p => p.Id));
        Ids(0, 1).ShouldBe("b"); // the lead picks first, a story with a picture, wherever its column is
        Ids(0, 0).ShouldBe("da");
        Ids(1, 0).ShouldBe("c");
        Ids(2, 0).ShouldBe("xy");
        rows.SelectMany(r => r).ShouldAllBe(c => !c.Hidden);
    }

    [Fact]
    public void The_pages_own_posts_stop_at_its_first_page()
    {
        var editor = new TemplateEditor();
        editor.Start("section", sidebar: false);
        editor.Pages["section"][0].Regions[0].Limit = 2;
        var more = editor.Add("section", editor.AddRow("section"), EditorLists.Posts);
        more.Source = "page";

        var rows = editor.Preview("section", _ => [new("a", "A"), new("b", "B"), new("c", "C")]);

        rows[1].Single().Hidden.ShouldBeTrue(); // c is on the section's second page
        (more.Source, more.Block) = ("term", "cards");
        editor.Preview("section", _ => [new("a", "A")])[1].Single().Posts.Single().Id.ShouldBe("a"); // a section's block repeats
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
