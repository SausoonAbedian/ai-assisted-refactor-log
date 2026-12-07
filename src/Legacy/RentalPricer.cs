using System;
using System.Collections.Generic;

namespace Legacy
{
    // Prices a rental from the community tool library and returns the printed quote.
    // Invented rules, written for this project. Refactored from the tangled version at tag `before`, with the same
    // behaviour, quirks included: banker's rounding, culture-dependent case mapping and number formatting, the static
    // counter and warning list, calendar-year loyalty, and the expiry check against DateTime.Now.
    public class RentalPricer
    {
        public static int QuotesIssued = 0;
        public static List<string> Warnings = new List<string>();

        private const int MaxRentalDays = 60;
        private const double VatRate = 0.2;
        private const double DrillSanderBundleOff = 5;
        private const double LateRateMultiplier = 1.5;
        private const double ProLateFeeCap = 60;
        private const double WaiverPerItemDay = 0.5;
        private const double WaiverPerHeavyItemDay = 2.0;
        private const double WaiverCap = 20;

        private enum ItemKind { PowerTool, Access, Heavy }

        private sealed class CatalogItem
        {
            public CatalogItem(double dailyRate, ItemKind kind, double deposit)
            {
                DailyRate = dailyRate;
                Kind = kind;
                Deposit = deposit;
            }

            public double DailyRate { get; }
            public ItemKind Kind { get; }
            public double Deposit { get; }
        }

        private static readonly Dictionary<string, CatalogItem> Catalog = new Dictionary<string, CatalogItem>
        {
            ["DRL"] = new CatalogItem(4.5, ItemKind.PowerTool, 0),
            ["SAW"] = new CatalogItem(6.0, ItemKind.PowerTool, 0),
            ["SND"] = new CatalogItem(5.25, ItemKind.PowerTool, 0),
            ["TIL"] = new CatalogItem(9.0, ItemKind.PowerTool, 40),
            ["LDR"] = new CatalogItem(3.0, ItemKind.Access, 0),
            ["GEN"] = new CatalogItem(15.0, ItemKind.Heavy, 100),
        };

        // Unrounded charge for one item over the rental. Heavy items: every day at the full rate. Others: each full
        // week is charged as 5 days; power tools add 25% for each Saturday or Sunday in the period.
        private static double ItemCharge(CatalogItem item, DateTime start, int days)
        {
            double rate = item.DailyRate;
            if (item.Kind == ItemKind.Heavy)
            {
                return rate * days;
            }
            int chargedDays = days;
            int weeks = days / 7;
            if (weeks > 0)
            {
                chargedDays = days - weeks * 2;
            }
            int weekendDays = 0;
            if (item.Kind == ItemKind.PowerTool)
            {
                for (int i = 0; i < days; i++)
                {
                    var d = start.Date.AddDays(i);
                    if (d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday)
                    {
                        weekendDays++;
                    }
                }
            }
            return rate * chargedDays + rate * 0.25 * weekendDays;
        }

        private enum Tier { Basic, Plus, Pro }

        // Printed name of a tier, as in the quote ("Member tier: pro").
        private static string TierName(Tier tier) => tier == Tier.Pro ? "pro" : tier == Tier.Plus ? "plus" : "basic";

        // Unknown tiers and expired memberships fall back to basic, with a warning.
        // ToLower() uses the current culture on purpose: that is the original behaviour (see QuirkTests).
        private static Tier ResolveTier(string tier, DateTime memberExpires)
        {
            string name = tier == null ? "basic" : tier.Trim().ToLower();
            Tier t;
            if (name == "pro") t = Tier.Pro;
            else if (name == "plus") t = Tier.Plus;
            else
            {
                if (name != "basic")
                {
                    Warnings.Add("unknown tier " + tier + ", using basic");
                }
                t = Tier.Basic;
            }
            if (memberExpires < DateTime.Now)
            {
                if (t != Tier.Basic)
                {
                    Warnings.Add("membership expired, using basic");
                }
                t = Tier.Basic;
            }
            return t;
        }

        // Plus: 10% of the rental. Pro: 15% of the rental without heavy items. Plus 2% of the rental when the
        // calendar years between joining and the start differ by more than 5 (calendar years, not elapsed years).
        private static double MemberDiscount(Tier t, double rental, double genRental, DateTime start, DateTime memberSince)
        {
            double discount = 0;
            if (t == Tier.Plus)
            {
                discount = rental * 0.10;
            }
            else if (t == Tier.Pro)
            {
                discount = (rental - genRental) * 0.15;
            }
            if (start.Year - memberSince.Year > 5)
            {
                discount += rental * 0.02;
            }
            return Math.Round(discount, 2);
        }

        // At most one coupon. Returns the subtotal after it; adds a quote line when it applies, a warning when not.
        // ToUpper() uses the current culture, as in the original.
        private static double ApplyCoupon(string coupon, double sub, DateTime start, DateTime memberSince, List<string> lines)
        {
            if (coupon == null || coupon.Trim() == "")
            {
                return sub;
            }
            string c = coupon.Trim().ToUpper();
            if (c == "SPRING10")
            {
                if (start.Month >= 3 && start.Month <= 5)
                {
                    double cd = Math.Round(sub * 0.10, 2);
                    sub -= cd;
                    lines.Add("  Coupon SPRING10: -" + cd.ToString("F2"));
                }
                else
                {
                    Warnings.Add("SPRING10 only valid March to May");
                }
            }
            else if (c == "FLAT5")
            {
                if (sub >= 25)
                {
                    sub -= 5;
                    // A literal on purpose, like the bundle line: "-5.00" in every culture.
                    lines.Add("  Coupon FLAT5: -5.00");
                }
                else
                {
                    Warnings.Add("FLAT5 needs 25.00 or more");
                }
            }
            else if (c == "NEWBIE")
            {
                if ((start - memberSince).TotalDays <= 30)
                {
                    double cd = Math.Round(sub * 0.2, 2);
                    sub -= cd;
                    lines.Add("  Coupon NEWBIE: -" + cd.ToString("F2"));
                }
                else
                {
                    Warnings.Add("NEWBIE only in the first 30 days");
                }
            }
            else
            {
                Warnings.Add("unknown coupon " + coupon);
            }
            return sub;
        }

        // 1.5 times the daily rates of all known items for each day after the end date; pro members pay at most 60.
        private static double LateFee(Tier t, DateTime end, DateTime? returned, double dailySum, List<string> lines)
        {
            if (!returned.HasValue || returned.Value.Date <= end.Date)
            {
                return 0;
            }
            int lateDays = (returned.Value.Date - end.Date).Days;
            double late = lateDays * dailySum * LateRateMultiplier;
            if (t == Tier.Pro && late > ProLateFeeCap)
            {
                late = ProLateFeeCap;
            }
            late = Math.Round(late, 2);
            lines.Add("  Late return " + lateDays + "d: " + late.ToString("F2"));
            return late;
        }

        // Each whole 100 points takes 1.00 off, up to half the total (rounded down to whole units). Returns the
        // amount taken off.
        private static int RedeemPoints(int points, double total, List<string> lines)
        {
            int hundreds = points / 100;
            double maxOff = total / 2;
            if (hundreds > maxOff)
            {
                hundreds = (int)maxOff;
            }
            int pointsUsed = hundreds * 100;
            lines.Add("  Points used " + pointsUsed + ": -" + hundreds.ToString("F2"));
            return hundreds;
        }

        // Optional damage waiver (docs/feature-spec.md): per item per calendar day, heavy items cost more, capped;
        // included for pro members. Not discounted; taxed with the rest of Net.
        private static double DamageWaiver(Tier t, int items, int heavyItems, int days, List<string> lines)
        {
            if (t == Tier.Pro)
            {
                lines.Add("  Damage waiver: included");
                return 0;
            }
            double waiver = Math.Round(Math.Min(WaiverCap, (items * WaiverPerItemDay + heavyItems * WaiverPerHeavyItemDay) * days), 2);
            lines.Add("  Damage waiver: " + waiver.ToString("F2"));
            return waiver;
        }

        public string Quote(string tier, string[] items, DateTime start, DateTime end, DateTime? returned,
            string coupon, int points, bool usePoints, DateTime memberSince, DateTime memberExpires,
            bool damageWaiver = false)
        {
            Warnings.Clear();
            if (items == null || items.Length == 0)
            {
                return "ERROR: no items";
            }
            if (end < start)
            {
                return "ERROR: bad dates";
            }
            int days = (end.Date - start.Date).Days + 1;
            if (days > MaxRentalDays)
            {
                return "ERROR: too long";
            }

            Tier t = ResolveTier(tier, memberExpires);

            QuotesIssued++;
            var lines = new List<string>();
            lines.Add("Quote #" + QuotesIssued);
            lines.Add("Member tier: " + TierName(t));
            lines.Add("Days: " + days);

            double rental = 0;
            double genRental = 0;
            double dailySum = 0;
            double deposit = 0;
            bool hasDrill = false;
            bool hasSander = false;
            int waiverItems = 0;
            int waiverHeavyItems = 0;
            foreach (var raw in items)
            {
                string code = raw.Trim().ToUpper();
                if (!Catalog.TryGetValue(code, out var item))
                {
                    Warnings.Add("unknown item " + raw + " skipped");
                    continue;
                }
                deposit += item.Deposit;
                if (code == "DRL") hasDrill = true;
                if (code == "SND") hasSander = true;
                dailySum += item.DailyRate;
                if (item.Kind == ItemKind.Heavy) waiverHeavyItems++; else waiverItems++;

                double itemTotal = ItemCharge(item, start, days);
                if (item.Kind == ItemKind.Heavy)
                {
                    genRental += itemTotal; // before rounding, as in the original
                }
                itemTotal = Math.Round(itemTotal, 2);
                rental += itemTotal;
                lines.Add("  " + code + " x" + days + "d: " + itemTotal.ToString("F2"));
            }
            if (dailySum == 0)
            {
                return "ERROR: no known items";
            }

            if (hasDrill && hasSander)
            {
                rental -= DrillSanderBundleOff;
                // A literal, not DrillSanderBundleOff.ToString("F2"): the original prints "-5.00" in every culture.
                lines.Add("  Bundle drill+sander: -5.00");
            }

            double discount = MemberDiscount(t, rental, genRental, start, memberSince);
            if (discount > 0)
            {
                lines.Add("  Member discount: -" + discount.ToString("F2"));
            }
            double sub = rental - discount;

            sub = ApplyCoupon(coupon, sub, start, memberSince, lines);

            double waiver = 0;
            if (damageWaiver)
            {
                waiver = DamageWaiver(t, waiverItems, waiverHeavyItems, days, lines);
            }

            double late = LateFee(t, end, returned, dailySum, lines);

            double net = sub + waiver + late;
            double vat = Math.Round(net * VatRate, 2);
            double total = net + vat;

            if (usePoints && points >= 100)
            {
                total -= RedeemPoints(points, total, lines);
            }

            if (t == Tier.Pro)
            {
                deposit = deposit / 2;
            }

            int earned = (int)Math.Floor(total) * (t == Tier.Pro ? 2 : 1);

            lines.Add("Net: " + net.ToString("F2"));
            lines.Add("VAT 20%: " + vat.ToString("F2"));
            lines.Add("Total: " + Math.Round(total, 2).ToString("F2"));
            lines.Add("Deposit (refundable): " + deposit.ToString("F2"));
            lines.Add("Points earned: " + earned);
            foreach (var w in Warnings)
            {
                lines.Add("Warning: " + w);
            }
            return string.Join("\n", lines);
        }
    }
}
