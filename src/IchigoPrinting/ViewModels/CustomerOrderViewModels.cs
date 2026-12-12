using IchigoPrinting.Models;

namespace IchigoPrinting.ViewModels;

public sealed class CustomerOrdersViewModel
{
    public IReadOnlyList<CustomerOrderRow> Orders { get; init; } = [];
    public OrderStatus? StatusFilter { get; init; }
    public int Page { get; init; }
    public int TotalPages { get; init; }
}

public sealed record CustomerOrderRow(int Id, string OrderCode, DateTime CreatedAt, long? TotalAmount,
    OrderStatus Status, PaymentStatus? PaymentStatus);

public sealed class CustomerOrderDetailsViewModel
{
    public required Order Order { get; init; }
    public required IReadOnlyList<CustomerOrderLine> Items { get; init; }
    public required IReadOnlyList<CustomerQuote> Quotes { get; init; }
    public required IReadOnlyList<Payment> Payments { get; init; }
    public required IReadOnlyList<OrderStatusHistory> History { get; init; }
    public bool CanCancel { get; init; }
}

public sealed record CustomerOrderLine(int OrderItemId, string ProductName, string Size, string Material, int PrintSides,
    int Quantity, long? UnitPrice, long? LineTotal, IReadOnlyList<CustomerDesignFile>? DesignFiles = null,
    DesignReviewStatus? RevisionReviewStatus = null, string? RevisionRejectionReason = null, string? ProductSlug = null);

public sealed record CustomerDesignFile(PrintSide Side, string OriginalFileName, DesignReviewStatus ReviewStatus,
    int Id = 0, string? RejectionReason = null);

public sealed record CustomerQuote(Quote Quote, IReadOnlyList<CustomerQuoteLine> Items);

public sealed record CustomerQuoteLine(int OrderItemId, string ProductName, string Size, string Material, int Quantity,
    long UnitPrice, long LineTotal);

public sealed class CustomerPaymentViewModel
{
    public required Quote Quote { get; init; }
    public required Order Order { get; init; }
    public required string IdempotencyKey { get; init; }
    public IReadOnlyList<Payment> Payments { get; init; } = [];
}

public enum SimulatedPaymentOutcome
{
    Succeeded,
    Failed,
    Cancelled
}

public sealed class SimulatedPaymentForm
{
    public int QuoteId { get; set; }
    public required string IdempotencyKey { get; set; }
    public SimulatedPaymentOutcome Outcome { get; set; }
}
