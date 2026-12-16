namespace IchigoPrinting.Models;

public sealed class BlogEntry
{
    public int Id { get; set; }
    public string Slug { get; set; } = "";
    public string Title { get; set; } = "";
    public string SeoTitle { get; set; } = "";
    public string MetaDescription { get; set; } = "";
    public string Excerpt { get; set; } = "";
    public string TargetQuery { get; set; } = "";
    public string? Author { get; set; }
    public string Status { get; set; } = "draft";
    public DateOnly? PublishedAt { get; set; }
    public bool Featured { get; set; }
    public string Markdown { get; set; } = "";
    public string? CoverImage { get; set; }
    public string? CoverImageBrief { get; set; }
    public string? SuggestedAlt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public BlogCatalogLinkEntry? CatalogLink { get; set; }
    public List<BlogPostImageEntry> Images { get; set; } = [];
    public List<BlogPostRelationEntry> Relations { get; set; } = [];
    public List<BlogPostSourceEntry> Sources { get; set; } = [];
}

public sealed class BlogCatalogLinkEntry
{
    public int BlogPostId { get; set; }
    public string CategorySlug { get; set; } = "";
    public string Label { get; set; } = "";
    public string? Keyword { get; set; }
}

public sealed class BlogPostImageEntry
{
    public int Id { get; set; }
    public int BlogPostId { get; set; }
    public string File { get; set; } = "";
    public string Source { get; set; } = "";
    public string Alt { get; set; } = "";
    public string Caption { get; set; } = "";
    public string? Credit { get; set; }
    public string? License { get; set; }
    public string? LicenseUrl { get; set; }
    public int Position { get; set; }
}

public sealed class BlogPostRelationEntry
{
    public int BlogPostId { get; set; }
    public int RelatedBlogPostId { get; set; }
    public int Position { get; set; }
    public BlogEntry RelatedBlogPost { get; set; } = null!;
}

public sealed class BlogPostSourceEntry
{
    public int Id { get; set; }
    public int BlogPostId { get; set; }
    public string Label { get; set; } = "";
    public string Url { get; set; } = "";
    public int Position { get; set; }
}
