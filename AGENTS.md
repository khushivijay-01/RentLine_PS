# RentLine - engineering standards

Standards for everyone working in RentLine, people and AI coding agents alike. Treat this file as binding for every change in this repo.

Read `.cursor/skills/rentline/SKILL.md` before changing the project. Commands, tables, and the 56 scenarios are in `.cursor/skills/rentline/reference.md`.

The goal: new code follows these rules from day one, existing problems are not copied, and fixed problems stay fixed.

---

## 1. Stack (locked - verify, never upgrade silently)

| Item | Value | Source |
|---|---|---|
| Target framework | `net10.0`, C# 14 | `*.csproj` |
| App | Console application | `RentLine` |
| Data | SQLite via `Microsoft.Data.Sqlite` | `Repositories` |
| Tests | MSTest | `UnitTests` |

- Stay on `net10.0`. Do not retarget unless asked.
- New NuGet packages must support `net10.0`.
- SQLite is the database. The program creates `rentline.db` on first run. No EF Core migrations.
- This version has no web API, no website, and no card capture.

## 2. Before writing code

- Read the related controller, service, repository, entity, model, and tests. Copy the nearest good pattern.
- State the plan and the layers you will touch before large changes.
- Follow the clean-code skill for names, small methods, and one job per class.

## 3. Solution layout

One solution: `RentLine.slnx`.

```
RentLine/
  Controllers/          Console commands: read args, validate input, print the result, return the exit code
  Services/             Business rules, role checks, orchestration
  Services/Interfaces/  Service contracts
  Repositories/         SQLite queries and schema only
  Models/               Command request and print DTOs
  Entities/             Stay, ledger line, repair, user, and other stored records
  EmailTemplates/       Complaint email and payment email text
  Helpers/              Exit codes, password hash, clock
  Extensions/           Startup wiring
  Program.cs            Creates the database, then starts the controller
UnitTests/              MSTest, grouped by feature
```

Call flow:

```
Controller → Service → Repository → SQLite
                ↓
           EmailTemplates
```

- **Controller**: command reading, password prompt, input validation, printed result. No business rules and no SQL.
- **Service**: business rules, ownership, who gets called. Depends on interfaces.
- **Repository**: SQLite only. Every value is a parameter. A flat number is never joined into the SQL text.
- **Models**: request and response DTOs. A controller does not take an entity in or print an entity out.
- **Entities**: stored records. Fields stay private where the spec requires encapsulation.
- Register services and repositories at startup in `Extensions`. Pass them in. Do not `new` a repository inside a controller.

## 4. Coding principles

- **KISS** - simplest design that meets the requirement.
- **YAGNI** - only what the current feature needs. No unused parameters, flags, or future commands.
- **DRY** - search `Helpers`, existing services, and repositories before writing a helper. Extract when the same rule is repeated.
- **SOLID**
  - One reason to change per class or method.
  - Add a new rule class for a new check. Do not grow a switch in the service.
  - Implementations keep their interface contract.
  - Small interfaces that callers actually use.
  - Depend on injected interfaces. Wrap SQLite, the clock, and email behind interfaces.
- Guard clauses and early returns instead of deep nesting.
- No magic values. Grace days and the 7-day duplicate window come from the building or named constants. A stay due day comes from that stay’s move-in date.
- No dead code, commented-out code, or unused parameters.
- Minimal diff: no unrelated refactors or reformatting of untouched lines.
- One public type per file. File name = type name.
- Do not name a class `Helper`. The name says what the code does.

## 5. Formatting and naming

- Match the file you are editing.
- 4 spaces. `PascalCase` types/methods/properties, `_camelCase` private fields, `camelCase` locals/params.
- Interfaces keep the `I` prefix: `IAuthService`, `IUserRepository`.
- Class names follow rsg-api: `LoginController`, `AuthService`, `UserRepository`.
- Comments explain why, not what. A refused command prints one sentence. A stack trace is not the result.

## 6. Security and money rules

### Roles
- Roles are Owner, Tenant, Manager, and Guard. Each login has one role.
- Check the role before every read or write.
- A tenant sees only their own stay. Another flat's amount is refused with exit code 1.
- The guard never sees an amount: no rent, charge, payment, deposit, or balance.
- The manager cannot change the late-fee rule.

### Secrets
- The password is typed at the prompt. It is never placed on the command line.
- No secrets in source, tests, or git. Gmail SMTP credentials come from environment variables or a local file that is gitignored.
- Never log a password, password hash, or SMTP secret.

### Errors
- Exit `0` when the command finishes. Exit `1` when a rule refuses it. Exit `2` when the input is invalid. A wrong password is `2`.
- Print one readable sentence. Do not print `ex.Message` or a stack trace as the result.

### Queries
- Parameterized SQL only. Never build SQL with string concatenation or interpolation.

### Money
- Amounts are `decimal`. The program computes the fee and the balance.
- A fee amount on the command is refused.
- Ledger lines are insert-only. Never update or delete a line. Balance is the sum of the lines on that stay.
- A new stay starts at zero. Previous tenant lines stay on the previous stay.
- No card number, expiry, or CVV. A payment is already received by the office.
- Save the payment idempotency key before writing the receipt. The same key returns the same receipt.

### Email
- Complaint email goes to the owner and the guard. It states flat, tenant, category, and description. It contains no amount.
- A maintenance complaint also emails the manager.
- Payment email goes to the tenant and the owner. The guard is not a recipient.
- If email cannot be sent, the complaint remains saved. The command reports that the notice was not sent.
- Tests use a fake email sender. They do not call Gmail.

## 7. Existing patterns - do not copy

- Do not copy rsg-api web pieces into this repo: HTTP controllers, `Startup.cs`, EF migrations, React, JWT, Stripe, CardPointe.
- Do not add a website or REST API unless the user explicitly changes the spec.
- Flag an existing problem in the summary. Do not silently rewrite unrelated files.

## 8. Data and dates

- Schema lives in `Repositories/DatabaseSchema.cs`. The program creates tables on first run.
- Unique protection: one current stay per flat, one rent charge per stay per month, one late fee per charge, one row per payment idempotency key.
- Use an injected clock so a test can set today to the last grace day.
- A rule returns a result. A rule does not write to the database or send mail.
- A posting class writes a ledger line. The late-fee rule does not write a receipt.

## 9. Tests

- MSTest in `UnitTests`. Name `Method_Scenario_ExpectedResult`. Arrange / Act / Assert.
- Each rule has a pass test and a fail test.
- Cover wrong role, wrong flat, guard asking for a statement, and a complaint email with no amount.
- Fee tests cover the last grace day and the day after.
- The second payment with the same idempotency key is its own test.
- The 56 scenarios in the spec are the test list.

## 10. Verify before finishing

```powershell
dotnet build RentLine.slnx
dotnet test RentLine.slnx
dotnet run --project RentLine
```

Review the diff for: secrets, debug code, commented-out code, unrelated changes, missing role checks, SQL concatenation, amounts shown to the guard, and a password on the command line.

Report what changed, the commands run, and the real results.

## 11. Git and PRs

- `main` holds the starter README and `.gitignore`.
- Feature work goes on `feature/short-name`, branched from `main`.
- Merge a feature into `main` with a pull request. Do not merge one feature branch into another.
- Do not commit `bin/`, `obj/`, or `rentline.db`.
- AI agents do not commit, push, or open PRs unless the developer asks.
