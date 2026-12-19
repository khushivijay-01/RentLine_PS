---
name: rentline
description: >-
  RentLine apartment maintenance and rent ledger: C# .NET console app, SQLite,
  roles Owner/Tenant/Manager/Guard, occupancy, insert-only ledger, payments,
  late fees, complaints, gate. Use when working in the RentLine repo, explaining
  the spec, scaffolding Cli/Core/Rules/Infrastructure/Notices/Tests, or
  implementing commands, rules, ledger, fees, complaints, or gate check-in.
---

# RentLine

Read this file first. For commands, tables, scenarios, and the full business rules, read [reference.md](reference.md).

RentLine is a **console** application for one building. The person runs a command. The program prints the result. This version has **no web API and no website**. The CLI in `Cli/` is the user interface. Core, Rules, Infrastructure, and Notices are the backend.

## Current repo

- Workspace: `c:\fullstacktraining\RentLine`
- Target: `net10.0` console (`src/RentLine`) and MSTest (`tests/RentLine.Tests`)
- Solution `RentLine.slnx` lists both projects; tests reference the console app
- `Microsoft.Data.Sqlite` 11.0.1 is on the console project
- Folders exist: `Cli`, `Core`, `Rules`, `Infrastructure`, `Notices`
- `Program.cs` starts the CLI and creates `rentline.db` on first run
- Schema is created in `Infrastructure`; CLI prints usage and exits 2 when no command is given
- Login, services, repositories, and real tests are not built yet
- Git has no commits; all files are untracked
- Update this section when the scaffold or a phase is actually in the repo

## Hard constraints

- Roles: Owner, Tenant, Manager, Guard. One role per login. Check the role before every read or write.
- One building. One current tenant per flat, or vacant.
- Manager moves tenants in and out. Owner does not. Tenant does not.
- Ledger lines are insert-only. Never update or delete a line. Balance is the sum of lines on that stay.
- A new stay starts at zero. Previous tenant lines stay on the previous stay.
- Amounts are `decimal`. The program computes fees and balances. A fee amount on the command is refused.
- Guard never sees an amount: no rent, charge, payment, deposit, or balance. Guard occupancy is name + flat number.
- Tenant sees only their own stay. Another flat's amount is refused (exit 1).
- Manager sees amounts for the building they run. Manager cannot change the late-fee rule.
- SQL only in repositories, always parameterized.
- One public class per file. File name matches the class name.
- Exit codes: `0` finished, `1` rule refused, `2` invalid input. Wrong password is `2`.
- Password is prompted. It is never placed on the command line.
- No card numbers. Payments are already received by the office.
- Email failure does not roll back a saved complaint. Report that the notice was not sent.
- Out of scope: lease, renewal, proration, AI, vendor login, card capture, worker accounts, website.

## Folders

```
Cli/             Program entry, command reading, password prompt
Core/            Stays, ledger, repairs, gate. Models and service interfaces
Rules/           Access rules, allocation, late-fee rule
Infrastructure/  SQLite connection and repositories
Notices/         Complaint email and payment email
Tests/           Rules, ledger, fee command, wrong-role cases
```

Suggested solution layout:

- `src/RentLine` — console app (`Cli`, `Core`, `Rules`, `Infrastructure`, `Notices`)
- `tests/RentLine.Tests` — xUnit tests for the 56 scenarios

## Design that must be visible

- `IAccessRule` + one class per check. Service loops the list. A new check is a new class.
- `AccessRule` is the base. Shared rejection lives on the base. Inheritance is for rules, not for services.
- `ILedgerPosting`: `RentRunPosting`, `PaymentPosting`, `AdjustmentPosting`
- `IPaymentAllocation`: `OldestOpenChargeAllocation`
- `ILateFeeRule`: `BuildingLateFeeRule` (FIXED and PERCENT behind one interface)
- `IClock`: `SystemClock` in production; tests inject a fake clock
- `IEmailSender`: `SmtpEmailSender`; tests use a fake
- `ComplaintNotice` emails owner and guard, never an amount
- `PaymentReceiptNotice` emails tenant and owner, never the guard
- Services depend on interfaces. Repositories are created at startup and passed in.
- Command service holds the rules. It is not a child of a repository.
- A rule returns a result. A rule does not write to the database or send mail.
- A posting class writes a line. The late-fee rule does not write a receipt. Posting classes do not decide the grace window.
- Stay, ledger line, and repair keep fields private. A line is added only through the posting class. A repair changes status only through its own method.
- Repair status moves only: Requested → Assigned → Scheduled → In progress → Completed → Confirmed. Dispute returns to In progress. A jump is rejected.
- Grace days, the 7-day duplicate window, and due day come from the building or named constants.

## Access rules (each in its own class)

1. Current tenant — move-in fails if the flat is occupied. Tenant files only for their flat.
2. Ownership — owner sees their building; manager sees the building they run; tenant sees their stay; anyone else is refused.
3. Duplicate complaint — same flat, same category, open, inside 7 days: link, no second email.
4. Guest check-in — name and date must match an approval for that flat.
5. Worker check-in — flat must have a repair assigned for that date.
6. Guard and amounts — statement refused; complaint email has no amount; payment email is not sent to the guard.

## Build order

Git history in small commits, one phase at a time:

1. Staff, auth, building, flats
2. Occupancy (move-in, move-out, guard list)
3. Payments and ledger
4. Late fee
5. Complaints and the gate
6. Move-out statement and owner approval

Do not add a website, REST API, or card capture unless the user explicitly changes the spec.

## When implementing

- Follow the clean-code skill for C# names, small methods, and one job per class.
- Each rule has a pass test and a fail test.
- Fee tests cover the last grace day and the day after.
- The second payment with the same idempotency key is its own test.
- A refused command prints one sentence. A stack trace is not the result.
- After a confirmed repo fact changes (folders exist, a phase lands), update **Current repo** in this file.
