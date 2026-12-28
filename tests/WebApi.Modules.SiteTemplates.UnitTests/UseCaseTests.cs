using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Public;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.UnitTests;

public class UseCaseTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private readonly IRepository<TemplatesDocument> _documents = Substitute.For<IRepository<TemplatesDocument>>();
    private readonly IAccessScopes _access = Substitute.For<IAccessScopes>();
    private readonly IIntegrationEvents _events = Substitute.For<IIntegrationEvents>();
    private readonly ITenantContext _tenant = Substitute.For<ITenantContext>();

    public UseCaseTests()
    {
        _access.UserId.Returns("user-1");
        _tenant.Required.Returns(new TenantInfo("acme", "acme", TenantStatus.Active, [], "", ""));
    }

    private SaveTemplatesHandler Save => new(_documents, _access, _events, _tenant, new TestClock());

    private void Stored(TemplatesDocument document)
    {
        _documents.FirstOrDefaultAsync(Arg.Any<TrackedTemplatesSpec>(), Arg.Any<CancellationToken>()).Returns(document);
    }

    [Fact]
    public async Task The_first_save_adds_version_1_and_tells_the_site()
    {
        var result = await Save.Handle(new SaveTemplatesCommand(0, Sample.Home(), null), Ct);

        result.Value.Version.ShouldBe(1);
        await _documents.Received(1).AddAsync(Arg.Any<TemplatesDocument>(), Arg.Any<CancellationToken>());
        _events.Received(1).Publish(SiteTemplatesEvents.Changed, new SiteTemplatesChanged("acme", 1), SiteTemplatesEvents.Subject);
    }

    [Fact]
    public async Task A_stale_save_is_a_conflict_and_nothing_is_written()
    {
        Stored(TemplatesDocument.Create(Sample.Home(), "user-2", TestClock.Start, null));

        var result = await Save.Handle(new SaveTemplatesCommand(0, Sample.Home(), null), Ct);

        result.Status.ShouldBe(ResultStatus.Conflict);
        await _documents.DidNotReceive().UpdateAsync(Arg.Any<TemplatesDocument>(), Arg.Any<CancellationToken>());
        _events.ReceivedCalls().ShouldBeEmpty();
    }

    [Fact]
    public async Task Invalid_templates_are_refused_with_every_problem()
    {
        var result = await Save.Handle(new SaveTemplatesCommand(0, Sample.Set("magazine", [Sample.Main()]), null), Ct);

        result.Status.ShouldBe(ResultStatus.Invalid);
        result.ValidationErrors.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task A_save_that_does_not_speak_of_sections_keeps_their_templates()
    {
        var sport = Sample.Set("sport", [Sample.Main()]).Templates;
        Stored(TemplatesDocument.Create(Sample.Home() with { Sections = sport }, "user-1", TestClock.Start, null));

        (await Save.Handle(new SaveTemplatesCommand(1, Sample.Home(), null, KeepSections: true), Ct)).Value.Sections!.Keys.ShouldBe(["sport"]);
        (await Save.Handle(new SaveTemplatesCommand(2, Sample.Home(), null), Ct)).Value.Sections!.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_restore_brings_the_sections_templates_back()
    {
        var old = Sample.Home() with { Sections = Sample.Set("sport", [Sample.Main()]).Templates };
        Stored(TemplatesDocument.Create(Sample.Home(), "user-1", TestClock.Start, null));
        var history = Substitute.For<ITemplatesHistory>();
        history.GetAsync(1, Arg.Any<CancellationToken>()).Returns(TemplatesDto.Of(1, old, TestClock.Start, "user-1"));

        var restored = await new RestoreTemplatesVersionHandler(_documents, history, _access, _events, _tenant, new TestClock())
            .Handle(new RestoreTemplatesVersionCommand(1), Ct);

        restored.Value.Sections!.Keys.ShouldBe(["sport"]);
    }

    [Fact]
    public async Task The_section_page_answers_with_the_sections_own_templates_too()
    {
        var sport = Sample.Set("sport", [Sample.Latest() with { Title = new Dictionary<string, string> { ["ar"] = "الأحدث" } }], [Sample.Main()]).Templates;
        var both = Sample.Set("section", [Sample.Main()]) with { Sections = sport };

        var page = (await Public(both, "section", "ar")).Value;
        page.Rows.Count.ShouldBe(1);
        page.Sections!["sport"][0].Regions.Single().Title.ShouldBe("الأحدث");
        // Without a default the others keep the built-in page.
        var alone = (await Public(new SiteTemplateSet { Sections = sport }, "section", "ar")).Value;
        (alone.Rows.Count, alone.Sections!.Count).ShouldBe((0, 1));
        (await Public(both, "tag", "ar")).Status.ShouldBe(ResultStatus.NotFound);
        (await Public(Sample.Set("section", [Sample.Main()]), "section", "ar")).Value.Sections.ShouldBeNull();
    }

    private static async Task<Result<PublicTemplate>> Public(SiteTemplateSet? saved, string? kind, string? lang)
    {
        var documents = Substitute.For<IReadRepository<TemplatesDocument>>();
        if (saved is not null)
            documents.FirstOrDefaultAsync(Arg.Any<CurrentTemplatesSpec>(), Arg.Any<CancellationToken>())
                .Returns(TemplatesDocument.Create(saved, "user-1", TestClock.Start, null));
        return await new GetPublicTemplateHandler(new TemplatesReader(documents)).Handle(new GetPublicTemplateQuery(kind, lang), Ct);
    }

    [Fact]
    public async Task No_template_is_not_found_and_an_unknown_kind_is_invalid()
    {
        (await Public(null, "home", "ar")).Status.ShouldBe(ResultStatus.NotFound);
        (await Public(Sample.Home(), "tag", "ar")).Status.ShouldBe(ResultStatus.NotFound);
        (await Public(null, "magazine", "ar")).Status.ShouldBe(ResultStatus.Invalid);
    }

    [Fact]
    public async Task The_public_template_speaks_the_asked_language()
    {
        var about = new Region
        {
            Id = "about", Type = RegionTypes.Text,
            Text = new Dictionary<string, string> { ["ar"] = "من نحن" }, Title = new Dictionary<string, string> { ["ar"] = "عنا" }
        };
        var saved = Sample.Set("home", [Sample.Main()], [about]);

        var arabic = (await Public(saved, "home", "ar-EG")).Value;
        arabic.Rows.Count.ShouldBe(2);
        arabic.Rows[1].Regions.Single().ShouldSatisfyAllConditions(r => r.Text.ShouldBe("من نحن"), r => r.Title.ShouldBe("عنا"));
        // Nothing to say in English: the region and its row are left out.
        (await Public(saved, "home", "en")).Value.Rows.Count.ShouldBe(1);
    }
}
