# RentLine

RentLine is a C# .NET console application for one building. The person runs a command. The program prints the result. This version has no web API and no website.

Read `.cursor/skills/rentline/SKILL.md` before changing the project. Full commands, tables, and scenarios are in `.cursor/skills/rentline/reference.md`.

## Stack

- C# on .NET, console app
- SQLite, created by the program on first run
- No EF Core migrations. Schema lives in `Infrastructure/DatabaseSchema.cs`

## Folders

- `Cli/` command reading, password prompt, exit codes
- `Core/` stays, ledger, repairs, gate
- `Rules/` access rules, allocation, late fee
- `Infrastructure/` SQLite and repositories
- `Notices/` complaint email and payment email
- `tests/RentLine.Tests` scenario tests

One public class per file. The file name matches the class name.

## Rules

- Roles: Owner, Tenant, Manager, Guard. Check the role before every read or write.
- One current tenant per flat, or vacant. Only the manager moves a tenant in or out.
- Ledger lines are insert-only. Balance is the sum of lines on that stay.
- Amounts are `decimal`. The program computes fees and balances.
- Guard never sees an amount.
- Tenant sees only their own stay.
- SQL only in repositories, always parameterized.
- Password is prompted. It is never placed on the command line.
- Exit codes: `0` finished, `1` rule refused, `2` invalid input.

## Out of scope

Website, web API, card capture, lease, renewal, proration, vendor login, worker accounts.
