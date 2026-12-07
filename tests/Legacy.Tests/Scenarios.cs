namespace Legacy.Tests;

// One input to RentalPricer.Quote. Dates are chosen far from "now" so the hidden DateTime.Now check is stable:
// Active expires in 2099, Expired expired in 2000.
public sealed record Scenario(
    string Name, string? Tier, string[]? Items, DateTime Start, DateTime End, DateTime? Returned,
    string? Coupon, int Points, bool UsePoints, DateTime MemberSince, DateTime MemberExpires)
{
    public static readonly DateTime Active = new(2099, 12, 31);
    public static readonly DateTime Expired = new(2000, 1, 1);
    public static readonly DateTime LongAgo = new(2015, 6, 1);
    public static readonly DateTime Recent = new(2026, 3, 20);

    public override string ToString() => Name;

    // 2026-04-06 is a Monday; 2026-04-11/12 is a weekend.
    public static IEnumerable<Scenario> All() => new[]
    {
        new Scenario("basic-one-drill-weekday", "basic", new[] { "DRL" }, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("basic-saw-over-weekend", "basic", new[] { "SAW" }, D(4, 10), D(4, 13), null, null, 0, false, Recent, Active),
        new Scenario("plus-ladder-and-drill", "plus", new[] { "LDR", "DRL" }, D(4, 6), D(4, 8), null, null, 0, false, Recent, Active),
        new Scenario("pro-generator-excluded-from-discount", "pro", new[] { "GEN", "SAW" }, D(4, 6), D(4, 9), null, null, 0, false, Recent, Active),
        new Scenario("week-deal-ten-days", "basic", new[] { "SND", "LDR", "GEN" }, D(4, 6), D(4, 15), null, null, 0, false, Recent, Active),
        new Scenario("two-weeks-pro-tile-deposit", "pro", new[] { "TIL" }, D(4, 6), D(4, 19), null, null, 0, false, Recent, Active),
        new Scenario("bundle-drill-sander", "basic", new[] { "DRL", "SND" }, D(4, 6), D(4, 7), null, null, 0, false, Recent, Active),
        new Scenario("loyalty-over-five-years", "plus", new[] { "SAW" }, D(4, 6), D(4, 8), null, null, 0, false, LongAgo, Active),
        new Scenario("spring-coupon-in-april", "basic", new[] { "SAW", "LDR" }, D(4, 6), D(4, 8), null, "spring10", 0, false, Recent, Active),
        new Scenario("spring-coupon-in-june", "basic", new[] { "SAW" }, D(6, 1), D(6, 2), null, "SPRING10", 0, false, Recent, Active),
        new Scenario("flat5-enough", "basic", new[] { "TIL" }, D(4, 6), D(4, 8), null, " FLAT5 ", 0, false, Recent, Active),
        new Scenario("flat5-too-small", "basic", new[] { "LDR" }, D(4, 6), D(4, 6), null, "FLAT5", 0, false, Recent, Active),
        new Scenario("newbie-in-first-month", "basic", new[] { "DRL" }, D(4, 6), D(4, 7), null, "NEWBIE", 0, false, Recent, Active),
        new Scenario("newbie-too-late", "basic", new[] { "DRL" }, D(4, 6), D(4, 7), null, "NEWBIE", 0, false, LongAgo, Active),
        new Scenario("unknown-coupon", "basic", new[] { "DRL" }, D(4, 6), D(4, 6), null, "FREE", 0, false, Recent, Active),
        new Scenario("late-return-basic", "basic", new[] { "SAW", "LDR" }, D(4, 6), D(4, 7), D(4, 10), null, 0, false, Recent, Active),
        new Scenario("late-return-pro-capped", "pro", new[] { "GEN", "TIL" }, D(4, 6), D(4, 7), D(4, 12), null, 0, false, Recent, Active),
        new Scenario("returned-on-time", "basic", new[] { "SAW" }, D(4, 6), D(4, 7), D(4, 7), null, 0, false, Recent, Active),
        new Scenario("points-capped-at-half", "plus", new[] { "DRL" }, D(4, 6), D(4, 6), null, null, 5000, true, Recent, Active),
        new Scenario("points-whole-hundreds", "basic", new[] { "GEN" }, D(4, 6), D(4, 8), null, null, 450, true, Recent, Active),
        new Scenario("points-not-used", "basic", new[] { "GEN" }, D(4, 6), D(4, 8), null, null, 450, false, Recent, Active),
        new Scenario("expired-pro-becomes-basic", "pro", new[] { "SAW" }, D(4, 6), D(4, 7), null, null, 0, false, Recent, Expired),
        new Scenario("unknown-tier-and-item", "gold", new[] { "SAW", "XYZ" }, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("tier-case-and-spaces", " PRO ", new[] { " drl " }, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("null-tier", null, new[] { "LDR" }, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("everything-at-once", "pro", new[] { "DRL", "SND", "GEN", "TIL", "LDR", "SAW" }, D(4, 4), D(4, 17), D(4, 20), "SPRING10", 900, true, LongAgo, Active),
        // Boundaries added after mutation testing showed they were not pinned.
        new Scenario("flat5-exactly-25", "basic", new[] { "DRL", "SND", "SND", "GEN" }, D(4, 6), D(4, 6), null, "FLAT5", 0, false, Recent, Active),
        new Scenario("newbie-day-30", "basic", new[] { "DRL" }, D(4, 6), D(4, 6), null, "NEWBIE", 0, false, D(3, 7), Active),
        new Scenario("newbie-day-31", "basic", new[] { "DRL" }, D(4, 6), D(4, 6), null, "NEWBIE", 0, false, D(3, 6), Active),
        new Scenario("loyalty-year-difference-exactly-5", "basic", new[] { "SAW" }, D(4, 6), D(4, 6), null, null, 0, false, new DateTime(2021, 1, 1), Active),
        new Scenario("loyalty-counts-calendar-years", "basic", new[] { "SAW" }, D(4, 6), D(4, 6), null, null, 0, false, new DateTime(2020, 12, 31), Active),
        new Scenario("late-pro-63-capped-to-60", "pro", new[] { "SAW", "DRL" }, D(4, 6), D(4, 6), D(4, 10), null, 0, false, Recent, Active),
        new Scenario("error-no-items", "basic", Array.Empty<string>(), D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("error-null-items", "basic", null, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
        new Scenario("error-end-before-start", "basic", new[] { "DRL" }, D(4, 6), D(4, 5), null, null, 0, false, Recent, Active),
        new Scenario("error-too-long", "basic", new[] { "DRL" }, D(4, 1), D(5, 31), null, null, 0, false, Recent, Active),
        new Scenario("exactly-sixty-days", "basic", new[] { "DRL" }, D(4, 1), D(5, 30), null, null, 0, false, Recent, Active),
        new Scenario("error-only-unknown-items", "basic", new[] { "XYZ" }, D(4, 6), D(4, 6), null, null, 0, false, Recent, Active),
    };

    private static DateTime D(int month, int day) => new(2026, month, day);
}
