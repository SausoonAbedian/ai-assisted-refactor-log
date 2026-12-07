# Feature spec: optional damage waiver

**Why:** members asked to pay a small fee instead of being charged for accidental damage.

**Rules**

1. `Quote` gets an optional last parameter, `bool damageWaiver = false`. Existing calls compile unchanged, and
   without the waiver every quote is exactly as before.
2. With the waiver, a basic or plus member pays **0.50 per item per rental day** for known items, and **2.00 per
   day** for heavy items (the generator). Rental days are calendar days (the `Days:` line). The week deal does not
   apply to the waiver. Unknown items are not charged.
3. The waiver is capped at **20.00** per quote.
4. Pro members get it included: no charge.
5. The waiver is not discounted (no member discount, no coupon). It is added after the coupon and before the late
   fee, so it is part of `Net`, VAT applies to it, and points are earned on it.
6. Printed as one line after any coupon line and before any late-return line:
   `  Damage waiver: 1.50` (two decimals, current culture, like the other amounts), or for pro members
   `  Damage waiver: included`.

**Examples** (basic member, Monday, no coupon)

| Items, days | Waiver | Net | VAT | Total |
|---|---|---|---|---|
| DRL, 1 day | 0.50 | 5.00 | 1.00 | 6.00 |
| GEN + SAW, 3 days | 2.00×3 + 0.50×3 = 7.50 | 45 + 18 + 7.50 = 70.50 | 14.10 | 84.60 |
| all six items, 10 days | 0.50×5×10 + 2.00×10 = 45.00, capped | ... + 20.00 | | |

**Out of scope:** waiver on the deposit; a waiver per item; refunds.
