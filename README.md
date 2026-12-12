# ComMP

To enable an organization to manage its people, activities, training, financial processes, and communications from a single point—while ensuring that, in the process of digitalization, the organization does not lose its human connections or its culture of volunteerism.

Two products share this codebase and nothing else: **ComMP-AF** (Aktiffelsefe + GEA) and **ComMP-Budox**. Each has its own PostgreSQL instance, database, roles and configuration (`docs/DISCUSSION.md`, owner decision O-1). Start with [`docs/CLAUDE_CODE_BRIEF.md`](docs/CLAUDE_CODE_BRIEF.md).

## Repository layout

```text
backend/            .NET 10 modular monolith (Api, Application, Domain, Infrastructure + tests)
apps/web/           Vite + React + TS: / public, /admin staff; one build per product
apps/mobile/        Expo (SDK 58) + Expo Router; COMMP_PRODUCT=af|budox
packages/api-client Typed client generated from the API's OpenAPI document
packages/ui-tokens  Theme tokens per product
deployments/<p>/    Per-product appsettings, local PostgreSQL init script, seed (Phase 1)
deploy/             Hosted demo: Dockerfiles, Caddy, one compose stack per product (see deploy/README.md)
docker-compose.yml  Local PostgreSQL for AF (5432) and Budox (5433) + Mailpit
```

## Run locally on Windows

Prerequisites: .NET SDK 10, Node 22, pnpm 10 (`corepack enable`), Docker Desktop.

```powershell
docker compose up -d                       # PostgreSQL for AF (5432) and Budox (5433) + Mailpit (http://localhost:8025)
dotnet tool restore --tool-manifest backend/dotnet-tools.json

# Migrate each product with its owner role (also claims the database for that product and grants the runtime role)
dotnet run --project backend/src/ComMP.Api --launch-profile af -- migrate
dotnet run --project backend/src/ComMP.Api --launch-profile budox -- migrate

# Load the synthetic demo data (safe to re-run)
dotnet run --project backend/src/ComMP.Api --launch-profile af -- seed
dotnet run --project backend/src/ComMP.Api --launch-profile budox -- seed

# Run the API (AF on http://localhost:5080, Budox on http://localhost:5081)
dotnet run --project backend/src/ComMP.Api --launch-profile af       # or budox

pnpm install
pnpm --filter web dev:af                   # http://localhost:5173  (dev:budox -> http://localhost:5174)
```

Check the API: `http://localhost:5080/health/ready`, `http://localhost:5080/api/system/status`, OpenAPI at `http://localhost:5080/openapi/v1.json`.

### Demo accounts (Development)

Sign in at `/login` with one of these addresses. In Development the 6-digit code is printed in the API console (`[DEV OTP] …`) and returned by `GET /api/dev/otp?contact=<address>`; neither exists outside Development.

| Product | Address | Relationship | Permission role |
|---|---|---|---|
| AF | `ayse@af.example.test` | Member (Eskişehir) + GEA Volunteer | none |
| AF | `mehmet@af.example.test` | Member | BranchAdmin, Eskişehir |
| AF | `zeynep@af.example.test` | Member | Editor, organization |
| AF | `can@af.example.test` | Volunteer | Finance, organization |
| AF | `elif@af.example.test` | Member | OrgAdmin |
| AF | `burak@af.example.test` | Volunteer | Instructor + EventManager, Eskişehir |
| AF | `deniz@af.example.test` | Member | Owner |
| AF | `sysadmin@af.example.test` | — | Sysadmin |
| Budox | `anna@budox.example.test` | Member | OrgAdmin |
| Budox | `jonas@budox.example.test` | Member | BranchAdmin |
| Budox | `lena@budox.example.test` | — | Instructor |
| Budox | `paul@budox.example.test` | Member | Finance |
| Budox | `mert@budox.example.test` | Member | none |

People without a login, for the people pages (`/admin/people`): Selin (AF Attendant) and the leads Emre (AF) and Tobias (Budox), each with seeded follow-ups. Try Burak (AF) or Lena (Budox) for the quick follow-up and restricted notes, Mehmet to register a person, and Deniz to see that Owner can read people but not restricted notes.

Events and courses: the home page lists the events the visitor may see (guests can send a participation request without an account). Ayşe is invited to the AF referral dinner and enrolled in Tai Chi; Mert is invited to the Budox camp and enrolled in Boxen. Staff pages: `/admin/events` (Mehmet, Burak, Elif) and `/admin/courses` (Burak teaches Tai Chi, Lena the Budox courses).

Finance (`/admin/finance`, Can in AF or Paul in Budox): summary per purpose and currency, obligations with cash/POS/bank transfer records and refunds, dues plans with their legal recipient, and the webhook log with a replay button. Ayşe (AF) and Mert (Budox) see their own payments on `/admin` and can pay one online through the **DEMO ONLY** payment simulator: the checkout page opens in a new tab and the payment counts only after its signed webhook arrives. Deniz (Owner) sees the payment summary on a person card. Export: the CSV button on the finance page.

Content: the home page shows the daily quote and the published feed; each item has a public page at `/c/<id>`. Editors (Zeynep in AF; Anna, OrgAdmin, in Budox) use `/admin/content`: write one item, preview it, press "prepare channel variants" for Instagram/Facebook/WhatsApp, download the posting package, publish, then mark the channel as posted. Ayşe (AF Member + GEA Volunteer, no Editor role) gets a refusal. Demo images are drawn by the seeder; uploaded and seeded media live under `.data/<product>/` (git-ignored).

Local connection strings and auth keys (throwaway values, local only) are in `deployments/<product>/appsettings/appsettings.Development.json`. Staging and production pass `ConnectionStrings__Default` (runtime role), `ConnectionStrings__Migrations` (owner role), `Auth__SigningKey` and `Auth__HashKey` as environment variables or `dotnet user-secrets`; the API refuses to start outside Development with the `dev-` keys. Never commit real credentials.

### Mobile (Android)

What the app does, the Android demo path and its checks: [`apps/mobile/README.md`](apps/mobile/README.md).

```powershell
cd apps/mobile
$env:COMMP_PRODUCT="af"                           # or budox
$env:COMMP_API_URL="http://192.168.1.20:5080"     # your PC's LAN IP; a phone cannot reach localhost
npx expo start --dev-client --clear               # --clear when you switch product
```

A development build (APK) per product: `eas build --profile development-af --platform android` (or `development-budox`). Set `EAS_PROJECT_ID` to that product's EAS project. Without `COMMP_API_URL` the app uses the Android emulator's host address (`10.0.2.2`). For a quick look without a development build, `npx expo start` opens the shell in Expo Go.

The Windows firewall must allow inbound connections to ports 5080/5081 for a phone to reach the API, and the API must listen on the LAN: `dotnet run --project backend/src/ComMP.Api --launch-profile af -- --urls http://0.0.0.0:5080`.

## Tests and checks

```powershell
dotnet test backend/ComMP.sln              # needs both PostgreSQL instances (docker compose up -d)
pnpm typecheck; pnpm lint; pnpm test; pnpm build:web
```

After changing an API contract: `$env:COMMP_UPDATE_OPENAPI="1"; dotnet test backend/tests/ComMP.IntegrationTests` then `pnpm generate:api`. CI fails when `packages/api-client` is out of date.

Add a migration: see `backend/src/ComMP.Infrastructure/Persistence/README.md`.

## Cloud (Claude Code) sessions

No Docker there: install `dotnet-sdk-10.0` and `postgresql` with apt and create one cluster per product, as in `docs/CLAUDE_CODE_BRIEF.md` §3. The same ports (5432/5433) and roles are used, so no configuration changes are needed.
