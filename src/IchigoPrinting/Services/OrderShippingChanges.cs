using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;

namespace IchigoPrinting.Services;

// BR08: delivery details of an order, changed by the customer or by staff, always priced through ShippingPricing.
// Before a quote is accepted the fee is priced again and open quotes are superseded, so staff send a new quote.
// After payment only staff may change the details, until the parcel leaves the warehouse; the fee stays as accepted
// in the quote and the price of the new address is written to the history for the team.
public sealed class ShippingChangeInput : IValidatableObject
{
    [Required, StringLength(200)] public string RecipientName { get; set; } = "";
    [Required, StringLength(20)] public string PhoneNumber { get; set; } = "";
    [StringLength(300)] public string? AddressLine { get; set; }
    [Required, Range(1, int.MaxValue)] public int? CarrierProvinceId { get; set; }
    [Required, Range(1, int.MaxValue)] public int? CarrierWardId { get; set; }
    public DeliveryMethod DeliveryMethod { get; set; } = DeliveryMethod.HomeDelivery;
    [Required, StringLength(64)] public string ConcurrencyToken { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (!Regex.IsMatch(PhoneNumber?.Trim() ?? "", @"^(?:0[0-9]{9,10}|\+84[0-9]{9,10})$"))
            yield return new ValidationResult("Số điện thoại phải bắt đầu bằng 0 hoặc +84 và có 10 đến 11 chữ số.", [nameof(PhoneNumber)]);
        if (!Enum.IsDefined(DeliveryMethod))
            yield return new ValidationResult("Chọn cách nhận hàng.", [nameof(DeliveryMethod)]);
        if (DeliveryMethod == DeliveryMethod.HomeDelivery &&
            !Regex.IsMatch(AddressLine?.Trim() ?? "", @"^\d+[A-Za-z]?(?:/\d+[A-Za-z]?)*\s+\S+", RegexOptions.CultureInvariant))
            yield return new ValidationResult("Nhập số nhà và tên đường.", [nameof(AddressLine)]);
    }
}

public enum ShippingChangeStatus { Updated, NotFound, Locked, Conflict, InvalidAddress }

public enum ShippingChangeActor { Customer, Staff }

public sealed record ShippingChangeResult(ShippingChangeStatus Status, string? Message = null, long? OldFee = null,
    long? NewFee = null, bool QuoteSuperseded = false, bool FeeLocked = false);

public sealed class OrderShippingChanges(AppDbContext db, TimeProvider clock, ShippingPricing pricing)
{
    public const string PickupAddressLine = "Nhận tại cửa hàng";

    // Before quote acceptance: the fee is priced again.
    private static readonly OrderStatus[] OpenStatuses =
        [OrderStatus.PendingReview, OrderStatus.RevisionRequired, OrderStatus.AwaitingQuoteConfirmation];

    // After payment, until the parcel leaves the warehouse: staff only, the accepted fee stays.
    private static readonly OrderStatus[] StaffLockedFeeStatuses =
        [OrderStatus.Paid, OrderStatus.Batched, OrderStatus.InProduction, OrderStatus.InTransitToVietnam,
         OrderStatus.ArrivedAtWarehouse, OrderStatus.OnHold];

    public const string CustomerNotePrefix = "Khách hàng cập nhật thông tin giao hàng";
    public const string StaffNotePrefix = "Nhân viên cập nhật thông tin giao hàng";

    public static bool CanChange(OrderStatus status, ShippingChangeActor actor) =>
        OpenStatuses.Contains(status) || (actor == ShippingChangeActor.Staff && StaffLockedFeeStatuses.Contains(status));

    public async Task<ShippingPrice?> EstimateAsync(string? userId, int orderId, DeliveryMethod method, int provinceId,
        int wardId, string addressLine, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .SingleOrDefaultAsync(item => item.Id == orderId && (userId == null || item.UserId == userId), ct);
        if (order is null) return null;
        var (quantity, goods) = await GoodsAsync(orderId, ct);
        return await pricing.PriceAsync(method, provinceId, wardId, addressLine, quantity, goods, ct);
    }

    /// <param name="ownerId">The customer id when the customer acts; null when staff act on any order.</param>
    public async Task<ShippingChangeResult> UpdateAsync(string actorId, string? ownerId, int orderId,
        ShippingChangeInput input, CancellationToken ct)
    {
        var actor = ownerId is null ? ShippingChangeActor.Staff : ShippingChangeActor.Customer;
        var order = await db.Orders.SingleOrDefaultAsync(item => item.Id == orderId && (ownerId == null || item.UserId == ownerId), ct);
        if (order is null) return new(ShippingChangeStatus.NotFound);
        if (!CanChange(order.Status, actor))
            return new(ShippingChangeStatus.Locked, actor == ShippingChangeActor.Customer
                ? "Đơn đã xác nhận báo giá hoặc đã thanh toán nên bạn không tự đổi được thông tin giao hàng. Hãy nhắn nhân viên qua khung chat."
                : "Đơn đã giao cho đơn vị vận chuyển, sẵn sàng nhận hoặc đã kết thúc nên không đổi được thông tin giao hàng.");
        if (order.ConcurrencyToken != input.ConcurrencyToken)
            return new(ShippingChangeStatus.Conflict, "Đơn hàng vừa được cập nhật. Hãy tải lại trang rồi thử lại.");
        var reprice = OpenStatuses.Contains(order.Status);
        if (reprice)
        {
            var paymentStarted = await db.Payments.AnyAsync(payment => db.Quotes.Any(quote => quote.Id == payment.QuoteId &&
                quote.OrderId == orderId) && (payment.Status == PaymentStatus.Pending || payment.Status == PaymentStatus.Succeeded ||
                payment.Status == PaymentStatus.ReceivedUnapplied), ct);
            if (paymentStarted)
                return new(ShippingChangeStatus.Locked, "Đơn đang có giao dịch thanh toán nên không đổi được thông tin giao hàng.");
        }

        // Price the new address before opening the write transaction; GHN is an outside call.
        var addressLine = input.DeliveryMethod == DeliveryMethod.StorePickup ? PickupAddressLine : input.AddressLine!.Trim();
        var (quantity, goods) = await GoodsAsync(orderId, ct);
        var price = await pricing.PriceAsync(input.DeliveryMethod, input.CarrierProvinceId!.Value, input.CarrierWardId!.Value,
            addressLine, quantity, goods, ct);
        if (!price.Ok) return new(ShippingChangeStatus.InvalidAddress, price.Error);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var now = clock.GetUtcNow().UtcDateTime;
        var oldFee = order.ShippingFeeAmountSnapshot;
        var previousStatus = order.Status;
        var openQuotes = new List<Quote>();
        if (reprice)
        {
            openQuotes = await db.Quotes.Where(quote => quote.OrderId == orderId &&
                (quote.Status == QuoteStatus.Draft || quote.Status == QuoteStatus.Sent)).ToListAsync(ct);
            foreach (var quote in openQuotes)
            {
                quote.Status = QuoteStatus.Superseded;
                quote.SupersededAt = now;
            }
            order.ShippingRegionCodeSnapshot = price.RegionCode;
            order.ShippingFeeAmountSnapshot = price.Payable;
            order.ShippingFeeOriginalSnapshot = price.OriginalFee;
            order.ShippingFeeIsEstimate = price.IsEstimate;
            // A quote that was waiting for the customer is no longer valid, so the order goes back to staff for a new quote.
            if (order.Status == OrderStatus.AwaitingQuoteConfirmation) order.Status = OrderStatus.PendingReview;
        }

        order.RecipientName = input.RecipientName.Trim();
        order.PhoneNumber = input.PhoneNumber.Trim();
        order.ProvinceOrCity = price.ProvinceName;
        order.Ward = price.WardName;
        order.AddressLine = addressLine;
        order.CarrierProvinceId = input.CarrierProvinceId;
        order.CarrierWardId = input.CarrierWardId;
        order.DeliveryMethod = input.DeliveryMethod;
        order.UpdatedAt = now;
        order.ConcurrencyToken = Guid.NewGuid().ToString("N");

        var vi = CultureInfo.GetCultureInfo("vi-VN");
        string Money(long value) => value.ToString("N0", vi) + " ₫";
        var method = input.DeliveryMethod == DeliveryMethod.StorePickup ? "nhận tại cửa hàng" : "giao tận nơi";
        string feeText;
        if (reprice)
            feeText = oldFee == price.Payable ? $"phí giao hàng giữ nguyên {Money(price.Payable)}"
                : oldFee is null ? $"phí giao hàng {Money(price.Payable)}"
                : $"phí giao hàng {Money(oldFee.Value)} thành {Money(price.Payable)}";
        else
            feeText = $"phí đã chốt trong báo giá giữ nguyên; phí theo địa chỉ mới là {Money(price.Payable)}" +
                      (oldFee is long locked && locked != price.Payable ? $", chênh lệch {Money(price.Payable - locked)} do Ichigo xử lý" : "");
        db.OrderStatusHistory.Add(new OrderStatusHistory
        {
            OrderId = order.Id, PreviousStatus = previousStatus, NewStatus = order.Status, ChangedByUserId = actorId,
            ChangedAt = now,
            Note = $"{(actor == ShippingChangeActor.Customer ? CustomerNotePrefix : StaffNotePrefix)} ({method}), {feeText}." +
                (openQuotes.Count > 0 ? " Báo giá đang mở được thay thế, chờ nhân viên gửi báo giá mới." : "")
        });
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(ShippingChangeStatus.Conflict, "Đơn hàng vừa được cập nhật. Hãy tải lại trang rồi thử lại.");
        }
        await transaction.CommitAsync(ct);
        return new(ShippingChangeStatus.Updated, OldFee: oldFee, NewFee: reprice ? price.Payable : oldFee,
            QuoteSuperseded: openQuotes.Count > 0, FeeLocked: !reprice);
    }

    // Parcel quantity and reference goods amount from the latest revision of each order line.
    private async Task<(long Quantity, long Goods)> GoodsAsync(int orderId, CancellationToken ct)
    {
        var lines = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => db.OrderItems.Any(item => item.Id == revision.OrderItemId && item.OrderId == orderId))
            .Select(revision => new { revision.OrderItemId, revision.RevisionNumber, revision.Quantity, revision.ReferenceUnitPriceSnapshot })
            .ToListAsync(ct);
        var latest = lines.GroupBy(line => line.OrderItemId)
            .Select(group => group.OrderByDescending(line => line.RevisionNumber).First()).ToList();
        // The accepted or latest quote is the better goods amount when there is one.
        var quoted = await db.Quotes.AsNoTracking().Where(quote => quote.OrderId == orderId && quote.Status != QuoteStatus.Superseded)
            .OrderByDescending(quote => quote.VersionNumber).Select(quote => (long?)quote.Subtotal).FirstOrDefaultAsync(ct);
        return (latest.Sum(line => (long)line.Quantity),
            quoted ?? latest.Sum(line => line.ReferenceUnitPriceSnapshot * line.Quantity));
    }
}
