---
name: rentline
description: >-
  RentLine apartment maintenance and rent ledger: C# .NET console app, SQLite,
  one solution, rsg-api folder names Controllers/Services/Repositories/Models.
  Roles Owner/Tenant/Manager/Guard, occupancy, insert-only ledger, payments,
  late fees, complaints, gate. Use when working in the RentLine repo, explaining
  the spec, scaffolding, or implementing commands, services, repositories,
  ledger, fees, complaints, or gate check-in.
---

# RentLine

Read this file first. For commands, tables, scenarios, and the full business rules, read [reference.md](reference.md). Also follow `AGENTS.md`.

RentLine is a **console** application for one building. The person runs a command. The program prints the result. This version has **no web API and no website**.

The user chose rsg-api naming in one solution. Do not switch the folders back to `Cli`, `Core`, `Rules`, `Infrastructure`, or `Notices` unless the user asks.

## Current repo

- Workspace: `c:\fullstacktraining\RentLine`
- Target: `net10.0` console (`RentLine`) and MSTest (`UnitTests`)
- Layout matches rsg-api: projects sit at the repo root, no `src` folder
- Solution `RentLine.slnx` lists both projects
- Folders: `Controllers`, `Services`, `Services/Interfaces`, `Repositories`, `Models`, `Entities`, `EmailTemplates`, `Helpers`, `Extensions`
- `Program.cs` creates `rentline.db` and calls `RentLineController`
- Schema lives in `Repositories/DatabaseSchema.cs`
- Schema constraints, startup wiring, and setup tests are in place. Login and feature services are not built yet
- `main` has the README and `.gitignore` and is pushed to origin
- Current work is on `feature/setup`
- Update this section when a phase lands

## Hard constraints

- Roles: Owner, Tenant, Manager, Guard. One role per login. Check the role before every read or write.
- One building. One current tenant per flat, or vacant.
- Manager moves tenants in and out. Owner does not. Tenant does not.
- Ledger lines are insert-only. Never update or delete a line. Balance is the sum of lines on that stay.
- A new stay starts at zero. Previous tenant lines stay on the previous stay.
- Amounts are `decimal`. The program computes fees and balances. A fee amount on the command is refused.
- Guard never sees an amount: no rent, charge, payment, deposit, or balance. Guard occupancy is name, phone, and flat number.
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

Projects sit at the repo root, like rsg-api: `RentLine/` and `UnitTests/`. There is no `src` folder.

```
RentLine/Controllers/          Console commands, password prompt, printed result, exit code
RentLine/Services/             Business rules and orchestration
RentLine/Services/Interfaces/  Service contracts
RentLine/Repositories/         SQLite connection, schema, queries
RentLine/Models/               Command request and print DTOs
RentLine/Entities/             Stored records
RentLine/EmailTemplates/       Complaint email and payment email
RentLine/Helpers/              Exit codes, password hash, clock
RentLine/Extensions/           Startup wiring
UnitTests/                     MSTest scenarios
```

Call flow: Controller → Service → Repository → SQLite. Email goes through EmailTemplates.

## Design that must be visible

- `IAccessRule` + one class per check. The service loops the list. A new check is a new class.
- `AccessRule` is the base. Shared rejection lives on the base.
- `ILedgerPosting`: `RentRunPosting`, `PaymentPosting`, `AdjustmentPosting`
- `IPaymentAllocation`: `OldestOpenChargeAllocation`
- `ILateFeeRule`: `BuildingLateFeeRule` (FIXED and PERCENT behind one interface)
- `IClock`: `SystemClock` in production; tests inject a fake clock
- `IEmailSender`: `SmtpEmailSender`; tests use a fake
- Complaint email goes to owner and guard, never an amount
- Payment email goes to tenant and owner, never the guard
- Services depend on interfaces. Repositories are created at startup and passed in.
- A controller does not write SQL. A repository does not decide a business rule.
- A rule returns a result. A rule does not write to the database or send mail.
- Stay, ledger line, and repair keep fields private. A line is added only through the posting class. A repair changes status only through its own method.
- Repair status moves only: Requested → Assigned → Scheduled → In progress → Completed → Confirmed. Dispute returns to In progress.
- Grace days, the 7-day duplicate window, and due day come from the building or named constants.
- Class names follow rsg-api: `LoginController`, `AuthService`, `IAuthService`, `UserRepository`.

## Access rules (each in its own class)

1. Current tenant — move-in fails if the flat is occupied. Tenant files only for their flat.
2. Ownership — owner sees their building; manager sees the building they run; tenant sees their stay; anyone else is refused.
3. Duplicate complaint — same flat, same category, open, inside 7 days: link, no second email.
4. Guest check-in — name and date must match an approval for that flat.
5. Worker check-in — flat must have a repair assigned for that date.
6. Guard and amounts — statement refused; complaint email has no amount; payment email is not sent to the guard.

Put rule classes in `Services` unless a later change gives them their own folder.

## Build order

1. Staff, auth, building, flats
2. Occupancy (move-in, move-out, guard list)
3. Payments and ledger
4. Late fee
5. Complaints and the gate
6. Move-out statement and owner approval

Do not add a website, REST API, or card capture unless the user explicitly changes the spec.

## When implementing

- Follow `AGENTS.md` and the clean-code skill.
- Each rule has a pass test and a fail test.
- Fee tests cover the last grace day and the day after.
- The second payment with the same idempotency key is its own test.
- A refused command prints one sentence. A stack trace is not the result.
- After a confirmed repo fact changes, update **Current repo** in this file.
