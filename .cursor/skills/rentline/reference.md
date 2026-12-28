# RentLine reference

Source of truth for commands, money, notices, tables, and the 56 scenarios.

## Who sees the amount

| Role | Amount |
|------|--------|
| Owner | Every flat |
| Tenant | Own flat only |
| Manager | Building they run, so they can enter charge and payment |
| Guard | Never. Name and flat number only |

## Roles

**Owner** — create building and flats, set monthly rent, set late-fee rule, appoint manager and guard, see every amount, read every complaint, receive complaint and payment email, approve move-out including damage. Does not move tenants. Does not work the gate.

**Tenant** — own stay amounts, payment email, complaint for occupied flat, confirm or dispute completed maintenance, approve guest by name and date, after move-out still see own statement. Refused for another flat's amount. Does not move in or out. Does not post a charge.

**Manager** — move-in and move-out, record deposit, monthly charges, payments, adjustments with a reason, see building amounts, receive maintenance email, assign worker/flat/time. Does not change late-fee rule, does not approve move-out, does not open another building.

**Guard** — current tenant name, phone, and flat, complaint email with no amount, check in approved guest for today, check in worker only when a repair is assigned for that flat today. Does not create a repair, record a payment, or move a tenant.

## Modules

| Module | What it does |
|--------|----------------|
| Authentication | Register a tenant. Owner creates manager and guard. Login starts this run as that role. |
| Building and flats | One building, flats, monthly rent, late-fee rule. |
| Occupancy | Who lives in each flat today. One current tenant per flat. |
| Rent ledger | Insert-only: charge, payment, adjustment, deposit, late fee, damage. |
| Payments | Receipts, allocation to oldest open charge, email to tenant and owner. |
| Late fee | One fee per open charge, only after grace, from the owner's rule. |
| Complaints | Tenant submits. Email owner and guard. Maintenance also emails manager. |
| Gate | Guest approval, and guard check-in for guest or worker. |
| Move-out statement | Stay lines in time order. Owner approves deposit application. |
| Email | Complaint notices to owner and guard. Payment receipts to tenant and owner. |
| Audit | Who moved a tenant, who adjusted money, who assigned a repair. |

## Commands

Login:

```
rentline login --email asha@example.com
```

Password at the prompt. Prints the role, for example `TENANT`. Wrong password exits `2`.

Building:

```
rentline building create --name "Lakeview Residency" --due-day 5 --grace-days 3 --fee FIXED --fee-amount 500
rentline flat add --number B-204 --rent 18000
rentline staff add --email manager@example.com --role MANAGER
```

Occupancy:

```
rentline move-in --flat B-204 --tenant asha@example.com --date 2026-04-01 --deposit 36000
rentline occupancy
rentline move-out --flat B-204
rentline move-out approve --flat B-204 --damage 1500 --note "Broken bedroom latch"
```

Ledger:

```
rentline rent-run --period 2026-04
rentline pay --flat B-204 --amount 10000 --date 2026-04-04 --method UPI --reference UPI-88421 --key 7c1a
rentline statement --flat B-204
rentline fees
```

`rentline fees` does not accept a fee amount. `rentline pay` does not name which charge to close and does not accept a card number. Payment of zero or less is refused.

Complaints and repairs:

```
rentline complaint add --category SECURITY --description "Unknown person at the door of B-204 after 11 pm"
rentline repair confirm --flat B-204
```

Categories: `MAINTENANCE`, `NOISE`, `SECURITY`, `CLEANLINESS`, `OTHER`.

Gate:

```
rentline gate check-in --flat B-204 --name "Neha Sharma" --kind GUEST
```

Kind is `GUEST` or `WORKER`.

## Business rules

1. Roles are Owner, Tenant, Manager, Guard. Each login has one role.
2. A flat is vacant, or it has one current tenant. Manager moves in and out.
3. Amount is shown to tenant (own flat) and owner (every flat).
4. Amount means monthly rent, charges, payments, deposit, late fee, and balance.
5. Manager sees amounts for the building they run. Manager cannot change the fee the owner set.
6. Guard sees tenant name, tenant phone, and flat number. Guard is not shown an amount.
7. Tenant asking for another flat's amount is refused.
8. A money line is inserted and never edited. Balance is the sum of lines on that stay.
9. A new stay starts at zero. Previous tenant lines stay on the previous stay.
10. Late fee follows owner rule: due day, grace days, then one fixed fee or one percent, and only while the charge is still open.
11. Tenant submits a complaint for the flat they occupy. Save first, then email owner and guard. Email states flat, tenant, category, description. No amount.
12. Maintenance complaint also creates a repair. Manager is emailed and assigns the worker. Only the tenant confirms.
13. Manager records a payment the office already received. Apply to oldest open charge, store one receipt, email amount and balance to tenant and owner. Guard is not a recipient.
14. Guard checks in a guest only when that tenant approved the name for that date, and a worker only when a repair is assigned for that flat that day.

## Application flow

**Move-in.** Manager selects a flat. Occupied flat is rejected. Manager sets tenant, move-in date, deposit. Deposit is a line on the new stay. Guard list shows the new name. New stay has none of the previous tenant's charges.

**Payment.** Rent run creates one charge per occupied flat for that month. Vacant skipped. Same month does not create a second charge. Manager records payment with an idempotency key. Store the key before writing the receipt. Same key prints the original receipt and does not post again. New key records a new payment. Apply to oldest open charge, then oldest open fee. Remainder stays as credit on that stay. Original charge amount is unchanged. Correction is a new adjustment line and requires a reason. Then email tenant and owner: flat, amount received, receipt reference, remaining balance.

**Late fee.** Owner or manager runs `rentline fees`. Inside due day plus grace days, post nothing. Payment on the last grace day posts nothing. Paid charge posts nothing. Charge that already has a late-fee line posts nothing. Otherwise post one fee from the building rule. FIXED posts `lateFeeAmount`. PERCENT posts the percent of the open balance, midpoint rounding.

**Complaint.** Save first, then email. Same category already open on that flat within 7 days links to the existing complaint; no second email. MAINTENANCE also emails manager and opens a repair. Manager records worker, flat number, and time. Tenant confirms only when status is Completed. If email cannot be sent, complaint remains saved.

**Gate.** Tenant pre-approves a guest name for a date. Guard checks that guest in, or refuses a name that was not approved. Worker only when that flat has a repair assigned for that date. Tenant's next login prints the check-in. Guard occupancy list has no balance.

**Move-out.** Manager records move-out. Flat becomes vacant. Statement lists that stay's lines in time order. Damage is a new line. Deposit line stays as collected. Owner approves. Program writes deposit-applied lines. Next tenant stay starts at zero.

## Ledger line types

`CHARGE`, `PAYMENT`, `ADJUSTMENT`, `DEPOSIT_COLLECTED`, `DEPOSIT_APPLIED`, `LATE_FEE`, `DAMAGE`

Unique protection: one current stay per flat, one rent charge per stay per month, one late fee per charge, one row per payment idempotency key.

## Notices

Complaint email to owner and guard: flat, tenant name, category, description, time. No rent, charge, payment, or balance.

Payment email to tenant and owner only: flat, amount received, reference, remaining balance.

## Database tables

Users, Buildings, BuildingStaff, Flats, Stays, LedgerLines, PaymentReceipts, Repairs, RepairAssignments, GuestApprovals, Complaints, GateEntries, EmailLog, AuditLogs.

- Users: name, email, password hash, role
- Buildings: name, time zone, due day, grace days, fee type, fee amount
- BuildingStaff: building, user, MANAGER or GUARD
- Flats: building, flat number, monthly rent
- Stays: flat, tenant, move-in, move-out, whether current
- LedgerLines: stay, type, amount, period, reason, charge id, who posted it, when
- PaymentReceipts: stay, amount, payment date, method, reference, idempotency key (unique)
- Repairs: stay, flat, category, priority, status
- RepairAssignments: repair, worker name, phone, flat number, scheduled time
- GuestApprovals: flat, guest name, date
- Complaints: stay, flat, category, description, status, submitted time
- GateEntries: building, flat, person, kind, time, guard
- EmailLog: recipient role, recipient email, subject, related complaint or receipt, sent time, result
- AuditLogs: who, what, which record, when

## 56 scenarios

Access and setup: 1 owner creates building and B-204. 2 owner assigns manager and guard. 3 another owner refused, exit 1. 4 manager cannot change late-fee rule. 5 tenant cannot assign staff. 6 guard asking for statement refused.

Occupancy: 7 manager moves tenant into vacant flat. 8 second current tenant rejected. 9 move out then new tenant in. 10 tenant cannot move self. 11 guard list is name, phone, and flat only. 12 new tenant cannot read previous stay. 13 previous tenant can still read own statement. 14 deposit is a line on the new stay only.

Ledger: 15 April rent run charges every occupied flat once. 16 vacant not charged. 17 second April run adds nothing. 18 payment 10000 leaves 18000 charge unchanged. 19 balance equals sum of lines. 20 payment applies to oldest open charge. 21 same idempotency key returns same receipt. 22 new key records second payment. 23 adjustment without reason rejected. 24 tenant of A refused for B statement. 25 payment emails tenant and owner. 26 guard is not a payment-email recipient.

Late fees: 27 no fee while 3 grace days open. 28 payment on last grace day creates no fee. 29 day after grace posts one fee of 500. 30 fee command again posts no second fee. 31 paid charge gets no fee. 32 command that sends its own fee amount is refused.

Repairs: 33 tenant creates plumbing request for own flat. 34 repair for another flat refused. 35 same category within 7 days links. 36 different category opens new request. 37 assignment stores worker, flat, time. 38 only tenant confirms completed repair. 39 dispute returns to In progress. 40 jump from Requested to Confirmed rejected.

Complaints: 41 tenant submits security complaint for own flat. 42 owner email has flat, category, description. 43 guard email has no amount. 44 complaint for another flat refused. 45 same category within 7 days links and does not send second email. 46 maintenance emails manager and opens a repair.

Gate: 47 tenant pre-approves Neha Sharma for a date. 48 guard checks Neha in that date. 49 guest with no approval refused. 50 worker only when repair assigned that day. 51 guard from another building refused. 52 guard cannot record a payment.

Move-out: 53 statement lists deposit, charges, payments in time order. 54 damage is a new line; deposit stays as collected. 55 owner approval writes deposit-applied lines and does not delete deposit. 56 next tenant stay starts at zero.

## Solution requirements

Console C# on .NET. SQLite created by the program. One solution. Folder names follow rsg-api: Controllers, Services, Repositories, Models, Entities, EmailTemplates, Helpers, Extensions, UnitTests. OOP and clean-code rules visible. Access rules each in their own class. Insert-only ledger, oldest-charge allocation, payment receipt, late-fee command. Complaint email with no amount. Payment email to tenant and owner. Injected clock. Login with password prompt and role check on every command. Unit tests for the 56 scenarios. Exit codes 0 / 1 / 2. Git history in small commits by phase.
