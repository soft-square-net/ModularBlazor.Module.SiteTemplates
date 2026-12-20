using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Modules.SiteTemplates.UseCases.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data;

/// <summary><see cref="ITemplatesHistory"/> over <c>document_versions</c>; a list reads only the summary columns.</summary>
public sealed class TemplatesHistory(SiteTemplatesDbContext db) : ITemplatesHistory
{
    public async Task<TemplatesVersionPage> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        var versions = db.DocumentVersions.AsNoTracking();
        var total = await versions.CountAsync(ct);
        var items = await versions.OrderByDescending(v => v.Number)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(v => new TemplatesVersionSummary(v.Number, v.SavedBy, v.SavedAt, v.Comment))
            .ToListAsync(ct);
        return new TemplatesVersionPage(items, page, pageSize, total);
    }

    public async Task<TemplatesDto?> GetAsync(int version, CancellationToken ct)
    {
        var found = await db.DocumentVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Number == version, ct);
        return found is null ? null : TemplatesDto.Of(found.Number, found.Read(), found.SavedAt, found.SavedBy);
    }
}
