using System.IO.Compression;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text.RegularExpressions;
using Markdig;
using Markdig.Extensions.Tables;
using Markdig.Renderers;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace IchigoPrinting.Services;

public sealed partial class BlogPosts(AppDbContext db, IWebHostEnvironment environment)
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();
    private static readonly IDeserializer FrontMatter = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties().Build();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    // All web requests read the relational SQLite tables; files are only legacy import input.
    public async Task<IReadOnlyList<BlogPost>> ListAsync(bool preview, CancellationToken ct = default)
    {
        var query = db.BlogPosts.AsNoTracking().Where(post => !post.IsDeleted);
        if (!preview)
            query = query.Where(post => post.Status == "published" && post.PublishedAt != null && post.Author != null && post.Author != "");
        var rows = await query.Include(p => p.Images).Include(p => p.CatalogLink)
            .Include(p => p.Relations).ThenInclude(r => r.RelatedBlogPost)
            .AsSplitQuery().OrderByDescending(p => p.Featured)
            .ThenByDescending(p => p.PublishedAt).ThenBy(p => p.Slug).ToListAsync(ct);
        return rows.Select(ToPost).ToList();
    }

    public static BlogPost ToPost(BlogEntry entry)
    {
        var photos = entry.Images.OrderBy(i => i.File == entry.CoverImage ? 0 : 1).ThenBy(i => i.Position)
            .Select(i => new BlogPhoto(i.File, i.Source, i.Alt, i.Caption, i.Credit, i.License, i.LicenseUrl)).ToList();
        return new BlogPost(entry.Slug, entry.Title, entry.SeoTitle, entry.MetaDescription, entry.Excerpt,
            entry.Author, entry.Status, entry.PublishedAt, entry.Featured,
            entry.Relations.OrderBy(r => r.Position).Where(r => r.RelatedBlogPost != null && !r.RelatedBlogPost.IsDeleted)
                .Select(r => r.RelatedBlogPost.Slug).ToList(), entry.Markdown, photos)
        {
            CatalogLink = entry.CatalogLink is { } link ? new BlogCatalogLink(link.CategorySlug, link.Label, link.Keyword) : null
        };
    }

    private static BlogEntry ToEntry(BlogPost post, BlogMetadata metadata) => new()
    {
        Slug = post.Slug, Title = post.Title, SeoTitle = post.SeoTitle,
        MetaDescription = post.MetaDescription, Excerpt = post.Excerpt, Author = post.Author,
        Status = post.Status, PublishedAt = post.PublishedAt, Featured = post.Featured, Markdown = post.Markdown,
        TargetQuery = metadata.TargetQuery ?? "", CoverImage = metadata.CoverImage,
        CoverImageBrief = metadata.CoverImageBrief, SuggestedAlt = metadata.SuggestedAlt,
        CreatedAt = DateTime.UtcNow,
        Sources = (metadata.Sources ?? []).Where(s => !string.IsNullOrWhiteSpace(s.Label) && !string.IsNullOrWhiteSpace(s.Url))
            .Select((s, i) => new BlogPostSourceEntry { Label = s.Label, Url = s.Url, Position = i }).ToList(),
        Images = post.Photos.Select((p, i) => new BlogPostImageEntry
        {
            File = p.File, Source = p.Source, Alt = p.Alt, Caption = p.Caption, Credit = p.Credit,
            License = p.License, LicenseUrl = p.LicenseUrl, Position = i
        }).ToList(),
        CatalogLink = post.CatalogLink is { } link ? new BlogCatalogLinkEntry
        { CategorySlug = link.Category, Label = link.Label, Keyword = link.Keyword } : null
    };

    private static BlogMetadata ReadMetadata(string markdown)
    {
        var boundary = FrontMatterPattern().Match(markdown);
        if (!boundary.Success) throw new InvalidDataException("Missing YAML front matter.");
        return FrontMatter.Deserialize<BlogMetadata>(boundary.Groups[1].Value)
            ?? throw new InvalidDataException("Missing blog metadata.");
    }

    // Existing slugs, including soft-deleted posts, are deliberately never overwritten or revived.
    public async Task SeedLegacyAsync(TextWriter output, CancellationToken ct = default)
    {
        var directory = Path.Combine(environment.ContentRootPath, "Content", "Blog");
        if (!Directory.Exists(directory)) throw new DirectoryNotFoundException(directory);
        var photos = JsonSerializer.Deserialize<Dictionary<string, BlogPhoto[]>>(
            await File.ReadAllTextAsync(Path.Combine(directory, "photos.json"), ct), JsonOptions) ?? [];
        var links = JsonSerializer.Deserialize<Dictionary<string, BlogCatalogLink>>(
            await File.ReadAllTextAsync(Path.Combine(directory, "catalog-links.json"), ct), JsonOptions) ?? [];
        var imports = new List<(BlogPost Post, BlogMetadata Metadata)>();
        foreach (var file in Directory.EnumerateFiles(directory, "*.md").Order(StringComparer.Ordinal))
        {
            var markdown = await File.ReadAllTextAsync(file, ct);
            var post = Parse(markdown);
            imports.Add((post with { Photos = photos.GetValueOrDefault(post.Slug) ?? [], CatalogLink = links.GetValueOrDefault(post.Slug) }, ReadMetadata(markdown)));
        }
        await InsertMissingAsync(imports, output, ct);
    }

    private async Task InsertMissingAsync(List<(BlogPost Post, BlogMetadata Metadata)> imports, TextWriter output, CancellationToken ct)
    {
        if (imports.Count == 0 || imports.Select(p => p.Post.Slug).Distinct().Count() != imports.Count)
            throw new InvalidDataException("Missing or duplicate blog posts.");
        foreach (var (post, _) in imports)
            if (post.Slug.Length > 160 || post.Slug is "preview" or "admin-preview" ||
                string.IsNullOrWhiteSpace(post.Excerpt) || string.IsNullOrWhiteSpace(post.Markdown) ||
                (post.Status == "published" && !post.IsPublished))
                throw new InvalidDataException($"Invalid blog post: {post.Slug}");
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var existing = await db.BlogPosts.ToDictionaryAsync(p => p.Slug, ct);
        var added = new List<(BlogPost Post, BlogEntry Entry)>();
        foreach (var (post, metadata) in imports)
        {
            if (existing.ContainsKey(post.Slug)) continue;
            var entry = ToEntry(post, metadata);
            db.BlogPosts.Add(entry);
            existing.Add(entry.Slug, entry);
            added.Add((post, entry));
        }
        await db.SaveChangesAsync(ct);
        foreach (var (post, entry) in added)
        {
            var position = 0;
            foreach (var slug in (post.RelatedSlugs ?? []).Distinct(StringComparer.Ordinal))
                if (slug != entry.Slug && existing.TryGetValue(slug, out var related) && !related.IsDeleted)
                    entry.Relations.Add(new BlogPostRelationEntry { RelatedBlogPostId = related.Id, Position = position++ });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        output.WriteLine($"Imported {added.Count} blog posts into SQLite (existing posts unchanged).");
    }

    public static BlogArticle Render(BlogPost post, IReadOnlyList<BlogPost> visible, string pathBase, bool preview, bool adminPreview = false)
    {
        var document = Markdown.Parse(post.Markdown, Pipeline);
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (link.Url is { } url && url.StartsWith("/Blog/", StringComparison.OrdinalIgnoreCase) && SlugPattern().IsMatch(url[6..]))
                link.Url = pathBase + (adminPreview ? "/Blog/admin-preview/" : preview ? "/Blog/preview/" : "/Blog/") + url[6..];
            else if (link.Url is { } href && !href.StartsWith('#') &&
                (!Uri.TryCreate(href, UriKind.Absolute, out var absolute) || absolute.Scheme is not ("https" or "http")))
                link.Url = "#";
        }

        var sections = new List<BlogSection>();
        var headings = new List<BlogHeading>();
        using var writer = new StringWriter();
        var renderer = new HtmlRenderer(writer);
        Pipeline.Setup(renderer);
        var index = 0;
        foreach (var block in document)
        {
            if (block is HeadingBlock heading && heading.Level <= 2)
            {
                sections.Add(new(writer.ToString(), index == 0 ? null : post.Photos.ElementAtOrDefault(index)));
                writer.GetStringBuilder().Clear();
                index++;
                var label = string.Concat(heading.Inline?.Descendants<LiteralInline>().Select(inline => inline.Content.ToString()) ?? []);
                var id = $"muc-{index}";
                heading.Level = 2;
                heading.GetAttributes().Id = id;
                headings.Add(new(id, label));
            }
            if (block is Table) renderer.Write("<div class=\"blog-table\" role=\"region\" aria-label=\"Bảng trong bài viết\" tabindex=\"0\">");
            renderer.Write(block);
            if (block is Table) renderer.Write("</div>\n");
        }
        sections.Add(new(writer.ToString(), index == 0 ? null : post.Photos.ElementAtOrDefault(index)));
        var related = post.RelatedSlugs.Select(slug => visible.FirstOrDefault(item => item.Slug == slug)).OfType<BlogPost>().ToList();
        var words = post.Markdown.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        return new(post, sections, headings, related, Math.Max(1, (int)Math.Ceiling(words / 220d)), preview);
    }

    public async Task ImportAsync(string zipPath, TextWriter output, CancellationToken ct = default)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        var imports = new List<(BlogPost Post, BlogMetadata Metadata)>();
        foreach (var entry in archive.Entries.Where(entry => entry.FullName == "posts/" + entry.Name && entry.Name.EndsWith(".md", StringComparison.Ordinal)))
        {
            if (entry.Length > 1_000_000) throw new InvalidDataException($"Bài quá lớn: {entry.Name}");
            using var reader = new StreamReader(entry.Open());
            var markdown = await reader.ReadToEndAsync(ct);
            var post = Parse(markdown);
            if (post.Status != "draft") throw new InvalidDataException($"Bài nhập phải là bản nháp: {post.Slug}");
            imports.Add((post, ReadMetadata(markdown)));
        }
        await InsertMissingAsync(imports, output, ct);
    }

    private static BlogPost Parse(string markdown)
    {
        var boundary = FrontMatterPattern().Match(markdown);
        if (!boundary.Success) throw new InvalidDataException("Bài viết thiếu YAML front matter.");
        var post = FrontMatter.Deserialize<BlogMetadata>(boundary.Groups[1].Value);
        if (post is null || !SlugPattern().IsMatch(post.Slug) || string.IsNullOrWhiteSpace(post.Title) ||
            string.IsNullOrWhiteSpace(post.SeoTitle) || string.IsNullOrWhiteSpace(post.MetaDescription) ||
            post.Status is not ("draft" or "published"))
            throw new InvalidDataException("Metadata bài viết không hợp lệ.");
        return new(post.Slug, post.Title, post.SeoTitle, post.MetaDescription, post.Excerpt, post.Author,
            post.Status, post.PublishedAt, post.Featured, post.RelatedSlugs, markdown[boundary.Length..], []);
    }

    [GeneratedRegex(@"\A---\r?\n([\s\S]*?)^---[ \t]*\r?\n", RegexOptions.Multiline)]
    private static partial Regex FrontMatterPattern();

    [GeneratedRegex(@"\A[a-z0-9]+(?:-[a-z0-9]+)*\z", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();

    private sealed class BlogSourceMetadata
    {
        public string Label { get; set; } = "";
        public string Url { get; set; } = "";
    }

    private sealed class BlogMetadata
    {
        public string Slug { get; set; } = "";
        public string Title { get; set; } = "";
        public string SeoTitle { get; set; } = "";
        public string MetaDescription { get; set; } = "";
        public string Excerpt { get; set; } = "";
        public string? Author { get; set; }
        public string Status { get; set; } = "";
        public DateOnly? PublishedAt { get; set; }
        public bool Featured { get; set; }
        public string[] RelatedSlugs { get; set; } = [];
        public string? TargetQuery { get; set; }
        public string? CoverImage { get; set; }
        public string? CoverImageBrief { get; set; }
        public string? SuggestedAlt { get; set; }
        public BlogSourceMetadata[] Sources { get; set; } = [];

    }
}

public sealed record BlogPhoto(string File, string Source, string Alt, string Caption,
    string? Credit = null, string? License = null, string? LicenseUrl = null);
public sealed record BlogCatalogLink(string Category, string Label, string? Keyword = null);
public sealed record BlogPost(string Slug, string Title, string SeoTitle, string MetaDescription, string Excerpt,
    string? Author, string Status, DateOnly? PublishedAt, bool Featured, IReadOnlyList<string> RelatedSlugs, string Markdown,
    IReadOnlyList<BlogPhoto> Photos)
{
    public BlogCatalogLink? CatalogLink { get; init; }
    public bool IsPublished => Status == "published" && PublishedAt is not null && !string.IsNullOrWhiteSpace(Author);
}
public sealed record BlogSection(string Html, BlogPhoto? Photo);
public sealed record BlogHeading(string Id, string Label);
public sealed record BlogArticle(BlogPost Post, IReadOnlyList<BlogSection> Sections, IReadOnlyList<BlogHeading> Headings,
    IReadOnlyList<BlogPost> Related, int ReadingMinutes, bool Preview);
public sealed record BlogIndex(IReadOnlyList<BlogPost> Posts, bool Preview);
