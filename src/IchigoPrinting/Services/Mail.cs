using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Channels;
using IchigoPrinting.Data;
using IchigoPrinting.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IchigoPrinting.Services;

// Transactional email (F36). SMTP settings come only from configuration or environment variables
// (Email__Host, Email__UserName, Email__Password, ...), never from the repository.
// Without a host, Development writes each message as an .eml file to App_Data/MailOutbox; other environments skip sending.
public sealed class MailOptions
{
    public string? Host { get; set; }
    public int Port { get; set; } = 587;
    public bool EnableSsl { get; set; } = true;
    public string? UserName { get; set; }
    public string? Password { get; set; }
    public string? From { get; set; }
    public string FromName { get; set; } = "Ichigo Printing";
    // Public site address used in links, e.g. https://ichigo.example. Empty means the address of the current request.
    public string? PublicBaseUrl { get; set; }
}

public sealed record MailEnvelope(string To, string Subject, string Html, string Text);

public sealed class MailQueue
{
    private readonly Channel<MailEnvelope> channel = Channel.CreateBounded<MailEnvelope>(
        new BoundedChannelOptions(500) { FullMode = BoundedChannelFullMode.DropWrite });

    // Never blocks a request: the background worker sends, and a full queue drops the message with a log line.
    public bool Enqueue(MailEnvelope message) => channel.Writer.TryWrite(message);

    public ChannelReader<MailEnvelope> Reader => channel.Reader;
}

public sealed class MailWorker(MailQueue queue, IOptions<MailOptions> options, IHostEnvironment environment,
    ILogger<MailWorker> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            // GD7-04: Gmail sometimes drops the connection; try three times before giving up, and in Development keep
            // a copy in App_Data/MailOutbox so the content can still be checked. The order change is already saved.
            for (var attempt = 1; ; attempt++)
            {
                try
                {
                    await SendAsync(message, stoppingToken);
                    break;
                }
                catch (Exception exception) when (exception is not OperationCanceledException && attempt < 3)
                {
                    log.LogWarning("Email \"{Subject}\" failed on attempt {Attempt}: {Reason}. Retrying.",
                        message.Subject, attempt, exception.GetBaseException().Message);
                    await Task.Delay(TimeSpan.FromSeconds(attempt * 3), stoppingToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    log.LogWarning(exception, "Could not send email \"{Subject}\".", message.Subject);
                    if (environment.IsDevelopment())
                    {
                        try
                        {
                            await SendAsync(message, stoppingToken, toOutbox: true);
                        }
                        catch (Exception outboxError) when (outboxError is not OperationCanceledException)
                        {
                            log.LogWarning(outboxError, "Could not write email \"{Subject}\" to the outbox.", message.Subject);
                        }
                    }
                    break;
                }
            }
        }
    }

    private async Task SendAsync(MailEnvelope envelope, CancellationToken ct, bool toOutbox = false)
    {
        var settings = options.Value;
        var configured = !toOutbox && !string.IsNullOrWhiteSpace(settings.Host);
        if (!configured && !environment.IsDevelopment())
        {
            log.LogInformation("Email is not configured; skipped \"{Subject}\".", envelope.Subject);
            return;
        }

        var from = settings.From ?? settings.UserName ?? "no-reply@ichigo.local";
        using var message = new MailMessage
        {
            From = new MailAddress(from, settings.FromName, Encoding.UTF8),
            Subject = envelope.Subject,
            SubjectEncoding = Encoding.UTF8,
            BodyEncoding = Encoding.UTF8,
            Body = envelope.Text
        };
        message.To.Add(envelope.To);
        message.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(envelope.Html, Encoding.UTF8, "text/html"));

        using var client = new SmtpClient { Timeout = 15000 };
        if (configured)
        {
            client.Host = settings.Host!;
            client.Port = settings.Port;
            client.EnableSsl = settings.EnableSsl;
            client.DeliveryMethod = SmtpDeliveryMethod.Network;
            if (!string.IsNullOrWhiteSpace(settings.UserName))
                client.Credentials = new NetworkCredential(settings.UserName, settings.Password);
        }
        else
        {
            var folder = Path.Combine(environment.ContentRootPath, "App_Data", "MailOutbox");
            Directory.CreateDirectory(folder);
            client.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            client.PickupDirectoryLocation = folder;
        }
        await client.SendMailAsync(message, ct);
        log.LogInformation("Email \"{Subject}\" {Mode}.", envelope.Subject, configured ? "sent" : "written to App_Data/MailOutbox");
    }

    public static void Register(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<MailOptions>(configuration.GetSection("Email"));
        services.AddSingleton<MailQueue>();
        services.AddHostedService<MailWorker>();
        services.AddScoped<Notifications>();
    }
}

/// <summary>Builds the customer emails. Every value from the database is HTML-encoded.</summary>
public sealed class Notifications(MailQueue queue, AppDbContext db, IOptions<MailOptions> options, ILogger<Notifications> log, IConfiguration configuration)
{
    private static readonly CultureInfo Vi = CultureInfo.GetCultureInfo("vi-VN");
    // Keeps Vietnamese letters readable in the HTML source while still escaping <, >, & and quotes.
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(System.Text.Unicode.UnicodeRanges.All);

    private static string Money(long amount) => amount.ToString("N0", Vi) + " ₫";

    public string BaseUrl(HttpRequest request) =>
        (string.IsNullOrWhiteSpace(options.Value.PublicBaseUrl) ? $"{request.Scheme}://{request.Host}" : options.Value.PublicBaseUrl).TrimEnd('/');

    /// <summary>For background work with no request (GHN tracking sync). Email:PublicBaseUrl, else the development address.</summary>
    public string BaseUrl() => (options.Value.PublicBaseUrl ?? "http://localhost:5074").TrimEnd('/');

    // Where and when a store pickup order is collected (demo address set by admin on Admin > Giao hàng).
    private async Task<string> PickupPlaceHtmlAsync(CancellationToken ct)
    {
        var settings = await db.ShippingSettings.AsNoTracking().SingleOrDefaultAsync(item => item.Id == 1, ct);
        return settings is null ? "" :
            $"<p>Địa chỉ nhận hàng: {Html.Encode(settings.PickupAddress)}<br>Giờ nhận: {Html.Encode(settings.PickupHours)}</p>";
    }

    private async Task<string> DeliveryHtmlAsync(Order order, CancellationToken ct) =>
        order.DeliveryMethod == DeliveryMethod.StorePickup
            ? "<p>Cách nhận: <strong>Nhận tại cửa hàng</strong>.</p>" + await PickupPlaceHtmlAsync(ct)
            : $"<p>Giao đến: {Html.Encode(JoinAddress(order))}</p>";

    public async Task OrderPlacedAsync(int orderId, string baseUrl, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null) return;
        var lines = await LatestLinesAsync(orderId, ct);
        var rows = new StringBuilder();
        long subtotal = 0;
        foreach (var line in lines)
        {
            subtotal += line.Price * line.Quantity;
            rows.Append($"<tr><td style=\"padding:8px 0;border-bottom:1px solid #eee\">{Html.Encode(line.Name)}<br><span style=\"color:#6b5a5e;font-size:13px\">{Html.Encode(line.Size)}, {Html.Encode(line.Material)}, SL {line.Quantity}</span></td>" +
                        $"<td style=\"padding:8px 0;border-bottom:1px solid #eee;text-align:right;white-space:nowrap\">{Money(line.Price * line.Quantity)}</td></tr>");
        }
        var fee = order.ShippingFeeAmountSnapshot ?? 0;
        var link = $"{baseUrl}/Customer/Orders/Details/{order.Id}";
        var delivery = await DeliveryHtmlAsync(order, ct);
        var body = $"""
            <p>Chào {Html.Encode(order.RecipientName)},</p>
            <p>Ichigo Printing đã nhận yêu cầu đặt in <strong>{Html.Encode(order.OrderCode)}</strong>. Đây chưa phải báo giá: nhân viên sẽ kiểm tra file thiết kế rồi gửi báo giá chính thức để bạn xác nhận trước khi thanh toán.</p>
            <table style="width:100%;border-collapse:collapse;font-size:14px">{rows}
            <tr><td style="padding:8px 0">Tạm tính (giá tham khảo)</td><td style="padding:8px 0;text-align:right">{Money(subtotal)}</td></tr>
            <tr><td style="padding:4px 0">Phí giao hàng dự kiến{(order.ShippingFeeIsEstimate ? " (tạm tính)" : "")}</td><td style="padding:4px 0;text-align:right">{Money(fee)}</td></tr>
            <tr><td style="padding:8px 0;font-weight:700">Tổng dự kiến</td><td style="padding:8px 0;text-align:right;font-weight:700;color:#991f37">{Money(subtotal + fee)}</td></tr></table>
            {delivery}
            """;
        var text = $"Ichigo Printing đã nhận yêu cầu đặt in {order.OrderCode}. Tổng dự kiến {Money(subtotal + fee)}. " +
                   $"Nhân viên sẽ gửi báo giá chính thức trước khi bạn thanh toán. Xem đơn: {link}";
        Send(order.Email, $"Đã nhận yêu cầu đặt in {order.OrderCode}", "Đã nhận yêu cầu đặt in", body, "Xem đơn hàng", link, text);
    }

    public async Task QuoteSentAsync(int orderId, string baseUrl, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        var quote = await db.Quotes.AsNoTracking().Where(item => item.OrderId == orderId && item.Status == QuoteStatus.Sent)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(ct);
        if (order is null || quote is null) return;
        var link = $"{baseUrl}/Customer/Orders/Details/{order.Id}";
        var expiry = quote.ExpiresAt is { } at ? $"<p>Báo giá có hiệu lực đến {at.ToLocalTime():dd/MM/yyyy HH:mm}.</p>" : "";
        var discount = quote.DiscountAmount > 0
            ? $"<tr><td style=\"padding:4px 0\">Mã giảm giá {Html.Encode(quote.VoucherCodeSnapshot ?? "")}</td><td style=\"padding:4px 0;text-align:right\">-{Money(quote.DiscountAmount)}</td></tr>" : "";
        var importFee = string.Concat(QuoteImportLines.For(quote).Select(line =>
            $"<tr><td style=\"padding:4px 0\">{Html.Encode(line.Label)}</td><td style=\"padding:4px 0;text-align:right\">{Money(line.Amount)}</td></tr>"));
        var body = $"""
            <p>Chào {Html.Encode(order.RecipientName)},</p>
            <p>Nhân viên đã gửi báo giá phiên bản {quote.VersionNumber} cho đơn <strong>{Html.Encode(order.OrderCode)}</strong>. Bạn kiểm tra rồi xác nhận báo giá trong trang đơn hàng để chuyển sang bước thanh toán.</p>
            <table style="width:100%;border-collapse:collapse;font-size:14px">
            <tr><td style="padding:4px 0">Tiền in ấn</td><td style="padding:4px 0;text-align:right">{Money(quote.Subtotal)}</td></tr>{discount}{importFee}
            <tr><td style="padding:4px 0">Phí giao hàng trong nước{(quote.ShippingSupportAmount > 0 ? $" (đã hỗ trợ {Money(quote.ShippingSupportAmount)})" : "")}</td><td style="padding:4px 0;text-align:right">{Money(quote.ShippingFeeAmount)}</td></tr>
            <tr><td style="padding:8px 0;font-weight:700">Tổng thanh toán</td><td style="padding:8px 0;text-align:right;font-weight:700;color:#991f37">{Money(quote.TotalAmount)}</td></tr>
            <tr><td style="padding:0 0 4px;color:#6b5a5e;font-size:12px">Đã gồm thuế GTGT {quote.VatRatePercent}%</td><td style="padding:0 0 4px;text-align:right;color:#6b5a5e;font-size:12px">{Money(TaxPolicy.IncludedVat(quote.TotalAmount, quote.VatRatePercent))}</td></tr></table>
            {await DeliveryHtmlAsync(order, ct)}
            {expiry}
            """;
        var text = $"Đơn {order.OrderCode} có báo giá mới, tổng {Money(quote.TotalAmount)}. Xác nhận tại: {link}";
        Send(order.Email, $"Báo giá cho đơn {order.OrderCode}", "Bạn có báo giá mới", body, "Xem và xác nhận báo giá", link, text);
    }

    /// <summary>Latest status change on the order (design rejected, production, shipping, completed...).</summary>
    public async Task OrderStatusChangedAsync(int orderId, string baseUrl, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        var change = await db.OrderStatusHistory.AsNoTracking().Where(item => item.OrderId == orderId)
            .OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.Id).FirstOrDefaultAsync(ct);
        // Only a change made just now; an older row means this action did not change the status.
        if (order is null || change is null || change.PreviousStatus == change.NewStatus ||
            change.ChangedAt < DateTime.UtcNow.AddMinutes(-2)) return;
        var status = StaffOrderQueries.StatusLabel(change.NewStatus);
        var link = $"{baseUrl}/Customer/Orders/Details/{order.Id}";
        var extra = new StringBuilder();
        // System notes (VNPay, GHN) have no staff author; the pickup note only repeats what this email already says.
        var note = change.Note?.Replace("Mã nhận hàng đã được gửi qua email.", "").Trim(' ', ';');
        if (!string.IsNullOrWhiteSpace(note))
            extra.Append($"<p>{(change.ChangedByUserId is null ? "Ghi chú" : "Ghi chú của nhân viên")}: {Html.Encode(note)}</p>");
        if (change.NewStatus == OrderStatus.Paid) extra.Append(await ReceiptHtmlAsync(order, ct));
        if (change.NewStatus == OrderStatus.RevisionRequired) extra.Append("<p>Bạn mở trang đơn hàng để xem lý do và tải lên phiên bản thiết kế mới.</p>");
        if (change.NewStatus == OrderStatus.Shipping && !string.IsNullOrWhiteSpace(order.TrackingNumber))
            extra.Append(TrackingHtml(order));
        extra.Append(change.NewStatus switch
        {
            OrderStatus.InProduction => "<p>Đợt pre-order đã chốt và xưởng tại Hàn Quốc đang in đơn của bạn.</p>",
            OrderStatus.InTransitToVietnam => "<p>Hàng đã in xong và đang được vận chuyển từ Hàn Quốc về Việt Nam. Chi phí chặng này đã nằm trong báo giá bạn đã thanh toán.</p>",
            OrderStatus.ArrivedAtWarehouse => order.DeliveryMethod == DeliveryMethod.StorePickup
                ? "<p>Hàng đã về kho TP.HCM. Ichigo kiểm hàng và báo bạn khi sẵn sàng nhận tại cửa hàng.</p>"
                : "<p>Hàng đã về kho TP.HCM. Ichigo kiểm hàng rồi giao cho Giao Hàng Nhanh.</p>",
            _ => ""
        });
        if (change.NewStatus == OrderStatus.ReadyForPickup && !string.IsNullOrEmpty(order.PickupCode))
            extra.Append($"<p>Mã nhận hàng của bạn: <strong style=\"font-size:20px;letter-spacing:3px\">{order.PickupCode}</strong><br>Đưa mã này cho nhân viên khi nhận hàng.</p>")
                .Append(await PickupPlaceHtmlAsync(ct));
        if (order.EstimatedDeliveryAt is { } eta && change.NewStatus == OrderStatus.Shipping)
            extra.Append($"<p>Dự kiến giao: {eta.ToLocalTime():dd/MM/yyyy}</p>");
        var body = $"""
            <p>Chào {Html.Encode(order.RecipientName)},</p>
            <p>Đơn <strong>{Html.Encode(order.OrderCode)}</strong> vừa chuyển sang trạng thái <strong>{Html.Encode(status)}</strong>.</p>
            {extra}
            """;
        Send(order.Email, $"Đơn {order.OrderCode}: {status}", "Cập nhật đơn hàng", body, "Xem đơn hàng", link,
            $"Đơn {order.OrderCode} chuyển sang {status}. Xem: {link}");
    }

    /// <summary>Staff changed the delivery details (the status did not change, so no status email is sent).</summary>
    // GD7-03: payment receipt in the "paid" email: what was paid, for what, how, and the VAT it contains.
    // It is a receipt, not a VAT e-invoice; a company invoice is issued on request.
    private async Task<string> ReceiptHtmlAsync(Order order, CancellationToken ct)
    {
        var quote = await db.Quotes.AsNoTracking().Where(item => item.OrderId == order.Id && item.Status == QuoteStatus.Accepted)
            .OrderByDescending(item => item.VersionNumber).FirstOrDefaultAsync(ct);
        if (quote is null) return "";
        var payment = await db.Payments.AsNoTracking().Where(item => item.QuoteId == quote.Id && item.Status == PaymentStatus.Succeeded)
            .OrderByDescending(item => item.VerifiedAt).FirstOrDefaultAsync(ct);
        var lines = await (from line in db.QuoteItems.AsNoTracking()
                           join revision in db.OrderItemRevisions.AsNoTracking() on line.OrderItemRevisionId equals revision.Id
                           where line.QuoteId == quote.Id
                           orderby line.Id
                           select new { revision.ProductNameSnapshot, revision.SizeSnapshot, revision.Quantity, line.UnitPrice, line.LineTotal })
            .ToListAsync(ct);
        const string cell = "padding:6px 0;border-bottom:1px solid #f1e8ea";
        var rows = new StringBuilder();
        foreach (var line in lines)
            rows.Append($"<tr><td style=\"{cell}\">{Html.Encode(line.ProductNameSnapshot)} · {Html.Encode(line.SizeSnapshot)}<br><span style=\"color:#6b5a5e;font-size:12px\">{Money(line.UnitPrice)} × {line.Quantity}</span></td><td style=\"{cell};text-align:right\">{Money(line.LineTotal)}</td></tr>");
        void Row(string label, string value) =>
            rows.Append($"<tr><td style=\"padding:4px 0\">{label}</td><td style=\"padding:4px 0;text-align:right\">{value}</td></tr>");
        Row("Tiền in ấn", Money(quote.Subtotal));
        if (quote.DiscountAmount > 0) Row($"Mã giảm giá {Html.Encode(quote.VoucherCodeSnapshot ?? "")}", "-" + Money(quote.DiscountAmount));
        foreach (var (label, amount) in QuoteImportLines.For(quote)) Row(Html.Encode(label), Money(amount));
        Row("Giao hàng trong nước", Money(quote.ShippingFeeAmount));
        var paidAt = (payment?.PaidAt ?? payment?.VerifiedAt)?.ToLocalTime();
        return $"""
            <h3 style="margin:20px 0 8px;font-size:16px">Biên nhận thanh toán</h3>
            <table style="width:100%;border-collapse:collapse;font-size:13px;color:#4a3a3e;margin-bottom:8px">
            <tr><td style="padding:2px 0">Mã đơn hàng</td><td style="padding:2px 0;text-align:right"><strong>{Html.Encode(order.OrderCode)}</strong></td></tr>
            <tr><td style="padding:2px 0">Phương thức</td><td style="padding:2px 0;text-align:right">{Html.Encode(payment?.Provider ?? "Thanh toán trực tuyến")}</td></tr>
            {(payment is null ? "" : $"<tr><td style=\"padding:2px 0\">Mã giao dịch Ichigo</td><td style=\"padding:2px 0;text-align:right\">{Html.Encode(payment.PaymentCode)}</td></tr>")}
            {(string.IsNullOrEmpty(payment?.ProviderTransactionId) ? "" : $"<tr><td style=\"padding:2px 0\">Mã giao dịch thanh toán</td><td style=\"padding:2px 0;text-align:right\">{Html.Encode(payment!.ProviderTransactionId)}</td></tr>")}
            {(paidAt is null ? "" : $"<tr><td style=\"padding:2px 0\">Thời gian</td><td style=\"padding:2px 0;text-align:right\">{paidAt:dd/MM/yyyy HH:mm}</td></tr>")}
            </table>
            <table style="width:100%;border-collapse:collapse;font-size:14px">
            {rows}
            <tr><td style="padding:8px 0;font-weight:700;border-top:2px solid #2a1e21">Đã thanh toán</td><td style="padding:8px 0;text-align:right;font-weight:700;color:#991f37;border-top:2px solid #2a1e21">{Money(payment?.ReceivedAmount ?? quote.TotalAmount)}</td></tr>
            <tr><td style="padding:0;color:#6b5a5e;font-size:12px">Đã gồm thuế GTGT {quote.VatRatePercent}%</td><td style="padding:0;text-align:right;color:#6b5a5e;font-size:12px">{Money(TaxPolicy.IncludedVat(quote.TotalAmount, quote.VatRatePercent))}</td></tr>
            </table>
            <p style="color:#6b5a5e;font-size:12px">Đây là biên nhận thanh toán, không thay thế hóa đơn GTGT. Nếu cần hóa đơn cho công ty, bạn nhắn Ichigo trên trang đơn hàng kèm tên công ty, mã số thuế và địa chỉ.</p>
            """;
    }

    // GD7-03: shared at the moment the parcel is handed to GHN (status Shipping): code, public tracking page,
    // expected date and what the courier will do. Shown again on the order page while the order is being delivered.
    private string TrackingHtml(Order order)
    {
        var code = order.TrackingNumber!.Trim();
        var url = GhnShipping.TrackingUrl(configuration["Ghn:BaseUrl"], code);
        return $"""
            <table style="width:100%;border-collapse:collapse;margin:12px 0;border:1px solid #eadde0;border-radius:8px;font-size:14px">
            <tr><td style="padding:12px 14px">
            <div style="color:#6b5a5e;font-size:12px">Đơn vị vận chuyển</div><div style="font-weight:700">Giao Hàng Nhanh (GHN)</div>
            <div style="color:#6b5a5e;font-size:12px;margin-top:8px">Mã vận đơn</div><div style="font-weight:700;font-size:18px;letter-spacing:1px">{Html.Encode(code)}</div>
            <div style="margin-top:10px"><a href="{Html.Encode(url)}" style="color:#991f37;font-weight:700">Theo dõi hành trình trên GHN</a></div>
            <div style="color:#6b5a5e;font-size:12px;margin-top:4px">Trang GHN hỏi thêm 4 số cuối số điện thoại nhận hàng ({Html.Encode(LastDigits(order.PhoneNumber))}) để xem hành trình.</div>
            </td></tr></table>
            <p>Nhân viên GHN sẽ gọi số {Html.Encode(order.PhoneNumber)} trước khi giao. Bạn không cần trả thêm tiền cho shipper vì phí giao hàng đã nằm trong báo giá.</p>
            """;
    }

    private static string LastDigits(string phone)
    {
        var digits = new string(phone.Where(char.IsDigit).ToArray());
        return digits.Length >= 4 ? digits[^4..] : digits;
    }

    /// <summary>GHN reported a failed delivery, a return or a lost parcel: tell the customer what to do.</summary>
    public async Task CarrierIssueAsync(int orderId, string issue, string baseUrl, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        if (order is null || string.IsNullOrWhiteSpace(order.TrackingNumber)) return;
        var link = $"{baseUrl}/Customer/Orders/Details/{order.Id}";
        var body = $"""
            <p>Chào {Html.Encode(order.RecipientName)},</p>
            <p>Giao Hàng Nhanh vừa cập nhật đơn <strong>{Html.Encode(order.OrderCode)}</strong>: <strong>{Html.Encode(issue)}</strong>.</p>
            {TrackingHtml(order)}
            <p>Nếu bạn lỡ cuộc gọi của shipper, hãy giữ điện thoại để GHN liên hệ giao lại, hoặc nhắn Ichigo trên trang đơn hàng để đổi giờ hay địa chỉ nhận.</p>
            """;
        Send(order.Email, $"Đơn {order.OrderCode}: {issue}", "Cập nhật giao hàng", body, "Xem đơn hàng", link,
            $"Đơn {order.OrderCode}: {issue}. Mã vận đơn GHN {order.TrackingNumber}. Xem: {link}");
    }

    public async Task DeliveryChangedAsync(int orderId, string baseUrl, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking().SingleOrDefaultAsync(item => item.Id == orderId, ct);
        var change = await db.OrderStatusHistory.AsNoTracking().Where(item => item.OrderId == orderId)
            .OrderByDescending(item => item.ChangedAt).ThenByDescending(item => item.Id).FirstOrDefaultAsync(ct);
        if (order is null) return;
        var link = $"{baseUrl}/Customer/Orders/Details/{order.Id}";
        var body = $"""
            <p>Chào {Html.Encode(order.RecipientName)},</p>
            <p>Nhân viên Ichigo vừa cập nhật thông tin nhận hàng của đơn <strong>{Html.Encode(order.OrderCode)}</strong> theo yêu cầu của bạn.</p>
            <p>Người nhận: {Html.Encode(order.RecipientName)}, {Html.Encode(order.PhoneNumber)}</p>
            {await DeliveryHtmlAsync(order, ct)}
            {(change?.Note is { } note ? $"<p>Ghi chú: {Html.Encode(note)}</p>" : "")}
            <p>Nếu bạn không yêu cầu thay đổi này, hãy nhắn cho nhân viên qua khung chat trên website.</p>
            """;
        Send(order.Email, $"Đơn {order.OrderCode}: đã cập nhật thông tin nhận hàng", "Đã cập nhật thông tin nhận hàng", body,
            "Xem đơn hàng", link, $"Thông tin nhận hàng của đơn {order.OrderCode} đã được cập nhật. Xem: {link}");
    }

    public void PasswordReset(ApplicationUser user, string link)
    {
        var body = $"""
            <p>Chào {Html.Encode(user.FullName ?? "bạn")},</p>
            <p>Chúng mình nhận được yêu cầu đặt lại mật khẩu cho tài khoản Ichigo Printing của bạn. Liên kết có hiệu lực trong 2 giờ và chỉ dùng được một lần.</p>
            <p>Nếu bạn không yêu cầu, hãy bỏ qua email này; mật khẩu hiện tại vẫn giữ nguyên.</p>
            """;
        Send(user.Email!, "Đặt lại mật khẩu Ichigo Printing", "Đặt lại mật khẩu", body, "Đặt mật khẩu mới", link,
            $"Đặt lại mật khẩu Ichigo Printing (hiệu lực 2 giờ): {link}. Nếu bạn không yêu cầu, hãy bỏ qua email này.");
    }

    public void PasswordChanged(ApplicationUser user, string baseUrl)
    {
        var link = $"{baseUrl}/Account/ForgotPassword";
        var body = $"""
            <p>Chào {Html.Encode(user.FullName ?? "bạn")},</p>
            <p>Mật khẩu tài khoản Ichigo Printing của bạn vừa được thay đổi lúc {DateTime.Now:HH:mm dd/MM/yyyy}.</p>
            <p>Nếu không phải bạn thực hiện, hãy đặt lại mật khẩu ngay và nhắn cho nhân viên qua khung chat trên website.</p>
            """;
        Send(user.Email!, "Mật khẩu của bạn đã được thay đổi", "Mật khẩu đã thay đổi", body, "Đặt lại mật khẩu", link,
            $"Mật khẩu tài khoản Ichigo Printing vừa được thay đổi. Nếu không phải bạn, hãy đặt lại tại {link}.");
    }

    private void Send(string to, string subject, string heading, string bodyHtml, string buttonLabel, string link, string text)
    {
        if (string.IsNullOrWhiteSpace(to)) return;
        var html = $"""
            <!DOCTYPE html><html lang="vi"><body style="margin:0;background:#faf6f6;font-family:Arial,Helvetica,sans-serif;color:#2a1e21">
            <table role="presentation" style="width:100%;padding:24px 12px"><tr><td align="center">
            <table role="presentation" style="width:100%;max-width:560px;background:#fff;border:1px solid #e8dee0;border-radius:14px">
            <tr><td style="padding:20px 28px;border-bottom:3px solid #991f37;font-size:18px;font-weight:700;color:#991f37">ICHIGO PRINTING</td></tr>
            <tr><td style="padding:24px 28px;font-size:15px;line-height:1.6">
            <h1 style="margin:0 0 12px;font-size:22px;font-weight:600">{Html.Encode(heading)}</h1>
            {bodyHtml}
            <p style="margin:24px 0"><a href="{Html.Encode(link)}" style="display:inline-block;padding:12px 22px;border-radius:8px;background:#991f37;color:#fff;text-decoration:none;font-weight:600">{Html.Encode(buttonLabel)}</a></p>
            </td></tr>
            <tr><td style="padding:16px 28px;border-top:1px solid #eee;color:#6b5a5e;font-size:12px">Email tự động từ Ichigo Printing, vui lòng không trả lời email này. Cần hỗ trợ, bạn nhắn cho nhân viên qua khung chat trên website.</td></tr>
            </table></td></tr></table></body></html>
            """;
        if (!queue.Enqueue(new MailEnvelope(to, subject, html, text)))
            log.LogWarning("Email queue is full; dropped \"{Subject}\".", subject);
    }

    private static string JoinAddress(Order order) =>
        string.Join(", ", new[] { order.AddressLine, order.Ward, order.ProvinceOrCity }.Where(part => !string.IsNullOrWhiteSpace(part)));

    private async Task<List<(string Name, string Size, string Material, int Quantity, long Price)>> LatestLinesAsync(int orderId, CancellationToken ct)
    {
        var revisions = await db.OrderItemRevisions.AsNoTracking()
            .Where(revision => db.OrderItems.Any(item => item.Id == revision.OrderItemId && item.OrderId == orderId))
            .Select(revision => new { revision.OrderItemId, revision.RevisionNumber, revision.ProductNameSnapshot,
                revision.SizeSnapshot, revision.MaterialSnapshot, revision.Quantity, revision.ReferenceUnitPriceSnapshot })
            .ToListAsync(ct);
        return revisions.GroupBy(item => item.OrderItemId).OrderBy(group => group.Key)
            .Select(group => group.OrderByDescending(item => item.RevisionNumber).First())
            .Select(item => (item.ProductNameSnapshot, item.SizeSnapshot, item.MaterialSnapshot, item.Quantity, item.ReferenceUnitPriceSnapshot))
            .ToList();
    }
}
