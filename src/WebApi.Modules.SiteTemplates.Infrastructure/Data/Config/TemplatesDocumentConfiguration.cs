using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using soft.square.net.WebApi.Modules.SiteTemplates.Core.Templates;

namespace soft.square.net.WebApi.Modules.SiteTemplates.Infrastructure.Data.Config;

/// <summary>
/// <c>documents</c>: one row per tenant, the current templates. <c>document_versions</c>: every saved version, written
/// once. The templates are JSON text (unbounded), read and written whole.
/// </summary>
public sealed class TemplatesDocumentConfiguration : IEntityTypeConfiguration<TemplatesDocument>
{
    public void Configure(EntityTypeBuilder<TemplatesDocument> document)
    {
        document.ToTable("documents");
        document.HasIndex(d => d.TenantId).IsUnique();
        document.Property(d => d.Version).IsConcurrencyToken();
        document.Property(d => d.Document).IsRequired();
        document.Property(d => d.UpdatedBy).HasMaxLength(DataSchemaConstants.UserIdLength);
        document.Ignore(d => d.Versions);
        document.HasMany<TemplatesDocumentVersion>("_versions").WithOne().HasForeignKey(v => v.DocumentId).OnDelete(DeleteBehavior.Cascade);
        document.Navigation("_versions").UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

public sealed class TemplatesDocumentVersionConfiguration : IEntityTypeConfiguration<TemplatesDocumentVersion>
{
    public void Configure(EntityTypeBuilder<TemplatesDocumentVersion> version)
    {
        version.ToTable("document_versions");
        version.HasIndex(v => new { v.TenantId, v.Number }).IsUnique();
        version.Property(v => v.Document).IsRequired();
        version.Property(v => v.SavedBy).HasMaxLength(DataSchemaConstants.UserIdLength);
        version.Property(v => v.Comment).HasMaxLength(TemplatesDocument.CommentMaxLength);
    }
}

/// <summary>Column sizes shared by the mappings.</summary>
public static class DataSchemaConstants
{
    /// <summary>A user id (the token's <c>sub</c>).</summary>
    public const int UserIdLength = 128;
}
