# Claude Code Brief — ComMP implementation (cloud session)

**Written:** 12 December 2026, at the end of the documentation review.
**Audience:** a Claude Code session (cloud) that will implement ComMP.
**Owner:** Ozan. He sets the pace; ignore calendar estimates in the docs. Skip any "review another app" or market-research tasks.

## 1. Goal

Reach **Demo-1**: the critical features working at test level on **web and Android (development build/APK)** for both products, with synthetic data.

Demo-1 scope is defined in `docs/DISCUSSION.md` D-14:

1. Organization and access (foundation): AF + GEA + Eskişehir branch; Budox + one location; scoped roles; default branch; branch switch.
2. People: list/search, profile card, quick follow-up → deterministic note → confirm, restricted notes, audit.
3. Events (+ Budox course enrolment): public/private/referral visibility, open/request/invite registration, capacity, waitlist, approval.
4. Dues and payments: dues plan, obligations, manual payment, simulated online payment with signed webhook + idempotency, purpose/recipient/account mapping, finance list.
5. Content: canonical item, daily quote/person template, in-app feed, public web page, manual publishing package.

Everything else (push notifications, attendance, QR, inventory, PR directory, social APIs, wellness) is Demo-2 or later.

## 2. Sources of truth, in order

1. Owner's instructions in the session.
2. `docs/DISCUSSION.md` — `DECIDED` TECH items and `AGREED` items override the baseline. For an `OPEN` PRODUCT item, follow the baseline unless the item says Claude Code proceeds (D-09 simulator, D-15 assumptions).
3. `docs/CLAUDE_HANDOFF.md`, `docs/ARCHITECTURE.md`, `docs/PRD.md`, `docs/MVP_SCOPE.md`, `docs/ROADMAP.md`, `docs/MASTER_PLAN.md`.
4. `docs/STK ve kurs merkezi yönetim uygulaması fizibilite ve analiz.md` — background only.

`CLAUDE_HANDOFF.md` §10 asks for a "first response" before coding. The review it asks for is done (`DISCUSSION.md` + this brief), so start with Phase 0 directly. Its §8 "stop and ask" questions are handled as assumptions (D-15); do not stop for them.

## 3. Environment setup (cloud)

Verified on 12 December 2026 in a Claude cloud container (Ubuntu 24.04, 2 CPU, 7 GB RAM):

- **No Docker daemon.** Do not rely on `docker compose` or Testcontainers in the cloud.
- **`dot.net` is blocked**; install .NET from Ubuntu packages instead.
- **NuGet must be reachable.** In the verification session `api.nuget.org` was blocked, while npm worked. Before starting, the owner must allow `api.nuget.org` (and `*.nuget.org`) in the cloud environment's network settings. First command of the session:

  ```bash
  curl -sI https://api.nuget.org/v3/index.json | head -1   # must print HTTP/2 200
  ```

  If it fails, stop and tell the owner; do not try workarounds.

Setup script (put it in the environment's setup script, or run it once):

```bash
sudo apt-get update
sudo apt-get install -y dotnet-sdk-10.0 postgresql
sudo service postgresql start
sudo -u postgres psql -c "CREATE ROLE commp LOGIN PASSWORD 'commp' CREATEDB;" || true
sudo -u postgres createdb -O commp commp_af || true
sudo -u postgres createdb -O commp commp_budox || true
export ConnectionStrings__Default="Host=localhost;Database=commp_af;Username=commp;Password=commp"
```

Node 22, npm and pnpm are preinstalled. Check the latest Expo SDK with `npm view expo version` before creating the mobile app.

The cloud has no phone or emulator. Mobile work is verified by TypeScript checks, lint, unit tests and `npx expo export --platform web` where useful; the owner runs the app on Android locally.

## 4. Target repository layout

From `DISCUSSION.md` D-01, D-04, D-05, D-16:

```text
ComMP/
├── backend/
│   ├── ComMP.sln
│   ├── src/ComMP.Api/             # host, endpoints, auth, OpenAPI, health
│   ├── src/ComMP.Application/     # use cases per module folder
│   ├── src/ComMP.Domain/          # entities/rules per module folder
│   ├── src/ComMP.Infrastructure/  # EF Core, migrations, provider adapters
│   └── tests/ (UnitTests, IntegrationTests, ArchitectureTests)
├── apps/
│   ├── web/                       # Vite + React + TS; / public, /admin staff
│   └── mobile/                    # Expo + Expo Router; COMMP_PRODUCT=af|budox
├── packages/
│   ├── api-client/                # generated from the API's OpenAPI document
│   └── ui-tokens/                 # per-product theme tokens
├── deployments/
│   ├── af/      (appsettings, branding, seed)
│   └── budox/   (appsettings, branding, seed)
├── docker-compose.yml             # local Windows dev: PostgreSQL + Mailpit
├── .github/workflows/ci.yml
└── docs/
```

Key technical choices (details in DISCUSSION.md): JWT access + rotating refresh token after OTP, no identity server (D-06); Hangfire on PostgreSQL + outbox (D-10); `IObjectStorage` with local filesystem in dev, R2 later; SkiaSharp for images (D-11); policies + EF Core global query filters for scope, `IgnoreQueryFilters` allow-listed by an architecture test (D-13); pnpm workspaces (D-05).

## 5. Phases and gates

Phase changes are the only moments the owner wants a report. At each gate: make sure CI is green, tag the commit, push, and write a short summary for the owner (what works, how to run it on Windows and Android, which DISCUSSION items it depends on, and what comes next). Between gates, keep working without status reports.

### Phase 0 — Runnable skeleton (ROADMAP Milestone 0)

Solution and projects as above; API with health endpoint, structured logging (Serilog) and OpenAPI; EF Core with a first migration; product configuration for AF and Budox (`ProductId`, branding, enabled modules, DB connection); web and mobile shells that call the health endpoint through the generated client; `docker-compose.yml`; `.env.example`; `.editorconfig`; CI workflow; README run instructions for Windows.

**Gate (tag `phase-0`):** clean clone → setup → migrations → API healthy for both `af` and `budox` profiles → web shell loads and shows the product's name and theme → mobile typecheck passes → CI green.

### Phase 1 — Demo-1, built in this slice order

| Slice | Content | Gate |
|---|---|---|
| B. Organization and access | Organization/Branch/SubOrganization, Person vs UserAccount, OTP login (dev provider), scoped role assignments, permission catalog, default branch, branch access, context switch, audit; seed AF (Eskişehir + GEA) and Budox | One person is AF Member + GEA Volunteer; a branch admin is denied in another branch (test); Budox data is in another database |
| C. People | List/search, profile card, follow-up choices → deterministic note → confirm/edit, restricted notes, audit (payment status read-only per D-07 if agreed, otherwise as PRD) | Follow-up recorded in a few taps on web and mobile |
| D. Events and courses | Visibility, registration modes, capacity, waitlist, approval; Budox courses + enrolment | AF seminar request → approval; referral dinner invite; Budox course enrolment |
| E. Finance | Purposes/recipients/accounts, dues plans, obligations, manual payments, `SimulatedPaymentProvider` (hosted page + HMAC webhook + replay tool), allocation, finance list | Duplicate webhook does not duplicate a payment (test); member pays and sees "paid" |
| F. Content | Canonical item, media upload, daily quote/person template, app feed, public page, manual package (copy caption, download image) | Same item appears in the app and on the public page; package downloads |

**Gate (tag `demo-1`):** the Demo-1 part of `MVP_SCOPE.md` §7 demo script runs without manual database edits, on web and on an Android development build, for AF and Budox.

### Phase 2 — Demo-2

Notifications (Expo push on a real device, preferences, quiet hours, reminders), attendance, role-aware polish for all personas, then the remaining MVP items. Plan it at the `demo-1` gate with the owner.

## 6. Working rules

- Follow `CLAUDE_HANDOFF.md` §5 coding standards and §7 definition of done for every slice.
- Commit small and often on `main`, push after each green slice. Tags mark phase gates.
- Seeds are deterministic and safe to re-run; all names, emails, phones and images are fictional.
- Every authorization rule gets an allowed and a denied test. Payment webhook signature and idempotency get tests.
- Integration tests use the PostgreSQL connection from the environment (cloud: local apt PostgreSQL; CI: service container).
- If a baseline doc is wrong or conflicts with a decision, add an item to `docs/DISCUSSION.md` instead of silently diverging. Update the baseline doc when an item is agreed.
- Do not add a dependency without a reason that fits in one line in the commit message.
- Secrets: none in Git. Use `dotnet user-secrets` locally and environment variables in CI/cloud.

## 7. Owner's local run (Windows), to keep in the README

```powershell
docker compose up -d                       # PostgreSQL + Mailpit
dotnet run --project backend/src/ComMP.Api --launch-profile af      # or budox
pnpm install
pnpm --filter web dev
cd apps/mobile; $env:COMMP_PRODUCT="af"; npx expo start --dev-client
```

Android: build a development build/APK with EAS (`eas build --profile development --platform android`) once `apps/mobile` exists; the API URL for a phone is the PC's LAN address, not `localhost`.

## 8. Kickoff prompt for the cloud session

Paste this as the first message:

> Read `CLAUDE.md` and `docs/CLAUDE_CODE_BRIEF.md`, then `docs/DISCUSSION.md` and the baseline docs. Check that NuGet is reachable (brief §3) and set up the environment. Implement Phase 0 and stop at its gate with a short report. Then continue with Phase 1 slices B → F without status reports between slices, and stop at the `demo-1` gate. Follow the decided items in DISCUSSION.md; if you disagree with a baseline doc, add an item there instead of diverging.
