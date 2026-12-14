namespace IchigoPrinting.Models;

public enum OrderStatus
{
    PendingReview = 0,
    RevisionRequired = 1,
    AwaitingQuoteConfirmation = 2,
    AwaitingPayment = 3,
    Paid = 4,
    Batched = 5,
    InProduction = 6,
    Shipping = 7,
    Completed = 8,
    Cancelled = 9,
    OnHold = 10,
    // Korea to Vietnam leg and the last step, added 14/12 so every move sends a notification.
    InTransitToVietnam = 11,
    ArrivedAtWarehouse = 12,
    ReadyForPickup = 13,
}

public enum DesignReviewStatus
{
    Pending = 0,
    Approved = 1,
    Rejected = 2,
}

public enum QuoteStatus
{
    Draft = 0,
    Sent = 1,
    Accepted = 2,
    Rejected = 3,
    Superseded = 4,
    Expired = 5,
}

public enum PaymentStatus
{
    Pending = 0,
    Succeeded = 1,
    Failed = 2,
    Cancelled = 3,
    Expired = 4,
    ReceivedUnapplied = 5,
}

public enum ReconciliationStatus
{
    None = 0,
    Required = 1,
    Resolved = 2,
}

public enum BatchStatus
{
    Draft = 0,
    Open = 1,
    Closed = 2,
    Cancelled = 3,
}

public enum PrintSide
{
    Front = 0,
    Back = 1,
}

public enum DiscountType
{
    Percentage = 0,
    FixedAmount = 1,
}
