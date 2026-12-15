namespace IchigoPrinting.Services;

/// <summary>
/// GD7-03: Ichigo quotes VAT-inclusive prices, like a retail shop. The VAT part is shown on the quote, the
/// payment page and the email so the customer knows what the total contains.
/// Rate: 8% from 01/7/2025 to 31/12/2026 (Nghị quyết 204/2025/QH15, Nghị định 174/2025/NĐ-CP), 10% afterwards
/// unless the law is extended; the rate is stored on each quote so an old quote never changes.
/// </summary>
public static class TaxPolicy
{
    private static readonly DateTime ReducedRateEndsUtc = new(2026, 12, 31, 17, 0, 0, DateTimeKind.Utc); // 01/01/2027 00:00 Vietnam time

    public static int VatRatePercent(DateTime utcNow) => utcNow < ReducedRateEndsUtc ? 8 : 10;

    /// <summary>VAT contained in a VAT-inclusive amount, rounded to the nearest đồng.</summary>
    public static long IncludedVat(long totalInclusive, int ratePercent) =>
        ratePercent <= 0 || totalInclusive <= 0
            ? 0
            : (long)Math.Round((decimal)totalInclusive * ratePercent / (100 + ratePercent), MidpointRounding.AwayFromZero);
}
