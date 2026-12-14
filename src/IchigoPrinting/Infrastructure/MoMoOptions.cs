namespace IchigoPrinting.Infrastructure;

public sealed class MoMoOptions
{
    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "https://test-payment.momo.vn";
    public string PartnerCode { get; set; } = "";
    public string AccessKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public string PublicBaseUrl { get; set; } = "";
}
