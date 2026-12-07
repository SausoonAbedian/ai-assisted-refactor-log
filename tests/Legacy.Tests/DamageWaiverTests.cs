using System.Globalization;

namespace Legacy.Tests;

// Feature: optional damage waiver (docs/feature-spec.md). Written before the implementation.
[Collection("RentalPricer static state")]
public class DamageWaiverTests
{
    private static readonly DateTime Monday = new(2026, 4, 6);
    private static readonly DateTime Joined = new(2026, 3, 20);

    private static string Quote(string tier, string[] items, int days, bool waiver, string? coupon = null, DateTime? returned = null)
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            return new RentalPricer().Quote(tier, items, Monday, Monday.AddDays(days - 1), returned, coupon, 0, false,
                Joined, Scenario.Active, damageWaiver: waiver);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    private static string[] Lines(string quote) => quote.Split('\n');

    [Fact]
    public void Basic_member_pays_50_cents_per_item_per_day_and_it_is_taxed()
    {
        var lines = Lines(Quote("basic", new[] { "DRL" }, 1, waiver: true));

        Assert.Contains("  Damage waiver: 0.50", lines);
        Assert.Contains("Net: 5.00", lines);
        Assert.Contains("VAT 20%: 1.00", lines);
        Assert.Contains("Total: 6.00", lines);
    }

    [Fact]
    public void Heavy_items_cost_2_per_day()
    {
        var lines = Lines(Quote("basic", new[] { "GEN", "SAW" }, 3, waiver: true));

        Assert.Contains("  Damage waiver: 7.50", lines);
        Assert.Contains("Net: 70.50", lines);
        Assert.Contains("Total: 84.60", lines);
    }

    [Fact]
    public void Waiver_counts_calendar_days_not_the_week_deal_days()
    {
        // 10 days: the rental charges a ladder for 8 days (week deal), the waiver counts all 10.
        var lines = Lines(Quote("basic", new[] { "LDR" }, 10, waiver: true));

        Assert.Contains("  LDR x10d: 24.00", lines);
        Assert.Contains("  Damage waiver: 5.00", lines);
    }

    [Fact]
    public void Waiver_is_capped_at_20()
    {
        var lines = Lines(Quote("basic", new[] { "DRL", "SAW", "SND", "TIL", "LDR", "GEN" }, 10, waiver: true));

        Assert.Contains("  Damage waiver: 20.00", lines);
    }

    [Fact]
    public void Unknown_items_are_not_charged()
    {
        var lines = Lines(Quote("basic", new[] { "DRL", "XYZ" }, 1, waiver: true));

        Assert.Contains("  Damage waiver: 0.50", lines);
    }

    [Fact]
    public void Pro_members_get_it_included_at_no_charge()
    {
        var with = Lines(Quote("pro", new[] { "SAW" }, 2, waiver: true));
        var without = Lines(Quote("pro", new[] { "SAW" }, 2, waiver: false));

        Assert.Contains("  Damage waiver: included", with);
        Assert.Equal(without.Single(l => l.StartsWith("Total:")), with.Single(l => l.StartsWith("Total:")));
    }

    [Fact]
    public void Waiver_is_not_discounted_and_sits_between_coupon_and_late_fee()
    {
        var lines = Lines(Quote("plus", new[] { "SAW" }, 1, waiver: true, coupon: "SPRING10", returned: Monday.AddDays(1)));

        // SAW 6.00, plus 10% -> 5.40, SPRING10 10% -> 4.86, waiver 0.50 (not discounted), late 1 day 9.00.
        var coupon = Array.IndexOf(lines, "  Coupon SPRING10: -0.54");
        var waiver = Array.IndexOf(lines, "  Damage waiver: 0.50");
        var late = Array.IndexOf(lines, "  Late return 1d: 9.00");
        Assert.True(coupon >= 0 && waiver > coupon && late > waiver, string.Join(" | ", lines));
        Assert.Contains("Net: 14.36", lines);
    }

    [Fact]
    public void Without_the_waiver_there_is_no_waiver_line()
    {
        var text = Quote("basic", new[] { "DRL" }, 1, waiver: false);

        Assert.DoesNotContain("Damage waiver", text);
    }
}
