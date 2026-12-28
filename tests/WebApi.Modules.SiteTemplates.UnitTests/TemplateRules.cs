using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UnitTests;

internal static class Sample
{
    public static Region Main(int width = 12) => new() { Id = "main", Type = RegionTypes.Main, Width = width };

    public static Region Latest(string id = "latest", int width = 12) =>
        new() { Id = id, Type = RegionTypes.Posts, Width = width, Source = new() { Kind = SourceKinds.Latest } };

    public static SiteTemplateSet Set(string kind, params Region[][] rows) => new()
    {
        Templates = new Dictionary<string, PageTemplate>
        {
            [kind] = new() { Rows = [.. rows.Select(r => new TemplateRow { Regions = r })] }
        }
    };

    public static SiteTemplateSet Home() => Set("home", [Latest("hero")], [Main(8),
        new() { Id = "side", Type = RegionTypes.Widgets, Width = 4, Area = "home.sidebar" }]);
}

public class TemplateRules
{
    [Fact]
    public void A_full_template_and_no_template_are_both_valid()
    {
        Sample.Home().Validate().ShouldBeEmpty();
        new SiteTemplateSet().Validate().ShouldBeEmpty();
    }

    [Fact]
    public void Only_the_known_page_kinds() =>
        Sample.Set("magazine", [Sample.Main()]).Validate().ShouldHaveSingleItem().ShouldContain("not a page kind");

    [Fact]
    public void A_section_has_its_own_template_by_the_rules_of_a_section_page()
    {
        static SiteTemplateSet Of(string section, params Region[] row) => new() { Sections = Sample.Set(section, row).Templates };
        var side = new Region { Id = "side", Type = RegionTypes.Widgets, Width = 4, Area = "section.sidebar" };

        Of("sport", Sample.Main(8), side).Validate().ShouldBeEmpty();
        Of("sport", Sample.Main(8), side with { Area = "home.sidebar" }).Validate().ShouldHaveSingleItem().ShouldStartWith("section 'sport': region 'side'");
        Of("a/b", Sample.Main()).Validate().ShouldHaveSingleItem().ShouldContain("name the section");
        new SiteTemplateSet
        {
            Sections = Enumerable.Range(1, SiteTemplateSet.MaxSections + 1).ToDictionary(i => $"s{i}", _ => new PageTemplate { Rows = [new() { Regions = [Sample.Main()] }] })
        }.Validate().ShouldHaveSingleItem().ShouldContain("at most 40 sections");
        // Stored before sections had their own: none.
        SiteTemplatesJson.Read("""{"templates":{}}""").Sections.ShouldBeEmpty();
    }

    [Fact]
    public void Exactly_one_main_region()
    {
        Sample.Set("home", [Sample.Latest()]).Validate().ShouldHaveSingleItem().ShouldContain("exactly one main");
        Sample.Set("home", [Sample.Main()], [new() { Id = "second", Type = RegionTypes.Main }]).Validate()
            .ShouldHaveSingleItem().ShouldContain("exactly one main");
    }

    [Fact]
    public void Rows_and_regions_have_limits()
    {
        Sample.Set("home").Validate().ShouldHaveSingleItem().ShouldContain("needs rows");
        Sample.Set("home", [Sample.Main(8), Sample.Latest("a", 8)]).Validate().ShouldHaveSingleItem().ShouldContain("add up to");
        Sample.Set("home", [Sample.Main(3), Sample.Latest("a", 3), Sample.Latest("b", 2), Sample.Latest("c", 2), Sample.Latest("d", 2)]).Validate()
            .ShouldHaveSingleItem().ShouldContain("at most 4 regions");
        var many = Enumerable.Range(1, 12).Select(i => new[] { Sample.Latest($"l{i}") }).Prepend([Sample.Main()]).ToArray();
        var problems = Sample.Set("home", many).Validate();
        problems.ShouldContain(p => p.Contains("at most 12 rows"));
        problems.ShouldContain(p => p.Contains("at most 12 regions"));
    }

    [Theory]
    [InlineData("Hero", "lowercase")]
    [InlineData("main", "used twice")]
    public void Ids_are_keys_used_once(string id, string expected) =>
        Sample.Set("home", [Sample.Main()], [Sample.Latest(id)]).Validate().ShouldHaveSingleItem().ShouldContain(expected);

    public static TheoryData<Region, string> Wrong => new()
    {
        { new() { Id = "x", Type = "carousel" }, "not a region type" },
        { Sample.Latest("x") with { Display = "Big Card" }, "view" },
        { Sample.Latest("x") with { Limit = 21 }, "1 to 20" },
        { Sample.Latest("x") with { Source = null }, "choose a source" },
        { Sample.Latest("x") with { Source = new() { Kind = "latest", Value = "news" } }, "no value" },
        { Sample.Latest("x") with { Source = new() { Kind = "term" } }, "name the term" },
        { Sample.Latest("x") with { Source = new() { Kind = "term", Value = "a/b" } }, "name the term" },
        { Sample.Latest("x") with { Source = new() { Kind = "term", Value = ".." } }, "name the term" },
        { Sample.Latest("x") with { Area = "home.sidebar" }, "takes an area" },
        { new() { Id = "x", Type = "widgets", Area = "tag.sidebar" }, "the area is one of" },
        { new() { Id = "x", Type = "widgets", Area = "home.sidebar", Limit = 3 }, "only a list" },
        { new() { Id = "x", Type = "text" }, "write its text" },
        { new() { Id = "x", Type = "text", Text = Words("en", "<b>hi</b>") }, "plain text" },
        { new() { Id = "x", Type = "text", Text = Words("English", "hi") }, "language code" },
        { new() { Id = "x", Type = "widgets", Area = "home.sidebar", Title = Words("en", "Side") }, "take a title" }
    };

    [Theory]
    [MemberData(nameof(Wrong))]
    public void A_region_takes_only_what_its_type_needs(Region region, string expected) =>
        Sample.Set("home", [Sample.Main()], [region]).Validate().ShouldHaveSingleItem().ShouldContain(expected);

    [Theory]
    [InlineData("section", true)]
    [InlineData("tag", true)]
    [InlineData("author", true)]
    [InlineData("kind", true)]
    [InlineData("home", false)]
    [InlineData("post", false)]
    public void Only_a_page_about_something_has_posts_of_its_own(string kind, bool valid)
    {
        SiteTemplateSet Page(string? value = null) => Sample.Set(kind, [Sample.Latest("lead") with { Source = new() { Kind = "page", Value = value } }], [Sample.Main()]);

        if (!valid)
        {
            Page().Validate().ShouldHaveSingleItem().ShouldContain("choose a source (latest, term, kind, concept)");
            return;
        }
        Page().Validate().ShouldBeEmpty();
        Page("sport").Validate().ShouldHaveSingleItem().ShouldContain("no value");
    }

    [Fact]
    public void A_widget_area_is_placed_once()
    {
        Region Side(string id) => new() { Id = id, Type = RegionTypes.Widgets, Width = 6, Area = "home.sidebar" };
        Sample.Set("home", [Sample.Main()], [Side("a"), Side("b")]).Validate().ShouldHaveSingleItem().ShouldContain("placed twice");
    }

    [Fact]
    public void Saving_counts_versions_and_refuses_a_stale_one()
    {
        var now = TestClock.Start;
        var document = TemplatesDocument.Create(Sample.Home(), "user-1", now, "  first ");

        document.Version.ShouldBe(1);
        document.Versions.Single().Comment.ShouldBe("first");
        document.Read().Templates["home"].Rows.Count.ShouldBe(2);
        Should.Throw<DomainException>(() => document.Save(0, Sample.Home(), "user-2", now, null));
        document.Save(1, new SiteTemplateSet(), "user-2", now, null).Number.ShouldBe(2);
        Should.Throw<DomainException>(() => document.Save(2, Sample.Set("home"), "user-2", now, null));
    }

    private static Dictionary<string, string> Words(string language, string value) => new() { [language] = value };
}
