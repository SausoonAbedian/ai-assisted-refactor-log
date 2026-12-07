using System.Globalization;

namespace Legacy.Tests;

// Behaviour the golden master can't see or deliberately masks: the static counter, the shared Warnings list,
// culture-dependent formatting and the real clock. Pinned so a refactor can't change them by accident.
[Collection("RentalPricer static state")]
public class QuirkTests
{
    private static readonly DateTime Monday = new(2026, 4, 6);

    private static string Quote(string tier, string[] items, DateTime expires, string? coupon = null) =>
        new RentalPricer().Quote(tier, items, Monday, Monday, null, coupon, 0, false, new DateTime(2026, 3, 20), expires);

    [Fact]
    public void Each_successful_quote_increments_the_shared_counter_and_prints_it()
    {
        var before = RentalPricer.QuotesIssued;

        var first = Quote("basic", new[] { "DRL" }, Scenario.Active);
        var second = new RentalPricer().Quote("basic", new[] { "DRL" }, Monday, Monday, null, null, 0, false, Monday, Scenario.Active);

        Assert.Equal(before + 2, RentalPricer.QuotesIssued);
        Assert.StartsWith($"Quote #{before + 1}\n", first);
        Assert.StartsWith($"Quote #{before + 2}\n", second);
    }

    [Theory]
    [InlineData("ERROR: no items", new string[0])]
    [InlineData("ERROR: no known items", new[] { "XYZ" })]
    public void Errors_before_pricing_do_not_count_but_unknown_items_do(string expected, string[] items)
    {
        var before = RentalPricer.QuotesIssued;

        var result = Quote("basic", items, Scenario.Active);

        Assert.Equal(expected, result);
        // "no items" returns before the counter; "no known items" returns after it, so it still counts.
        Assert.Equal(expected == "ERROR: no items" ? before : before + 1, RentalPricer.QuotesIssued);
    }

    [Fact]
    public void Warnings_list_is_shared_and_holds_the_last_quotes_warnings()
    {
        Quote("gold", new[] { "DRL" }, Scenario.Active, coupon: "FREE");
        Assert.Equal(new[] { "unknown tier gold, using basic", "unknown coupon FREE" }, RentalPricer.Warnings);

        Quote("basic", new[] { "DRL" }, Scenario.Active);
        Assert.Empty(RentalPricer.Warnings);
    }

    [Fact]
    public void Amounts_are_formatted_with_the_current_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var text = Quote("basic", new[] { "DRL" }, Scenario.Active);
            Assert.Contains("Total: 5,40", text);

            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            text = Quote("basic", new[] { "DRL" }, Scenario.Active);
            Assert.Contains("Total: 5.40", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Codes_and_tiers_are_case_mapped_with_the_current_culture()
    {
        // Added during the refactor: the golden master runs under the invariant culture, so it can't see this.
        // Turkish maps "i" to dotted "İ" and "I" to dotless "ı", so "til" and "BASIC" stop matching.
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            var text = Quote("BASIC", new[] { "til", "SAW" }, Scenario.Active, coupon: "spring10");

            Assert.Contains("Warning: unknown tier BASIC, using basic", text);
            Assert.Contains("Warning: unknown item til skipped", text);
            Assert.Contains("Warning: unknown coupon spring10", text);
            Assert.Contains("SAW x1d", text);

            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            text = Quote("BASIC", new[] { "til", "SAW" }, Scenario.Active, coupon: "spring10");
            Assert.DoesNotContain("Warning", text);
            Assert.Contains("TIL x1d", text);
            Assert.Contains("Coupon SPRING10", text);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    [Fact]
    public void Membership_expiry_is_checked_against_the_real_clock_not_the_rental_dates()
    {
        // The rental is in April 2026 either way; only the expiry relative to DateTime.Now matters.
        var stillValid = Quote("pro", new[] { "SAW" }, DateTime.Now.AddDays(1));
        var justExpired = Quote("pro", new[] { "SAW" }, DateTime.Now.AddDays(-1));

        Assert.Contains("Member tier: pro", stillValid);
        Assert.Contains("Member tier: basic", justExpired);
        Assert.Contains("Warning: membership expired, using basic", justExpired);
    }

    [Fact]
    public void Expired_basic_member_gets_no_expiry_warning()
    {
        var text = Quote("basic", new[] { "SAW" }, Scenario.Expired);
        Assert.DoesNotContain("expired", text);
    }
}
