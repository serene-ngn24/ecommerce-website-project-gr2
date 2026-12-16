using System.ComponentModel.DataAnnotations;

namespace IchigoPrinting.Areas.Admin.ViewModels;

public sealed class BlogForm
{
    public int? Id { get; set; }
    [Required, StringLength(200)] public string Title { get; set; } = "";
    [Required, StringLength(200)] public string Author { get; set; } = "";
    [Required, StringLength(300)] public string SeoTitle { get; set; } = "";
    [Required, StringLength(500)] public string MetaDescription { get; set; } = "";
    [Required, StringLength(1000)] public string Excerpt { get; set; } = "";
    [Required, StringLength(500000)] public string Markdown { get; set; } = "";
    [StringLength(300)] public string? TargetQuery { get; set; }
    public bool Published { get; set; }
    public bool Featured { get; set; }
    public string? CoverFile { get; set; }
}
