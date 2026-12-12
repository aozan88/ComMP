# Claude Code Brief — ComMP implementation (cloud session)

**Written:** 12 December 2026, at the end of the documentation review. **Updated:** 12 December 2026 with the owner's sign-off of the Demo-1 decisions (`DISCUSSION.md`, "Owner decisions").
**Audience:** a Claude Code session (cloud) that will implement ComMP.
**Owner:** Ozan. He sets the pace; ignore calendar estimates in the docs. Skip any "review another app" or market-research tasks.

## 1. Goal

Reach **Demo-1**: the critical features working at test level on **web and Android (development build/APK)** for both products, with synthetic data.

Demo-1 scope is defined in `docs/DISCUSSION.md` D-14:

1. Organization and access (foundation): AF + GEA + Eskişehir branch; Budox + one location; relationships (Attendant, Member, Volunteer) separate from scoped permission roles (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner), no Student type (D-22); default branch; branch switch.
2. People: list/search, profile card, quick follow-up → deterministic note → confirm, restricted notes, audit.
3. Events (+ Budox course enrolment): public/private/referral visibility, open/request/invite registration, capacity, waitlist, approval.
4. Dues and payments: dues plan, obligations, manual payment, simulated online payment with signed webhook + idempotency, purpose/recipient/account mapping, finance list.
5. Content: canonical item, daily quote/person template, in-app feed, public web page, manual publishing package.

Everything else (push notifications and preferences, attendance, QR, inventory, PR directory, social APIs, wellness) is Demo-2 or later. Web is the primary admin surface; the Android build proves member journeys (access, profile, events, payment views), not full admin parity (D-14).

Only the codebase is shared between AF and Budox. Infrastructure, servers, PostgreSQL instances, databases, configuration and credentials are separate per product (owner decision O-1).

## 2. Sources of truth, in order

1. Owner's instructions in the session.
2. `docs/DISCUSSION.md` — `DECIDED`/`REVISED` TECH items, `AGREED` items and the owner decisions (O-1…O-3) override the baseline. No PRODUCT item is open for Demo-1. The baseline docs have been updated to match; if you still find a conflict, the discussion log wins and you add an item.
3. `docs/CLAUDE_HANDOFF.md`, `docs/ARCHITECTURE.md`, `docs/PRD.md`, `docs/MVP_SCOPE.md`, `docs/ROADMAP.md`, `docs/MASTER_PLAN.md`.
4. `docs/STK ve kurs merkezi yönetim uygulaması fizibilite ve analiz.md` — background only.

`CLAUDE_HANDOFF.md` §10 asks for a "first response" before coding. The review it asks for is done (`DISCUSSION.md` + this brief) and the owner signed off on 12 December 2026, so Phase 0 may start. Its §8 questions are handled as assumptions (D-15); do not stop for them. Stop at the `phase-0` gate and wait for the owner's explicit authorization before Phase 1 (D-28).

## 3. Environment setup (cloud)

Verified on 12 December 2026 in a Claude cloud container (Ubuntu 24.04, 2 CPU, 7 GB RAM):

- **No Docker daemon.** Do not rely on `docker compose` or Testcontainers in the cloud.
- **`dot.net` is blocked**; install .NET from Ubuntu packages instead.
- **NuGet must be reachable.** In the verification session `api.nuget.org` was blocked, while npm worked. Before starting, the owner must allow `api.nuget.org` (and `*.nuget.org`) in the cloud environment's network settings. First command of the session:

  ```bash
  curl -sI https://api.nuget.org/v3/index.json | head -1   # must print HTTP/2 200
  ```

  If it fails, stop and tell the owner; do not try workarounds.

Setup script (put it in the environment's setup script, or run it once). Each product gets its own PostgreSQL instance (cluster) and its own roles: an owner role that runs migrations and a runtime role the API uses, with no `CREATEDB` (O-1, D-12). The passwords are throwaway local development values, never used anywhere else.

```bash
sudo apt-get update
sudo apt-get install -y dotnet-sdk-10.0 postgresql
PGV=$(ls /usr/lib/postgresql | sort -V | tail -1)
sudo pg_ctlcluster "$PGV" main start  || true                         # AF instance, port 5432
sudo pg_lsclusters | grep -q budox || sudo pg_createcluster "$PGV" budox --port 5433
sudo pg_ctlcluster "$PGV" budox start || true                         # Budox instance, port 5433

for p in "af 5432" "budox 5433"; do
  set -- $p
  sudo -u postgres psql -p "$2" -v ON_ERROR_STOP=0 <<SQL
CREATE ROLE commp_$1_owner LOGIN PASSWORD 'dev_$1_owner';
CREATE ROLE commp_$1_app   LOGIN PASSWORD 'dev_$1_app';
CREATE DATABASE commp_$1 OWNER commp_$1_owner;
REVOKE CONNECT ON DATABASE commp_$1 FROM PUBLIC;
GRANT CONNECT ON DATABASE commp_$1 TO commp_$1_app;
SQL
done

# AF profile; use port 5433 and the budox roles for the Budox profile
export ConnectionStrings__Migrations="Host=localhost;Port=5432;Database=commp_af;Username=commp_af_owner;Password=dev_af_owner"
export ConnectionStrings__Default="Host=localhost;Port=5432;Database=commp_af;Username=commp_af_app;Password=dev_af_app"
```

The first migration grants the runtime role `USAGE` on the schema and data (not DDL) privileges on its tables, through `ALTER DEFAULT PRIVILEGES`.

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
├── docker-compose.yml             # local Windows dev: one PostgreSQL per product + Mailpit
├── .github/workflows/ci.yml
└── docs/
```

Key technical choices (details in DISCUSSION.md): JWT access + rotating refresh token after OTP, no identity server, with the review's OTP safeguards (D-06); no job scheduler in Phase 0 or Demo-1, Hangfire arrives with Demo-2 reminders, outbox only where needed (D-10); `IObjectStorage` with local filesystem in dev, R2 later; SkiaSharp for images; file-signature checks, size/pixel caps, random keys, EXIF stripping (D-11); authorization from the full set of scoped role assignments with scope-aware queries, global filters only as defence in depth for hard boundaries, `IgnoreQueryFilters` allow-listed by an architecture test (D-13); pnpm workspaces (D-05).

## 5. Phases and gates

Phase changes are the only moments the owner wants a report. At each gate: make sure CI is green, tag the commit, push, write a short summary for the owner (what works, how to run it on Windows and Android, which DISCUSSION items it depends on, and what comes next), and **stop**. The next phase starts only when the owner explicitly authorizes it (D-28). Between gates, keep working without status reports.

### Phase 0 — Runnable skeleton (ROADMAP Milestone 0)

Solution and projects as above; API with health endpoint, structured logging (Serilog) and OpenAPI; EF Core with a first migration; product configuration for AF and Budox (`ProductId`, branding, enabled modules, runtime and migration DB connections), with nothing shared between the two profiles; web and mobile shells that call the health endpoint through the generated client; `docker-compose.yml` with one PostgreSQL service per product; `.env.example`; `.editorconfig`; CI workflow; README run instructions for Windows.

**Gate (tag `phase-0`):** clean clone → setup → migrations → API healthy for both `af` and `budox` profiles, each on its own PostgreSQL instance → web shell loads and shows the product's name and theme → mobile typecheck passes → CI green. Report and wait for authorization.

### Phase 1 — Demo-1, built in this slice order (only after the owner authorizes it)

When the owner authorizes Phase 1, ask whether slices B–F run straight through or stop after each slice, unless the authorization already says so.

| Slice | Content | Gate |
|---|---|---|
| B. Organization and access | Organization/Branch/SubOrganization, Person vs UserAccount, OTP login (dev provider), relationships (`OrganizationMembership`: Attendant/Member/Volunteer + lifecycle) separate from `ScopedRoleAssignment` (8 permission roles), permission catalog, default branch on the membership, branch access, context switch, audit; seed AF (Eskişehir + GEA) and Budox, adults only | One person is AF Member + GEA Volunteer and is denied content editing without Editor (test); a branch admin is denied in another branch (test); Budox data is in another PostgreSQL instance |
| C. People | List/search, profile card, follow-up choices → deterministic note → confirm/edit, restricted notes, audit; payment status read-only from Finance, permission-gated (D-07) | Follow-up recorded in a few taps on web and mobile |
| D. Events and courses | Visibility, registration modes, capacity, waitlist, approval; Budox courses + enrolment | AF seminar request → approval; referral dinner invite; Budox course enrolment |
| E. Finance | Purposes/recipients/accounts, dues plans, obligations, manual payments, `SimulatedPaymentProvider`, labelled DEMO ONLY and impossible to enable in production (hosted page + HMAC webhook + replay tool), allocation, finance list | Duplicate webhook does not duplicate a payment (test); member pays and sees "paid" |
| F. Content | Canonical item with `PublishingUnitId` (AF/GEA branding), media upload with provenance fields and upload security, daily quote/person template, app feed, public page, manual package (copy caption, download image) | Same item appears in the app and on the public page; package downloads |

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
docker compose up -d                       # PostgreSQL for AF and for Budox + Mailpit
dotnet run --project backend/src/ComMP.Api --launch-profile af      # or budox
pnpm install
pnpm --filter web dev
cd apps/mobile; $env:COMMP_PRODUCT="af"; npx expo start --dev-client
```

Android: build a development build/APK with EAS (`eas build --profile development --platform android`) once `apps/mobile` exists; the API URL for a phone is the PC's LAN address, not `localhost`.

## 8. Kickoff prompt for the cloud session

Paste this as the first message:

> Read `CLAUDE.md` and `docs/CLAUDE_CODE_BRIEF.md`, then `docs/DISCUSSION.md` and the baseline docs. Check that NuGet is reachable (brief §3) and set up the environment. Implement Phase 0 only, stop at its gate with a short report, and wait. Do not start Phase 1 until I authorize it. Follow the decided items and owner decisions in DISCUSSION.md; if you disagree with a baseline doc, add an item there instead of diverging.
