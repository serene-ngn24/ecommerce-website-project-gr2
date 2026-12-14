namespace IchigoPrinting.Infrastructure;

public sealed class VnPayOptions
{
    public bool Enabled { get; set; }
    public string PaymentUrl { get; set; } = "https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html";
    public string TmnCode { get; set; } = "";
    public string HashSecret { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
}
