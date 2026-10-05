namespace OfferHub.Domain.Quotations;

/// <summary>
/// Calculates BV1, BV2 and BV3 for a quotation.
/// </summary>
/// <remarks>
/// The formulas are copied from the "Kalkulationsskema" sheet of the current quotation workbook,
/// including its quirks, so results can be compared one-to-one with Excel:
/// <list type="bullet">
/// <item>BV1 = fraction BV1 + |fee profit| + internal transport (I35 = J74 + J108 + I210).</item>
/// <item>BV2 = fraction BV1 + |fee profit| + transport profit + container profit (I37 = J74 + J108 + J142 + J176).
/// Internal transport is not included.</item>
/// <item>BV3 = BV2 + handling costs (I39 = I37 + K210).</item>
/// </list>
/// </remarks>
public static class BvCalculator
{
    private const decimal KgPerTon = 1000m;

    public static BvResult Calculate(QuotationLines lines)
    {
        ArgumentNullException.ThrowIfNull(lines);

        // I34 = E74 / 1000
        var totalVolumeTons = lines.Fractions.Sum(f => f.AnnualVolumeKg) / KgPerTon;

        // J74
        var fractionBv1 = lines.Fractions.Sum(f => f.Bv1);

        // J108 = ABS(SUM(J78:J107))
        var feeProfit = Math.Abs(lines.Fees.Sum(f => f.Profit));

        // J142
        var transportProfit = lines.Transports.Sum(t => t.Profit);

        // J176
        var containerProfit = lines.Containers.Sum(c => c.Profit);

        // I210
        var internalTransport = lines.FractionCosts.Sum(c => c.InternalTransportTotal);

        // K210
        var handlingCosts = lines.FractionCosts.Sum(c => c.HandlingCostTotal);

        // E37 = ABS(I74) + ABS(I108) + ABS(I142) + ABS(H176), where I74 already sums absolute fraction revenues.
        var numericRevenue =
            lines.Fractions.Sum(f => Math.Abs(f.Revenue))
            + Math.Abs(lines.Fees.Sum(f => f.Revenue))
            + Math.Abs(lines.Transports.Sum(t => t.Revenue))
            + Math.Abs(lines.Containers.Sum(c => c.AnnualRent));

        var bv1 = fractionBv1 + feeProfit + internalTransport;
        var bv2 = fractionBv1 + feeProfit + transportProfit + containerProfit;
        var bv3 = bv2 + handlingCosts;

        return new BvResult(totalVolumeTons, numericRevenue, bv1, bv2, bv3);
    }
}
