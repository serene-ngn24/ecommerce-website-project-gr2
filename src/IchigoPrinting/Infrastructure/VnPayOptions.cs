namespace IchigoPrinting.Infrastructure;

public sealed class VnPayOptions
{
    public bool Enabled { get; set; }
    public string PaymentUrl { get; set; } = "https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html";
    public string TmnCode { get; set; } = "";
    public string HashSecret { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
    // Transaction query (querydr) endpoint. Empty means the same Sandbox host as PaymentUrl, where the merchant is registered.
    public string ApiUrl { get; set; } = "";

    // Both VNPay Sandbox hosts: merchants registered at sandbox.vnpayment.vn/devreg and the newer sandbox.vnpaytest.vn.
    public static bool IsSandboxHost(string host) =>
        host.Equals("sandbox.vnpaytest.vn", StringComparison.OrdinalIgnoreCase) ||
        host.Equals("sandbox.vnpayment.vn", StringComparison.OrdinalIgnoreCase);

    public string QueryUrl => !string.IsNullOrWhiteSpace(ApiUrl) ? ApiUrl
        : Uri.TryCreate(PaymentUrl, UriKind.Absolute, out var payment)
            ? $"https://{payment.Host}/merchant_webapi/api/transaction"
            : "https://sandbox.vnpaytest.vn/merchant_webapi/api/transaction";
}
