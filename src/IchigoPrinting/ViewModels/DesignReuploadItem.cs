using Microsoft.AspNetCore.Http;

namespace IchigoPrinting.ViewModels;

public sealed class DesignReuploadItem
{
    public int OrderItemId { get; set; }
    public IFormFile? FrontFile { get; set; }
    public IFormFile? BackFile { get; set; }
}
