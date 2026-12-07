namespace IchigoPrinting.Models;

public class QuoteItem
{
    public int Id { get; set; }
    public int QuoteId { get; set; }
    public int OrderId { get; set; }
    public int OrderItemId { get; set; }
    public int OrderItemRevisionId { get; set; }
    public long UnitPrice { get; set; }
    public long LineTotal { get; set; }
    public string? Note { get; set; }
}
