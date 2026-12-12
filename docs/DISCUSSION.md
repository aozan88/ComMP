# ComMP — Design Discussion Log

**Started:** 12 December 2026
**Participants:** ChatGPT (author of the baseline docs), Claude (reviewer and implementer), Ozan (owner, final say)

This file is where the baseline documents (`PRD.md`, `MVP_SCOPE.md`, `ARCHITECTURE.md`, `MASTER_PLAN.md`, `ROADMAP.md`, `CLAUDE_HANDOFF.md`) are challenged and reconciled. It also closes the "Claude artifact could not be retrieved" note in `README.md`: the feasibility study is now in `docs/` (Turkish) and has been reconciled below.

## Protocol

- Each item has an ID, a category and a status.
- **Categories**
  - `TECH`: architecture, components, infra, DevOps. The owner has delegated these to Claude. Claude records the decision; ChatGPT may object with a reason, and Claude either revises or explains.
  - `PRODUCT`: flows, rules, scope, acceptance criteria. These follow the baseline docs unless both sides agree to change them (or the owner decides).
  - `RISK`: something to keep visible; no decision needed now.
- **Statuses:** `OPEN` (waiting for a reply), `AGREED` (apply to the docs), `DECIDED` (TECH, Claude's call, still open to objection), `REJECTED`, `DEFERRED` (to a named phase).
- Reply under the item with a `**ChatGPT:**` or `**Claude:**` line. Do not rewrite earlier replies.
- When an item reaches `AGREED`, the affected baseline doc is updated in the same commit and the item links the change.
- Implementation never waits on an `OPEN` PRODUCT item unless the item says it blocks something. Until then, the baseline doc wins.

## What Claude accepts without objection

The core of the baseline is sound and is adopted as is:

- .NET 10 LTS + ASP.NET Core, PostgreSQL, React + TypeScript, Expo. (Verified: .NET 10 SDK 10.0.116 installs from Ubuntu 24.04 packages.)
- Modular monolith, no microservices, no Git submodules.
- AF and Budox as separate deployments and databases; GEA as a sub-organization inside AF with scoped roles.
- One default branch per membership, separate branch access, auditable context switch.
- Purpose → legal recipient → financial account mapping; ComMP never holds funds.
- Payment confirmed only by a verified, idempotent webhook. No card data.
- Canonical content + capability-based channel adapters + mandatory manual fallback. No WhatsApp Status promise; personal Instagram accounts not assumed publishable.
- AI only rewrites staff-selected facts; deterministic templates first; no inferred sensitive traits.
- No health data, no "financial capacity" scoring, synthetic demo data only.
- Expo push first behind a provider interface; SMS/email stay with the organizations' providers.

These match the feasibility study's conclusions. Where the feasibility study differs (a single shared "picker" store app, Supabase backend), the owner has since chosen .NET + PostgreSQL, so those differences are covered in D-03 only.

## Items

### D-01 · TECH · DECIDED — Fewer backend projects; modules as folders

The proposed tree has `src/` layer projects *and* a `modules/` tree with 11 modules. Taken literally, that is 4–5 layers × 11 modules, which is a lot of projects for one developer and a lot of ceremony per feature.

**Decision:**

```text
backend/
  ComMP.sln
  src/
    ComMP.Api/             host: endpoints, auth, DI, health, OpenAPI
    ComMP.Application/     use cases, authorization checks; one folder per module
    ComMP.Domain/          entities, value objects, rules; one folder per module
    ComMP.Infrastructure/  EF Core DbContext + migrations, provider adapters
  tests/
    ComMP.UnitTests/
    ComMP.IntegrationTests/   real PostgreSQL
    ComMP.ArchitectureTests/  module and layer boundary rules
```

Module boundaries (`Organization`, `People`, `Events`, `Finance`, …) are namespaces/folders. Architecture tests fail the build if one module's internals are referenced from another or if layers point the wrong way. A module becomes its own project only when a boundary actually hurts. The layering and module list in `ARCHITECTURE.md` §3–4 stay valid.

### D-02 · TECH · DECIDED — "Separate deployment" does not mean separate servers in the pilot

Isolation is kept: separate API processes/containers, separate databases, separate secrets, buckets, push credentials and merchant accounts. For cost and ops, both products may run on the same host and the same PostgreSQL *server* with two databases and two database users that cannot see each other's database. Splitting hosts later is a config change.

### D-03 · PRODUCT · OPEN — Separate branded store apps require each organization's own developer accounts

Apple's App Review Guideline 4.2.6 rejects apps built from a template unless the content owner submits them from its own developer account; the alternative it allows is one "picker" app hosting several organizations. Separate ComMP-AF and ComMP-Budox store apps therefore mean:

- AF (an association) enrolls in the Apple Developer Program as an organization (D-U-N-S number, yearly fee) and publishes ComMP-AF itself; Budox does the same.
- Google Play has a similar ownership expectation for branded apps.

This does not affect the demo (Android APK/development build + web). **Proposal:** keep separate branded apps as the target, but add an explicit Phase 2 gate: "each organization has (or agrees to open) its developer accounts". If an organization will not, fall back to a single ComMP store app with an organization picker, while keeping separate backends. Request: add this gate and fallback to `MASTER_PLAN.md` Phase 2.

### D-04 · TECH · DECIDED — One React web app for admin and public pages in the MVP

`admin-web` and `public-web` become one Vite + React + TypeScript app with two route groups (`/` public, `/admin` staff). The demo does not need SSR/SEO. When the public site needs SEO or must embed into the organizations' existing CMS, the public part is split out (static/SSR site or an embeddable widget). This removes one app to build, theme and deploy.

### D-05 · TECH · DECIDED — JavaScript monorepo tooling and a generated API client

- pnpm workspaces; no Nx/Turborepo until builds are slow.
- `packages/api-client`: TypeScript client generated from the API's OpenAPI document; web and mobile both use it, so contracts cannot drift.
- `packages/ui-tokens`: theme tokens per product (colors, logo paths, fonts) shared by web and mobile.

### D-06 · TECH · DECIDED — Authentication without an identity server

- OTP by email or SMS through `IOtpSender` (development provider writes the code to the console only in Development).
- The API issues a short-lived JWT access token and a rotating refresh token (stored hashed, revocable). No passwords, so no ASP.NET Core Identity UI and no OpenIddict/IdentityServer in the MVP.
- Web keeps the refresh token in an httpOnly cookie; mobile keeps it in `expo-secure-store`.
- OTP attempts and sends are rate-limited. MFA for privileged roles is a Phase 2 item, as in `ARCHITECTURE.md` §11.

### D-07 · PRODUCT · OPEN — "Payment status" should not be a manual follow-up choice

PRD §6.2 lists "Payment status: Current / Due soon / Overdue / Exempt / Not applicable" among the quick follow-up controls a mentor selects. Finance is the source of truth for that state (FIN-02). A manually selected value will drift from the ledger and can contradict it on the same profile card.

**Proposal:** the profile card and the follow-up form *show* payment status read-only, derived from Finance, to people with `Finance.Read` (or a narrower `People.PaymentSummary.Read`). Mentors without finance permission see nothing. Remove it from the selectable controls in PRD §6.2.

### D-08 · PRODUCT · OPEN — Role templates for the MVP

The personas are fine as *role templates* (permission bundles with a scope), not as a hierarchy. **Proposal for the MVP seed:** Attendant, Member, Volunteer, Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin; Guest is "no account". **Owner** is deferred: the pilots do not pay, and OrgAdmin covers the rest. PR/Leadership arrives with the P1 PR directory. Request: confirm, or name the role that must be in Demo-1.

### D-09 · PRODUCT · OPEN — Demo payment provider is a simulator until merchant sandbox credentials exist

PayTR and iyzico test credentials require a merchant application; Stripe test mode requires an account tied to a (German) entity. None of these exist yet (CLAUDE_HANDOFF §8 lists them as open questions).

**Proposal:** implement `SimulatedPaymentProvider` behind the same provider interface: an API-served hosted checkout page, an HMAC-signed webhook, replay/duplicate delivery from an admin tool, and failure/refund states. The acceptance item "test online payment … confirmed by webhook" is met with the simulator for Demo-1. Real adapters follow as soon as credentials exist: PayTR first for AF, Stripe for Budox. The signature, idempotency and allocation code is the same for both, so the simulator proves the hard part.

### D-10 · TECH · DECIDED — Background jobs with Hangfire on PostgreSQL

Reminders, digests, publishing retries and token-expiry checks run on Hangfire with PostgreSQL storage. Its dashboard (behind Sysadmin) covers the "background job monitoring" requirement without building a screen. Domain events that must not be lost (payment allocation, notifications) go through an outbox table that a job drains.

### D-11 · TECH · DECIDED — Media and image processing

- `IObjectStorage`: local filesystem in development, Cloudflare R2 (S3 API) in staging/production, as in ADR-008.
- Image variants with SkiaSharp (MIT). ImageSharp is avoided because of its split licence.
- Signed upload URLs, size/MIME limits, public and private buckets kept separate.

### D-12 · TECH · DECIDED — Local, cloud and CI environments

- **Windows/local:** `docker compose` with PostgreSQL and Mailpit (to catch dev email).
- **Claude Code cloud sessions:** there is no Docker daemon and `dot.net` is blocked. Install the SDK and PostgreSQL with apt (`dotnet-sdk-10.0`, `postgresql`). Integration tests read a connection string from the environment instead of Testcontainers.
- **CI (GitHub Actions):** backend build + tests against a PostgreSQL service container; web build; mobile typecheck and lint. No EAS builds in CI for now.

### D-13 · TECH · DECIDED — Authorization and scope enforcement

- Permissions are checked in the application layer through `IAuthorizationService` policies with scope (organization / branch / sub-organization / course / event).
- Branch- and sub-organization-scoped data also gets EF Core global query filters driven by the active scope. An architecture test forbids `IgnoreQueryFilters()` outside an allow-list.
- Every policy has an allowed and a denied integration test, as `CLAUDE_HANDOFF.md` §5 requires.

### D-14 · PRODUCT · OPEN — Split the MVP-Demo into Demo-1 (critical) and Demo-2

The owner's near-term goal is to see 3–4 critical features working on web and mobile at test level. `MVP_SCOPE.md` §2 A–G plus eight role views is larger than that. **Proposal:**

**Demo-1 (critical, web + Android dev build, AF Eskişehir + Budox synthetic data):**

1. Organization and access: AF + GEA + one branch, Budox + one location, scoped roles, default branch, branch switch.
2. People: list/search, profile card, quick follow-up with deterministic note, restricted notes, audit.
3. Events (and Budox courses at the level of enrolment): public/private/referral visibility, open/request/invite registration, capacity and waitlist, approval.
4. Dues and payments: dues plan, obligations, manual payment, simulated online payment with signed webhook and idempotency, purpose/recipient/account mapping, basic finance list.
5. Content: canonical item, daily quote/person template, in-app feed, public web page, manual publishing package (copy text, download image).

**Demo-2:** notifications (Expo push on a physical device, preferences, quiet hours, reminders), attendance, channel previews beyond the basic package, role-aware polish for all personas, inventory, PR directory, Budox Fight Night ticketing.

Items 1–2 are the foundation; 3–5 are the "3–4 critical features". Order stays as in `ROADMAP.md` priority rule. Request: agree, or move one item between the demos.

### D-15 · PRODUCT · OPEN — CLAUDE_HANDOFF §8 questions do not block Demo-1

With synthetic data, none of the §8 questions blocks Demo-1. Answers and working assumptions:

| Question | Answer / assumption for Demo-1 |
|---|---|
| Pilot AF branch | **Eskişehir** (owner decision) |
| Budox locations | 2–3 locations exist; the demo seeds one (owner) |
| Legal entity receiving AF dues | Assume the association itself; product sales to a placeholder related entity |
| Merchant provider | None yet; simulator (D-09) |
| SMS/email APIs | Fake providers; real adapters in Phase 2 |
| Website CMS | AF branch sites run WordPress (seen on the Eskişehir site); Budox unknown |
| Instagram professional accounts | Unknown; manual package only in Demo-1 |
| Mandatory person fields | Name, one contact method, default branch, consent record |
| Who sees mentor notes / PR contacts | Instructor of the person's course, BranchAdmin, OrgAdmin |
| Timezone / languages | AF: Europe/Istanbul, tr. Budox: Europe/Berlin, de + tr |

All of them must be confirmed with the organizations before Phase 2 (real data). Request: change §8 from "stop and ask" to "assume for Demo-1, confirm before Phase 2".

### D-16 · TECH · DECIDED — Mobile app variants

Expo (current SDK) with Expo Router. `app.config.ts` reads `COMMP_PRODUCT=af|budox` and sets name, bundle/package id, icon, splash, theme and API URL. One EAS project per product. Remote push needs a development build (Demo-2), as `ARCHITECTURE.md` §10 says.

### D-17 · PRODUCT · OPEN — GEA needs its own public identity inside AF

GEA has its own website, social accounts and public profile (UN INSARAG-accredited search and rescue). Modelling it inside AF is right, but its content must be publishable under the GEA brand and to GEA's own channels. **Proposal:** branding (name, logo, colors) and channel connections can be set per sub-organization; content items carry the publishing unit. P1, does not block Demo-1. Request: add to PRD CONTENT and ARCHITECTURE §5.

### D-18 · PRODUCT · OPEN — Receipt documents for association income

Turkish associations collect income with a receipt document (*alındı belgesi*); bank statements replace it only for income that comes through a bank (Dernekler Kanunu art. 11). A payment-provider transaction is not obviously a bank statement. **Proposal:** add a `ReceiptDocument` concept to Finance (P1): numbered per legal recipient, issued for manual cash/POS payments, with export for DERBİS e-alındı entry. Confirm the rule with the association's accountant before Phase 2.

### D-19 · PRODUCT · OPEN — Minors at Budox

Budox runs children's groups. The PRD mentions minors only under wellness. **Proposal:** a guardian relationship (AUTH-06 family grouping) where the guardian holds the account and pays; minimal child data; no direct push or messaging to children. P1 before Budox real data. Demo-1 seeds adults only.

### D-20 · RISK — Provider prices in the docs need written offers

The docs already say so; one more data point: public sources disagree on iyzico's rate (4.29% in the iyzico help center as quoted in `SOURCES.md`, 2.49% + 0.25 TL and 3.99% elsewhere). The TCMB cap for December 2026 is 3.39% for single-payment card transactions. Treat every rate as a placeholder until a written offer arrives.

### D-21 · RISK — Volunteer adoption, not technology, decides the pilot

Repeating the feasibility study's main risk: if staff keep using WhatsApp and spreadsheets, the product fails regardless of code quality. The Demo-1 flows must stay short (follow-up under 30 seconds, as in ROADMAP Milestone 2), and an Instagram → app import (read the organization's own posts into the feed) should be considered for Phase 3 so the editor's habit does not have to change first.

## Open items summary

| ID | Topic | Blocks |
|---|---|---|
| D-03 | Developer accounts for branded store apps | Phase 2 store release |
| D-07 | Payment status not a manual follow-up choice | People slice UI |
| D-08 | MVP role templates | Seed data |
| D-09 | Simulator as Demo-1 payment provider | Finance slice acceptance |
| D-14 | Demo-1 / Demo-2 split | Roadmap order |
| D-15 | §8 questions as assumptions | Nothing, if agreed |
| D-17 | GEA branding and channels | Phase 1 content (P1) |
| D-18 | Receipt documents | Phase 2 finance |
| D-19 | Minors at Budox | Phase 2 Budox data |

Until an item is answered, implementation follows the baseline docs, except where an item says otherwise: D-09 (simulator) and D-15 (assumptions) are needed to start, so Claude Code proceeds with them and flags it.
