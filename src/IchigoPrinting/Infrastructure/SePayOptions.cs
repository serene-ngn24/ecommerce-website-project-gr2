namespace IchigoPrinting.Infrastructure;

public sealed class SePayOptions
{
    public bool Enabled { get; set; }
    public bool TestMode { get; set; } = true;
    public string SecretKey { get; set; } = "";
    public string AccountNumber { get; set; } = "0000000001";
    public string AccountName { get; set; } = "ICHIGO PRINTING";
    public string Bank { get; set; } = "Vietcombank";
    public string Provider => TestMode ? "SePayTest" : "SePay";
    public bool IsConfigured => Enabled && !string.IsNullOrWhiteSpace(SecretKey) &&
        !string.IsNullOrWhiteSpace(AccountNumber) && !string.IsNullOrWhiteSpace(Bank) &&
        (TestMode || AccountNumber != "0000000001");
}
