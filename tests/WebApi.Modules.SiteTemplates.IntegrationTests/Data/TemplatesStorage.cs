using soft.square.net.WebApi.Data;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;
using soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data;

namespace soft.square.net.WebApi.Modules.SiteTemplates.IntegrationTests.Data;

public sealed class TemplatesStorage : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 11, 20, 9, 0, 0, TimeSpan.Zero);
    private readonly SiteTemplatesDatabase _database = new();
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _database.Dispose();

    private static SiteTemplateSet Set(string id) => new()
    {
        Templates = new Dictionary<string, PageTemplate>
        {
            ["home"] = new() { Rows = [new() { Regions = [new() { Id = id, Type = RegionTypes.Main }] }] }
        }
    };

    [Fact]
    public async Task Saves_every_version_and_keeps_tenants_apart()
    {
        await using (var context = _database.For("acme"))
            await new EfRepository<TemplatesDocument>(context).AddAsync(TemplatesDocument.Create(Set("first"), "user-1", Now, null), Ct);
        await using (var context = _database.For("acme"))
        {
            var repository = new EfRepository<TemplatesDocument>(context);
            var document = (await repository.FirstOrDefaultAsync(new TrackedTemplatesSpec(), Ct))!;
            document.Save(1, Set("second"), "user-2", Now.AddMinutes(1), "again");
            await repository.UpdateAsync(document, Ct);
        }

        await using (var context = _database.For("acme"))
        {
            var history = new TemplatesHistory(context);
            var page = await history.ListAsync(1, 10, Ct);
            page.Total.ShouldBe(2);
            page.Items.Select(i => i.Version).ShouldBe([2, 1]);
            (await history.GetAsync(1, Ct))!.Templates["home"].Rows[0].Regions[0].Id.ShouldBe("first");
        }
        await using (var context = _database.For("globex"))
        {
            (await new TemplatesHistory(context).ListAsync(1, 10, Ct)).Total.ShouldBe(0);
            (await new EfRepository<TemplatesDocument>(context).FirstOrDefaultAsync(new CurrentTemplatesSpec(), Ct)).ShouldBeNull();
        }
    }
}
