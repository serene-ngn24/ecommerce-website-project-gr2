using IchigoPrinting.Models;

namespace IchigoPrinting.Areas.Staff.ViewModels;

public sealed record BatchListRow(PreOrderBatch Batch, int OrderCount);
public sealed record BatchOrderRow(int Id, string Code, OrderStatus Status, int? QuoteId,
    bool DesignApproved, bool QuoteAccepted, bool PaymentVerified, bool CanAdd, string Reason,
    bool IsMember, bool MemberValid);
public sealed record BatchDetails(PreOrderBatch Batch, bool CanAdd, IReadOnlyList<BatchOrderRow> Candidates,
    IReadOnlyList<BatchOrderRow> Members);
