using System.IO.Compression;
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

public sealed partial class BlogPosts(IWebHostEnvironment environment)
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().UsePipeTables().DisableHtml().Build();
    private static readonly IDeserializer FrontMatter = new DeserializerBuilder().WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties().Build();
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private string DirectoryPath => Path.Combine(environment.ContentRootPath, "Content", "Blog");

    public IReadOnlyList<BlogPost> List(bool preview)
    {
        if (!Directory.Exists(DirectoryPath)) return [];
        var photosPath = Path.Combine(DirectoryPath, "photos.json");
        var photos = File.Exists(photosPath)
            ? JsonSerializer.Deserialize<Dictionary<string, BlogPhoto[]>>(File.ReadAllText(photosPath), JsonOptions) ?? []
            : new Dictionary<string, BlogPhoto[]>();
        var linksPath = Path.Combine(DirectoryPath, "catalog-links.json");
        var links = File.Exists(linksPath)
            ? JsonSerializer.Deserialize<Dictionary<string, BlogCatalogLink>>(File.ReadAllText(linksPath), JsonOptions) ?? []
            : new Dictionary<string, BlogCatalogLink>();
        return Directory.EnumerateFiles(DirectoryPath, "*.md")
            .Order(StringComparer.Ordinal)
            .Select(file => Parse(File.ReadAllText(file)))
            .Where(post => preview || post.IsPublished)
            .OrderByDescending(post => post.Featured).ThenByDescending(post => post.PublishedAt).ThenBy(post => post.Slug)
            .DistinctBy(post => post.Slug)
            .Select(post => post with { Photos = photos.GetValueOrDefault(post.Slug) ?? [], CatalogLink = links.GetValueOrDefault(post.Slug) })
            .ToList();
    }

    public static BlogArticle Render(BlogPost post, IReadOnlyList<BlogPost> visible, string pathBase, bool preview)
    {
        var document = Markdown.Parse(post.Markdown, Pipeline);
        foreach (var link in document.Descendants<LinkInline>())
        {
            if (link.Url is { } url && url.StartsWith("/Blog/", StringComparison.OrdinalIgnoreCase) && SlugPattern().IsMatch(url[6..]))
                link.Url = pathBase + (preview ? "/Blog/preview/" : "/Blog/") + url[6..];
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

    public static void Import(string zipPath, string contentRoot, TextWriter output)
    {
        using var archive = ZipFile.OpenRead(zipPath);
        var directory = Directory.CreateDirectory(Path.Combine(contentRoot, "Content", "Blog"));
        var imports = new List<(string Markdown, string Slug)>();
        foreach (var entry in archive.Entries.Where(entry => entry.FullName == "posts/" + entry.Name && entry.Name.EndsWith(".md", StringComparison.Ordinal)))
        {
            if (entry.Length > 1_000_000) throw new InvalidDataException($"Bài quá lớn: {entry.Name}");
            using var reader = new StreamReader(entry.Open());
            var markdown = reader.ReadToEnd();
            var post = Parse(markdown);
            if (post.Status != "draft") throw new InvalidDataException($"Bài nhập phải ở trạng thái nháp: {post.Slug}");
            imports.Add((markdown, post.Slug));
        }
        if (imports.Count == 0 || imports.Select(item => item.Slug).Distinct().Count() != imports.Count)
            throw new InvalidDataException("Gói bài viết rỗng hoặc chứa slug trùng.");

        // Use the slug recorded in the front matter, even if an editor renamed a file.
        var existing = Directory.EnumerateFiles(directory.FullName, "*.md").Select(file => Parse(File.ReadAllText(file)).Slug).ToHashSet();
        foreach (var (markdown, slug) in imports)
        {
            var target = Path.Combine(directory.FullName, slug + ".md");
            if (existing.Contains(slug) || File.Exists(target))
            {
                output.WriteLine($"Bỏ qua {slug}");
                continue;
            }
            using var writer = new StreamWriter(new FileStream(target, FileMode.CreateNew, FileAccess.Write));
            writer.Write(markdown);
            output.WriteLine($"Đã nhập {slug}");
        }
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
