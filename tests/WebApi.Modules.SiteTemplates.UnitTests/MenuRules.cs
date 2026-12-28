using soft.square.net.Module.SiteTemplates;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;
using Api = soft.square.net.WebApi.Modules.SiteTemplates.Client;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UnitTests;

/// <summary>The main menu: what may be saved, what the site is told, and the editor.</summary>
public class MenuRules
{
    private static readonly System.Text.Json.JsonSerializerOptions Web = new(System.Text.Json.JsonSerializerDefaults.Web);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static Dictionary<string, string> Words(string? ar, string? en = null)
    {
        var words = new Dictionary<string, string>();
        if (ar is not null) words["ar"] = ar;
        if (en is not null) words["en"] = en;
        return words;
    }

    private static SiteMenu Menu() => new()
    {
        Entries =
        [
            new() { Term = "sport", Title = Words("رياضة", "Sport"), Entries = [new() { Term = "football", Title = Words("كرة القدم") }] },
            new() { Term = "culture", Title = Words("ثقافة", "Culture") }
        ]
    };

    private static IReadOnlyList<string> Problems(params MenuEntry[] entries) => new SiteTemplateSet { Menu = new() { Entries = entries } }.Validate();

    [Fact]
    public void A_menu_is_valid_empty_or_with_two_levels_and_survives_storage()
    {
        new SiteTemplateSet { Menu = Menu() }.Validate().ShouldBeEmpty();
        Problems().ShouldBeEmpty();
        var stored = SiteTemplatesJson.Read(SiteTemplatesJson.Write(new SiteTemplateSet { Menu = Menu() })).Menu!;
        stored.Entries[0].Entries![0].Term.ShouldBe("football");
        SiteTemplatesJson.Read("""{"templates":{}}""").Menu.ShouldBeNull(); // what was saved before menus
    }

    [Fact]
    public void A_menu_refuses_what_the_site_could_not_show()
    {
        var title = Words("قسم");
        Problems(new MenuEntry { Term = "a/b", Title = title }).ShouldHaveSingleItem();
        Problems(new MenuEntry { Term = "..", Title = title }).ShouldHaveSingleItem();
        Problems(new MenuEntry { Term = "sport" }).ShouldHaveSingleItem();
        Problems(new MenuEntry { Term = "sport", Title = Words("<b>") }).ShouldHaveSingleItem();
        Problems(new MenuEntry { Term = "sport", Title = title, Entries = [new() { Term = "sport", Title = title }] }).ShouldHaveSingleItem();
        Problems([.. Enumerable.Range(0, 13).Select(n => new MenuEntry { Term = $"s{n}", Title = title })]).ShouldHaveSingleItem();
        Problems(new MenuEntry { Term = "sport", Title = title, Entries = [.. Enumerable.Range(0, 21).Select(n => new MenuSubEntry { Term = $"s{n}", Title = title })] })
            .ShouldHaveSingleItem();
    }

    [Fact]
    public async Task Each_save_keeps_the_other_half_of_the_document()
    {
        var documents = Substitute.For<IRepository<TemplatesDocument>>();
        var access = Substitute.For<IAccessScopes>();
        access.UserId.Returns("user-1");
        var tenant = Substitute.For<ITenantContext>();
        tenant.Required.Returns(new TenantInfo("acme", "acme", TenantStatus.Active, [], "", ""));
        var events = Substitute.For<IIntegrationEvents>();
        var document = TemplatesDocument.Create(Sample.Home(), "user-1", TestClock.Start, null);
        documents.FirstOrDefaultAsync(Arg.Any<TrackedTemplatesSpec>(), Arg.Any<CancellationToken>()).Returns(document);
        var saveMenu = new SaveMenuHandler(documents, access, events, tenant, new TestClock());

        var withMenu = await saveMenu.Handle(new SaveMenuCommand(1, Menu(), null), Ct);
        (withMenu.Value.Version, withMenu.Value.Templates.Keys.Single(), withMenu.Value.Menu!.Entries.Count).ShouldBe((2, "home", 2));
        events.Received(1).Publish(SiteTemplatesEvents.Changed, new SiteTemplatesChanged("acme", 2), SiteTemplatesEvents.Subject);

        var templates = await new SaveTemplatesHandler(documents, access, events, tenant, new TestClock()).Handle(new SaveTemplatesCommand(2, new SiteTemplateSet(), null), Ct);
        (templates.Value.Templates.Count, templates.Value.Menu!.Entries.Count).ShouldBe((0, 2));

        (await saveMenu.Handle(new SaveMenuCommand(2, null, null), Ct)).Status.ShouldBe(ResultStatus.Conflict);
        (await saveMenu.Handle(new SaveMenuCommand(3, null, null), Ct)).Value.Menu.ShouldBeNull();
    }

    private static async Task<Result<PublicMenu>> Public(SiteMenu? menu, string? lang)
    {
        var documents = Substitute.For<IReadRepository<TemplatesDocument>>();
        documents.FirstOrDefaultAsync(Arg.Any<CurrentTemplatesSpec>(), Arg.Any<CancellationToken>())
            .Returns(TemplatesDocument.Create(new SiteTemplateSet { Menu = menu }, "user-1", TestClock.Start, null));
        return await new GetPublicMenuHandler(new TemplatesReader(documents)).Handle(new GetPublicMenuQuery(lang), Ct);
    }

    [Fact]
    public async Task The_public_menu_speaks_the_asked_language_and_no_menu_is_not_found()
    {
        (await Public(null, "ar")).Status.ShouldBe(ResultStatus.NotFound);
        (await Public(Menu(), "ar-EG")).Value.Entries[0].Title.ShouldBe("رياضة");
        var english = (await Public(Menu(), "en")).Value.Entries[0];
        (english.Title, english.Entries.Single().Title).ShouldBe(("Sport", "كرة القدم")); // no English label: the one there is
        (await Public(new SiteMenu(), "ar")).Value.Entries.ShouldBeEmpty();
    }

    // ---- the editor ----

    private static readonly SectionTree Sections = new("en",
    [
        new(1, null, "local", "Local"), new(2, null, "economy", "Economy"), new(3, null, "sport", "Sport"), new(6, 3, "football", "Football"),
        new(7, 3, "tennis", "Tennis"), new(8, 6, "league", "League"), new(4, null, "culture", "Culture")
    ]);

    private static Api.TemplatesDto Dto(SiteMenu? menu, SiteTemplateSet? set = null) => System.Text.Json.JsonSerializer.Deserialize<Api.TemplatesDto>(
        System.Text.Json.JsonSerializer.Serialize(TemplatesDto.Of(5, (set ?? new()) with { Menu = menu }, null, null), Web), Web)!;

    private static SiteMenu? Server(MenuEditor editor) =>
        System.Text.Json.JsonSerializer.Deserialize<SiteMenu>(System.Text.Json.JsonSerializer.Serialize(editor.ToSave(null).Menu, Web), Web);

    private static MenuEditor Open(SiteMenu? menu, SectionTree? sections, SiteTemplateSet? set = null)
    {
        var editor = new MenuEditor();
        editor.Load(Dto(menu, set), sections);
        return editor;
    }

    [Fact]
    public void Without_a_menu_the_editor_starts_from_the_home_pages_sections()
    {
        var home = Sample.Set("home", [Sample.Main()], [new Region
        {
            Id = "culture", Type = RegionTypes.Posts, Source = new() { Kind = SourceKinds.Term, Value = "culture" }, Title = Words("ثقافة", "Culture")
        }]);
        var editor = Open(null, Sections, home);

        editor.Own.ShouldBeFalse();
        editor.ToSave(null).Menu.ShouldBeNull();
        editor.Rows.Select(r => (r.Term, r.Shown)).ShouldBe([("culture", true), ("local", false), ("economy", false), ("sport", false)]);
        editor.Rows[3].Children.Select(c => c.Term).ShouldBe(["football", "tennis"]);
        editor.Deeper.ShouldBe(1);
        editor.Own = true;
        Server(editor)!.Entries.Single().Title["ar"].ShouldBe("ثقافة");
    }

    [Fact]
    public void Going_back_shows_the_home_pages_sections_before_it_is_saved()
    {
        var home = Sample.Set("home", [Sample.Main()], [new Region
        {
            Id = "local", Type = RegionTypes.Posts, Source = new() { Kind = SourceKinds.Term, Value = "local" }, Title = Words("محليات", "Local")
        }]);
        var editor = Open(Menu(), Sections, home);
        editor.Shown.Select(r => r.Term).ShouldBe(["sport", "culture"]);

        editor.Own = false;
        editor.Shown.Select(r => r.Label("en")).ShouldBe(["Local"]);
        editor.Shown.Single().Children.ShouldBeEmpty();
        editor.ToSave(null).Menu.ShouldBeNull();

        editor.Own = true; // a change of mind: what was ticked is still there
        editor.Shown.Select(r => r.Term).ShouldBe(["sport", "culture"]);
    }

    [Fact]
    public void A_saved_menu_comes_back_as_it_was_saved()
    {
        var editor = Open(Menu(), Sections);

        editor.Own.ShouldBeTrue();
        editor.Rows.Select(r => r.Term).ShouldBe(["sport", "culture", "local", "economy"]);
        editor.Rows[0].Children.Select(c => (c.Term, c.Shown)).ShouldBe([("football", true), ("tennis", false)]);
        Server(editor)!.Entries.Select(e => e.Term).ShouldBe(["sport", "culture"]);
        Server(editor)!.Entries[0].Entries!.Single().Title.ShouldBe(Words("كرة القدم"));
        new SiteTemplateSet { Menu = Server(editor) }.Validate().ShouldBeEmpty();
    }

    [Fact]
    public void Ticking_a_sub_section_brings_its_section_and_order_is_kept_among_the_ticked()
    {
        var editor = Open(new SiteMenu { Entries = [Menu().Entries[1]] }, Sections);
        var sport = editor.Rows.Single(r => r.Term == "sport");
        var tennis = sport.Children.Single(c => c.Term == "tennis");

        editor.Show(tennis, true);
        sport.Shown.ShouldBeTrue();
        editor.Shown.Select(r => r.Term).ShouldBe(["culture", "sport"]);
        editor.CanMove(sport, 1).ShouldBeFalse(); // only unticked sections follow
        editor.Move(sport, -1);
        editor.Shown.Select(r => r.Term).ShouldBe(["sport", "culture"]);
        sport.Children.Select(c => c.Term).ShouldBe(["tennis", "football"]);
        tennis.TitleEn = " "; // a label left empty keeps the section's own name
        Server(editor)!.Entries[0].Entries!.Single().Title.ShouldBe(Words(null, "Tennis"));

        editor.Show(sport, false);
        Server(editor)!.Entries.Select(e => e.Term).ShouldBe(["culture"]);
    }

    [Fact]
    public void A_removed_section_is_marked_and_unreadable_sections_mark_nothing()
    {
        var gone = new SiteMenu { Entries = [new() { Term = "weather", Title = Words("طقس") }] };
        Open(gone, Sections).Rows[0].IsGone.ShouldBeTrue();
        var alone = Open(gone, null);
        alone.Rows.Single().IsGone.ShouldBeFalse();
        Server(alone)!.Entries.Single().Term.ShouldBe("weather");
    }
}
