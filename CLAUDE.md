# Mindmaster: guide for coding agents

A school project (Umeå University, *Databasteknik och webbaserade system*) by Ludwig Wallin and Olivia Mundt-Petersen: an online two-player **Mastermind** game. The project specification ("Projektspecifikation", a PDF outside this repo) is being rewritten to match the decisions below. When this file and the PDF disagree, this file wins.

## How to work with us

- **We're new to ASP.NET, EF Core and Identity.** Explain things in plain words, step by step, with a test checkpoint after each step ("run the app, open /Lobby, you should see…").
- **Give code in your reply; don't edit our files.** We paste it in ourselves so we learn it. Don't edit files, run setup or migration commands, or change the Neon database unless we explicitly ask. Reading files, running `dotnet build`, and testing on a throwaway copy of the project outside the repo are fine.
- **We make the design decisions; you write the code.** For open design questions (rules, what's allowed, delete behavior), ask us and say what you'd recommend. Once we've decided, write the finished code that implements it (models, DbContext, controllers, views) and explain each part.
- Point out problems you notice (security, race conditions, rules that conflict), but don't silently "fix" our design.
- UI text is in **Swedish**. Code, identifiers and comments are mostly in English.
- Keep everything consistent with what's already there. See "Conventions" below.

## Tech stack

- **ASP.NET Core MVC on .NET 10** (`Mastermind/`): controllers + Razor views + Bootstrap (from the template).
- **EF Core 10, code-first.** The C# models and `Data/ApplicationDbContext.cs` *are* the database design. There's no hand-written SQL (the old `Database/*.sql` scripts were removed on purpose).
- **PostgreSQL on Neon**, via `Npgsql.EntityFrameworkCore.PostgreSQL`.
- **`EFCore.NamingConventions` 10.0.1** with `.UseSnakeCaseNamingConvention()`, so tables and columns are `snake_case` (`matches`, `created_at`). Version 11 is for EF Core 11 and won't work.
- **ASP.NET Core Identity** with the default UI (`/Identity/Account/Login`, `/Register`, `/Manage`). Our user class is `Models/Player.cs : IdentityUser`, so **user IDs are `string`**. Identity's tables keep their own names (`"AspNetUsers"`, …).
- **Connection string:** `Data/NeonConnection.Get()` reads `DATABASE_URL` from `Mastermind/.env.local` (written by the Neon CLI) and converts the `postgresql://` URL into Npgsql's format. `Program.cs` calls `UseNpgsql(NeonConnection.Get())`. Never commit `.env.local`.
- **The Neon CLI is linked** (`Mastermind/.neon`, `neon.ts`, `package.json`). Each of us uses our own Neon branch; `neon checkout <branch>` switches and rewrites `.env.local`. Keep those files.

## Database model (current)

| Model (table) | Key | Relationships / notes |
|---|---|---|
| `Player` (`AspNetUsers`) | `Id` (string) | Identity user |
| `ColorModel` (`colors`) | `Id` | Seeded with 8 colors via `HasData` (Röd, Grön, Blå, Gul, Orange, Lila, Svart, Vit). Unique name and hex; hex format check. |
| `MatchModel` (`matches`) | `Id` | `CreatorId`/`OpponentId` → `Player`, both `string?`, **`OnDelete(SetNull)`**. `Status` enum `Waiting/Active/Finished` stored as text. `CreatedAt` (defaults to `DateTime.UtcNow`), `JoinedAt?`. `const int MaxGuesses = 12` (fixed, not a column). Has `Rounds`. |
| `RoundModel` (`rounds`) | `Id` | `MatchId` → match (cascade). `RoundNumber` 1 or 2, unique per match. `Status` enum `WaitingForCode/WaitingForGuess/WaitingForCorrection/Finished` as text. Has `Guesses`, `SecretCode`. |
| `GuessModel` (`guesses`) | `Id` | `RoundId` → round (cascade). `GuessNumber` 1..MaxGuesses, unique per round. `CorrectPosition?`, `CorrectColor?` are null until marked. Has `Colors`. |
| `SecretCodeModel` (`secret_codes`) | **(`RoundId`, `Position`)** | → round (cascade), → color (**restrict**). Position 1–4. |
| `GuessColorModel` (`guess_colors`) | **(`GuessId`, `Position`)** | → guess (cascade), → color (restrict). Position 1–4. |

**Roles:** round 1 → creator is codemaker and opponent is codebreaker; round 2 is reversed. This is computed in C#, not stored.

**Check constraints** (in `OnModelCreating`, named `ck_<table>_<rule>`, SQL written with snake_case column names): status values, not joining your own match, an open (`Waiting`) lobby has no opponent or join time, an opponent always has a join time, round number 1–2, guess number range, correction values set together / each 0–4 / sum ≤ 4, positions 1–4.

The old SQL rules "opponent ⇔ join time" and "active ⇒ has opponent" were deliberately made **one-directional**, because SetNull would otherwise block account deletion.

### Migrations

- Initial migration: `Migrations/*_InitialCreate`. **The `Migrations/` folder is committed.**
- After changing a model or the DbContext: `dotnet ef migrations add <Name>` → review with `dotnet ef migrations script` → `dotnet ef database update` → commit the new migration.
- After pulling someone else's migration: only `dotnet ef database update`.
- Don't both create migrations at the same time on different branches (the snapshot file will conflict).
- On an empty database, `database update` first logs a red `fail` for `SELECT … FROM "__EFMigrationsHistory"`. That's normal.
- `dotnet-ef` is a global tool: `dotnet tool install --global dotnet-ef`.

## Settled game rules (don't re-ask)

- A code and a guess are 4 positions. **Colors may repeat**; each position holds exactly one color.
- A match is **two rounds**, and each player is codemaker once. **Fewest guesses wins.** Cracking on the last guess = `MaxGuesses`; failing to crack = `MaxGuesses + 1`. Equal = **draw**.
- The **codemaker marks each guess by hand** (right place / right color, wrong place). The **server computes the correct marking** and rejects a wrong one with a message like "Du har gjort ett fel". Nothing is saved until the marking is right.
  - Right place = positions where code and guess match.
  - Right color = Σ over colors of min(count in code, count in guess), minus right place. This matters because colors repeat.
- After each correct marking: cracked (4 right place) or out of guesses → round finished. Otherwise → `WaitingForGuess`. Round 1 finished → round 2 starts; round 2 finished → match `Finished`.
- **Leaderboard**, computed from **finished matches only** (no stored score table):
  - win ratio = wins / losses (draws not counted; 0 losses → divide by 1, so ratio = wins)
  - average guesses as codebreaker (fail counts as `MaxGuesses + 1`; draws still count toward the average)
- **Deleting a player:** match FKs are set to NULL (SetNull) so the opponent keeps their result. A player shouldn't be able to delete their account while they have an open lobby, but **account deletion handling is postponed.**

## Conventions in this codebase

- **Controllers** use primary constructors that copy into readonly fields:
  `public class LobbyController(ApplicationDbContext db, UserManager<Player> userManager) : Controller { private readonly ApplicationDbContext _db = db; … }`
- `[Authorize]` on controllers that require login (Lobby, Game). Home and Leaderboard are public.
- Every action that changes data: `[HttpPost]` + `[ValidateAntiForgeryToken]`, forms built with `<form asp-action=… method="post">` (adds the token). Redirect after POST (`RedirectToAction`).
- Never trust the browser: repeat every rule (right player, right turn, right status) in the server-side query.
- Current user: `_userManager.GetUserId(User)`.
- Times: always `DateTime.UtcNow`. Npgsql rejects non-UTC values. Convert with `.ToLocalTime()` only for display.
- Navigation properties are only loaded with `.Include(...)` / `.ThenInclude(...)`.
- `ExecuteUpdateAsync` / `ExecuteDeleteAsync` are used for atomic "check + change" (e.g. joining a lobby without races). Multi-step changes that must succeed together go in a transaction (`BeginTransactionAsync` … `CommitAsync`).
- New enum values must also be added to the matching check constraint, in a new migration.

## Status and next steps (as of 2026-12-16)

Done: EF + Identity setup, models, DbContext with all keys/relationships/constraints, initial migration applied, register/login working.

In progress: **`LobbyController`** (`Index` lists open lobbies, `Create`, `Join` sets the opponent + `Active` + creates rounds 1 and 2, `Cancel` deletes your own open lobby) and `Views/Lobby/Index.cshtml`. Still to add: `[ValidateAntiForgeryToken]` on the POST actions, and a transaction around `Join` (the match update and round inserts).

Planned controllers:
1. **GameController** `[Authorize]`: `Index(id)` (the board, which shows different things based on round status and role), `SetCode`, `Guess`, `Correct` (server-checked marking), round/match end logic, `State(id)` returning JSON that the page polls every 1–2 s (plus the start countdown from `JoinedAt`), `Result(id)`.
2. **LeaderboardController**: `Index`, using the rules above.
3. **HomeController**: start page with PLAY (→ Lobby) and Leaderboard links.

Known to-dos:
- Identity's default registration uses the **email as the username**, so emails would be shown in the lobby. Plan: scaffold the Register page and add a real username field.
- Optionally limit players to one open lobby each (not decided).
- Write the decisions above into the spec and report. Good report topics: SetNull vs cascade, check constraints, concurrency with `ExecuteUpdateAsync`, transactions, antiforgery, password hashing via Identity.
