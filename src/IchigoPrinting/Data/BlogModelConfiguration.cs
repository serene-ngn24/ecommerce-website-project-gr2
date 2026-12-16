using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Data;

internal static class BlogModelConfiguration
{
    internal static void ConfigureBlogSchema(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<BlogEntry>(entity =>
        {
            entity.ToTable("BlogPosts", table =>
            {
                table.HasCheckConstraint("CK_BlogPosts_BooleanValues", "Featured IN (0, 1) AND IsDeleted IN (0, 1)");
                table.HasCheckConstraint("CK_BlogPosts_PublishedMetadata", "Status <> 'published' OR (Author IS NOT NULL AND length(trim(Author)) > 0 AND PublishedAt IS NOT NULL)");
                table.HasCheckConstraint("CK_BlogPosts_RequiredText", "length(trim(Slug)) BETWEEN 1 AND 160 AND Slug = lower(Slug) AND length(trim(Title)) > 0 AND length(trim(SeoTitle)) > 0 AND length(trim(MetaDescription)) > 0 AND length(trim(Excerpt)) > 0 AND length(trim(Markdown)) > 0");
                table.HasCheckConstraint("CK_BlogPosts_Status", "Status IN ('draft', 'published')");
            });
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.Slug).IsUnique();
            entity.HasIndex(p => new { p.IsDeleted, p.Status, p.PublishedAt });
            entity.Property(p => p.Status).HasDefaultValue("draft");
            entity.Property(p => p.Featured).HasDefaultValue(false);
            entity.Property(p => p.IsDeleted).HasDefaultValue(false);
            entity.HasOne(p => p.CatalogLink).WithOne().HasForeignKey<BlogCatalogLinkEntry>(p => p.BlogPostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(p => p.Images).WithOne().HasForeignKey(p => p.BlogPostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(p => p.Relations).WithOne().HasForeignKey(p => p.BlogPostId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(p => p.Sources).WithOne().HasForeignKey(p => p.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<BlogCatalogLinkEntry>(entity =>
        {
            entity.ToTable("BlogCatalogLinks", table => table.HasCheckConstraint("CK_BlogCatalogLinks_RequiredText", "length(trim(CategorySlug)) > 0 AND length(trim(Label)) > 0"));
            entity.HasKey(p => p.BlogPostId);
            entity.Property(p => p.BlogPostId).ValueGeneratedNever();
        });
        modelBuilder.Entity<BlogPostImageEntry>(entity =>
        {
            entity.ToTable("BlogPostImages", table => table.HasCheckConstraint("CK_BlogPostImages_RequiredText", "length(trim(File)) > 0 AND length(trim(Source)) > 0 AND length(trim(Alt)) > 0 AND length(trim(Caption)) > 0 AND Position >= 0"));
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => new { p.BlogPostId, p.Position }).IsUnique();
        });
        modelBuilder.Entity<BlogPostRelationEntry>(entity =>
        {
            entity.ToTable("BlogPostRelations", table =>
            {
                table.HasCheckConstraint("CK_BlogPostRelations_NotSelf", "BlogPostId <> RelatedBlogPostId");
                table.HasCheckConstraint("CK_BlogPostRelations_Position", "Position >= 0");
            });
            entity.HasKey(p => new { p.BlogPostId, p.RelatedBlogPostId });
            entity.HasIndex(p => new { p.BlogPostId, p.Position }).IsUnique();
            entity.HasIndex(p => p.RelatedBlogPostId);
            entity.HasOne(p => p.RelatedBlogPost).WithMany().HasForeignKey(p => p.RelatedBlogPostId).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<BlogPostSourceEntry>(entity =>
        {
            entity.ToTable("BlogPostSources", table => table.HasCheckConstraint("CK_BlogPostSources_RequiredText", "length(trim(Label)) > 0 AND length(trim(Url)) > 0 AND Position >= 0"));
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => new { p.BlogPostId, p.Position }).IsUnique();
        });
    }
}
