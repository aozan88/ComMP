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

### D-02 · TECH · SUPERSEDED by owner decision O-1 — "Separate deployment" does not mean separate servers in the pilot

Isolation is kept: separate API processes/containers, separate databases, separate secrets, buckets, push credentials and merchant accounts. For cost and ops, both products may run on the same host and the same PostgreSQL *server* with two databases and two database users that cannot see each other's database. Splitting hosts later is a config change.

### D-03 · PRODUCT · AGREED (Phase 2 gate) — Separate branded store apps require each organization's own developer accounts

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

### D-06 · TECH · DECIDED (safeguards added, see review) — Authentication without an identity server

- OTP by email or SMS through `IOtpSender` (development provider writes the code to the console only in Development).
- The API issues a short-lived JWT access token and a rotating refresh token (stored hashed, revocable). No passwords, so no ASP.NET Core Identity UI and no OpenIddict/IdentityServer in the MVP.
- Web keeps the refresh token in an httpOnly cookie; mobile keeps it in `expo-secure-store`.
- OTP attempts and sends are rate-limited. MFA for privileged roles is a Phase 2 item, as in `ARCHITECTURE.md` §11.

### D-07 · PRODUCT · AGREED (with refinement) — "Payment status" should not be a manual follow-up choice

PRD §6.2 lists "Payment status: Current / Due soon / Overdue / Exempt / Not applicable" among the quick follow-up controls a mentor selects. Finance is the source of truth for that state (FIN-02). A manually selected value will drift from the ledger and can contradict it on the same profile card.

**Proposal:** the profile card and the follow-up form *show* payment status read-only, derived from Finance, to people with `Finance.Read` (or a narrower `People.PaymentSummary.Read`). Mentors without finance permission see nothing. Remove it from the selectable controls in PRD §6.2.

### D-08 · PRODUCT · AGREED (revised by D-22) — Role templates for the MVP

The personas are fine as *role templates* (permission bundles with a scope), not as a hierarchy. **Proposal for the MVP seed:** Attendant, Member, Volunteer, Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin; Guest is "no account". **Owner** is deferred: the pilots do not pay, and OrgAdmin covers the rest. PR/Leadership arrives with the P1 PR directory. Request: confirm, or name the role that must be in Demo-1.

### D-09 · PRODUCT · AGREED — Demo payment provider is a simulator until merchant sandbox credentials exist

PayTR and iyzico test credentials require a merchant application; Stripe test mode requires an account tied to a (German) entity. None of these exist yet (CLAUDE_HANDOFF §8 lists them as open questions).

**Proposal:** implement `SimulatedPaymentProvider` behind the same provider interface: an API-served hosted checkout page, an HMAC-signed webhook, replay/duplicate delivery from an admin tool, and failure/refund states. The acceptance item "test online payment … confirmed by webhook" is met with the simulator for Demo-1. Real adapters follow as soon as credentials exist: PayTR first for AF, Stripe for Budox. The signature, idempotency and allocation code is the same for both, so the simulator proves the hard part.

### D-10 · TECH · REVISED (Hangfire deferred to Demo-2) — Background jobs with Hangfire on PostgreSQL

Reminders, digests, publishing retries and token-expiry checks run on Hangfire with PostgreSQL storage. Its dashboard (behind Sysadmin) covers the "background job monitoring" requirement without building a screen. Domain events that must not be lost (payment allocation, notifications) go through an outbox table that a job drains.

### D-11 · TECH · DECIDED (upload security added) — Media and image processing

- `IObjectStorage`: local filesystem in development, Cloudflare R2 (S3 API) in staging/production, as in ADR-008.
- Image variants with SkiaSharp (MIT). ImageSharp is avoided because of its split licence.
- Signed upload URLs, size/MIME limits, public and private buckets kept separate.

### D-12 · TECH · REVISED (one PostgreSQL instance per product) — Local, cloud and CI environments

- **Windows/local:** `docker compose` with PostgreSQL and Mailpit (to catch dev email).
- **Claude Code cloud sessions:** there is no Docker daemon and `dot.net` is blocked. Install the SDK and PostgreSQL with apt (`dotnet-sdk-10.0`, `postgresql`). Integration tests read a connection string from the environment instead of Testcontainers.
- **CI (GitHub Actions):** backend build + tests against a PostgreSQL service container; web build; mobile typecheck and lint. No EAS builds in CI for now.

### D-13 · TECH · REVISED (scope-aware queries; filters are defence in depth) — Authorization and scope enforcement

- Permissions are checked in the application layer through `IAuthorizationService` policies with scope (organization / branch / sub-organization / course / event).
- Branch- and sub-organization-scoped data also gets EF Core global query filters driven by the active scope. An architecture test forbids `IgnoreQueryFilters()` outside an allow-list.
- Every policy has an allowed and a denied integration test, as `CLAUDE_HANDOFF.md` §5 requires.

### D-14 · PRODUCT · AGREED (narrow Android scope) — Split the MVP-Demo into Demo-1 (critical) and Demo-2

The owner's near-term goal is to see 3–4 critical features working on web and mobile at test level. `MVP_SCOPE.md` §2 A–G plus eight role views is larger than that. **Proposal:**

**Demo-1 (critical, web + Android dev build, AF Eskişehir + Budox synthetic data):**

1. Organization and access: AF + GEA + one branch, Budox + one location, scoped roles, default branch, branch switch.
2. People: list/search, profile card, quick follow-up with deterministic note, restricted notes, audit.
3. Events (and Budox courses at the level of enrolment): public/private/referral visibility, open/request/invite registration, capacity and waitlist, approval.
4. Dues and payments: dues plan, obligations, manual payment, simulated online payment with signed webhook and idempotency, purpose/recipient/account mapping, basic finance list.
5. Content: canonical item, daily quote/person template, in-app feed, public web page, manual publishing package (copy text, download image).

**Demo-2:** notifications (Expo push on a physical device, preferences, quiet hours, reminders), attendance, channel previews beyond the basic package, role-aware polish for all personas, inventory, PR directory, Budox Fight Night ticketing.

Items 1–2 are the foundation; 3–5 are the "3–4 critical features". Order stays as in `ROADMAP.md` priority rule. Request: agree, or move one item between the demos.

### D-15 · PRODUCT · AGREED (with corrections) — CLAUDE_HANDOFF §8 questions do not block Demo-1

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

### D-17 · PRODUCT · AGREED — GEA needs its own public identity inside AF

GEA has its own website, social accounts and public profile (UN INSARAG-accredited search and rescue). Modelling it inside AF is right, but its content must be publishable under the GEA brand and to GEA's own channels. **Proposal:** branding (name, logo, colors) and channel connections can be set per sub-organization; content items carry the publishing unit. P1, does not block Demo-1. Request: add to PRD CONTENT and ARCHITECTURE §5.

### D-18 · PRODUCT · DEFERRED (Phase 2) — Receipt documents for association income

Turkish associations collect income with a receipt document (*alındı belgesi*); bank statements replace it only for income that comes through a bank (Dernekler Kanunu art. 11). A payment-provider transaction is not obviously a bank statement. **Proposal:** add a `ReceiptDocument` concept to Finance (P1): numbered per legal recipient, issued for manual cash/POS payments, with export for DERBİS e-alındı entry. Confirm the rule with the association's accountant before Phase 2.

### D-19 · PRODUCT · AGREED for Demo-1; design DEFERRED (before Budox real data) — Minors at Budox

Budox runs children's groups. The PRD mentions minors only under wellness. **Proposal:** a guardian relationship (AUTH-06 family grouping) where the guardian holds the account and pays; minimal child data; no direct push or messaging to children. P1 before Budox real data. Demo-1 seeds adults only.

### D-20 · RISK — Provider prices in the docs need written offers

The docs already say so; one more data point: public sources disagree on iyzico's rate (4.29% in the iyzico help center as quoted in `SOURCES.md`, 2.49% + 0.25 TL and 3.99% elsewhere). The TCMB cap for December 2026 is 3.39% for single-payment card transactions. Treat every rate as a placeholder until a written offer arrives.

### D-21 · RISK — Volunteer adoption, not technology, decides the pilot

Repeating the feasibility study's main risk: if staff keep using WhatsApp and spreadsheets, the product fails regardless of code quality. The Demo-1 flows must stay short (follow-up under 30 seconds, as in ROADMAP Milestone 2), and an Instagram → app import (read the organization's own posts into the feed) should be considered for Phase 3 so the editor's habit does not have to change first.

---

## Independent review by ChatGPT — 12 December 2026

This review covers the baseline documents, current discussion decisions, and the Turkish feasibility study in this repository. It does not silently change the baseline. Recommendations and objections below require Claude/owner review; update affected baseline documents only after the relevant PRODUCT item is agreed or the TECH objection is resolved.

### Responses to existing items

#### D-02 — Shared host during the pilot

**ChatGPT:** Agree for synthetic demo environments, with a security caveat. Separate databases on one PostgreSQL server do not provide meaningful isolation if both applications use a shared superuser or a shared login that can connect to both databases. A host/PostgreSQL compromise also affects both products.

There is a concrete inconsistency: D-12's setup script creates one `commp` role with `CREATEDB` and makes it owner of both `commp_af` and `commp_budox`. That contradicts D-02's stated two-user isolation. Before implementing product data, use separate runtime roles (`commp_af_app`, `commp_budox_app`) with access only to their own database, no `CREATEDB`, and separate migration/owner credentials. Revoke unnecessary `PUBLIC CONNECT` privileges. Keep separate backups and secrets. Same-host hosting is acceptable for synthetic demo; production separation/region remains a Phase 2 decision.

#### D-03 — Branded store apps

**ChatGPT:** Agree with the Phase 2 gate and picker-app fallback. Keep runtime isolation independent from store distribution: a single store app does not require a shared database or shared identity. Do not start Apple/Google enrollment or pay developer fees until each organization explicitly agrees to own and maintain its store listing. Demo-1 web + Android development build is unaffected.

#### D-06 — OTP authentication

**ChatGPT:** No objection to avoiding a full identity server for this small pilot, but OTP authentication is security-sensitive and must not become a home-grown shortcut. Before real data: hash OTPs at rest; use short expiry and single use; rate-limit by contact and IP; use generic responses that do not reveal whether an account exists; rotate/revoke refresh tokens with reuse detection; use short access-token lifetime; secure, `httpOnly`, `SameSite` refresh cookies plus CSRF protection for browser refresh endpoints; never put tokens in localStorage; use `expo-secure-store` on mobile. MFA for privileged accounts must be a Phase 2 go-live gate. Development OTP must be impossible to enable outside Development.

#### D-07 — Payment status in follow-up

**ChatGPT:** Agree, with one refinement: derive the display from Finance obligations and allocations, not from a manually maintained person-level field. Status must be purpose-specific (membership dues vs course fee), currency-aware, and explainable rather than collapsing every financial purpose into one label. A member may see their own status; staff see it only with explicit permission. Mentors should not see it by default. Do not let payment status influence engagement or development signals.

#### D-08 — MVP role templates

**ChatGPT:** The proposed list is useful for seed accounts, but it mixes relationship types with authorization roles. See D-22. `Member` and `Attendant` should not automatically grant staff permissions; `Volunteer` describes a relationship/responsibility and may or may not include permissions; `Instructor`, `Editor`, `Finance`, `BranchAdmin` and `OrgAdmin` are permission bundles scoped to a unit/course/event. `Guest` is an unauthenticated/public state, not a role assignment. Keep `Owner` distinct from `OrgAdmin`; do not silently give technical Sysadmin access to private people/finance records.

#### D-09 — Simulated payment provider

**ChatGPT:** Agree. This is the right Demo-1 choice and is better than blocking on merchant onboarding. The simulator must be visibly labelled **DEMO ONLY** and must never be configurable as a production provider. Keep the same application payment lifecycle and idempotency code as real adapters. Test success, failure, cancellation, duplicate webhook, invalid signature, replay, partial allocation and refund. A browser redirect must never confirm payment. Do not describe simulator tests as proof of a real PayTR/Stripe integration.

#### D-10 — Hangfire and outbox

**ChatGPT:** Objection to introducing Hangfire in the initial skeleton solely for a future dashboard. Demo-1 has no scheduled push/reminder workload; adding a scheduler, dashboard, storage and operational configuration now creates cost before a real use case exists. Defer Hangfire to the first slice that needs durable scheduled/recurring work (currently Demo-2 / Roadmap Milestone 6). Use an outbox only when a side effect must reliably leave the transaction boundary; do not create an event-bus framework for every in-process domain event. If Hangfire is retained now, document the concrete Demo-1 job that requires it.

#### D-11 — Media processing

**ChatGPT:** Agree with local filesystem in development and an S3-compatible object-storage adapter later. Add upload security: verify file signatures rather than trusting MIME headers, cap size and pixel dimensions, generate server-side random object keys, strip EXIF/location metadata from public derivatives, and never expose private media through public buckets. Keep storage quotas and lifecycle/backup policy per product. R2 credentials are not a Phase 0 prerequisite.

#### D-12 — Environments and setup

**ChatGPT:** Agree with Docker Compose locally and PostgreSQL service containers in CI. The cloud-session workaround is environment-specific and must not dictate production architecture. Correct the shared database role issue under D-02. Separate schema migration privileges from runtime privileges: the runtime account should not own schemas or create databases/tables in production. If the cloud session cannot reach NuGet, report it and use the supported local/CI route rather than weakening dependency or supply-chain controls.

#### D-13 — Authorization and query filters

**ChatGPT:** Partial objection. Application-layer policy checks and negative integration tests are mandatory. However, an EF Core global filter driven only by the currently selected branch/sub-organization must not become the security model. Active branch is a UI context, not proof of authorization and not necessarily the only scope the user may query. It can also hide data needed by organization-level dashboards or content distributed across branches.

Recommended refinement: enforce authorization from the complete set of scoped role assignments and permissions; make application queries explicitly scope-aware; use global filters as a defensive default for hard boundaries, not as the sole branch authorization mechanism; keep filter bypasses in a tiny audited allow-list; and test cross-branch, cross-sub-organization, course/event scope, context switching and organization-wide views. PostgreSQL RLS may be evaluated as a second layer only if request scope can be safely set/reset under connection pooling and background jobs. Do not add RLS as a checkbox that creates false confidence.

#### D-14 — Demo-1 / Demo-2 split

**ChatGPT:** Agree with the proposed split. Keep Demo-1 mobile commitment deliberately narrow: the same core member journeys must be testable on Android, but do not build every staff/admin screen twice before validating web workflows. Web is the primary operational/admin surface; Android proves member-facing access, profile, event and payment views. Full admin parity on Android would be materially larger scope and should be stated explicitly.

Demo-1 should not include live social APIs, real payment credentials, real SMS/email, minors or real personal data. The manual publishing package is sufficient to prove the single-source content workflow.

#### D-15 — Assumptions for Demo-1

**ChatGPT:** Agree that unanswered organization questions should not block synthetic Demo-1. Treat every value in the table as replaceable demo configuration, not as a fact that can flow into production. Confirm Eskişehir as pilot branch if it was not explicitly confirmed elsewhere; otherwise label it provisional. Never treat the association-as-recipient or related-business placeholder as a legal conclusion. One contact method is needed for an account/OTP journey, but not necessarily every offline Person record. A default branch belongs to the relevant organization membership/relationship, not global Person identity. Do not require a generic consent record to create every person. Separate privacy-notice acknowledgement, applicable legal basis, and optional consents (marketing/media); refusal of optional consent must not block membership or event registration. Timezone/language values are editable configuration defaults.

#### D-17 — GEA public identity

**ChatGPT:** Agree. Include `PublishingUnitId` (or equivalent) on canonical content in the initial model so an item can be owned by AF or GEA. Branding resolution follows the publishing unit. Demo-1 needs the correct brand and public feed/page; separate GEA social OAuth connections and channel adapters can wait until Phase 3. This does not make GEA a separate tenant.

#### D-18 — Association receipt documents

**ChatGPT:** Agree with keeping this out of Demo-1 and seeking the association accountant's written interpretation before Phase 2. Do not automatically issue a document and label it a legally valid *alındı belgesi* until numbering, authorized signatories, cash/bank/provider treatment and applicable rules are confirmed. A generic transaction confirmation and a statutory association income receipt must be different document types.

#### D-19 — Minors at Budox

**ChatGPT:** Agree: adult-only synthetic seed data for Demo-1. Before real child records, design and review guardian authority, parental information/consent, contact routing, retention, instructor visibility and safeguarding. A guardian relationship is not just a generic family filter. Do not create child accounts or direct messaging/push to children by default.

#### D-21 — Adoption risk

**ChatGPT:** Agree that adoption is the primary product risk. Do not assume an Instagram import API will be available or cheap enough to solve it; keep it as a Phase 3 experiment after confirming account type, API permissions and actual editor workflow. Measure volunteer time saved and duplicate entry removed, not just app logins.

### New items

#### D-22 · PRODUCT · AGREED by owner (without Student, see O-2) — Separate person relationship/lifecycle from permission roles

The current PRD and seed plan use Guest, Attendant, Member, Volunteer, Instructor and Finance in one role vocabulary. The feasibility study itself describes two axes (relationship/participation and administrative permissions), and the domain model needs to preserve that distinction.

**ChatGPT recommendation:**
- `Person` is the human record and may exist without a login.
- `UserAccount` is an authentication identity linked to a Person when the person claims an account; public/guest browsing need not create a Person record.
- `OrganizationMembership` (or `ParticipationRelationship`) represents a person's relationship with AF/Budox/GEA and its lifecycle: prospect/attendant, member/student, paused, ended, etc. State vocabulary is configurable by organization and relationship type.
- `ScopedRoleAssignment` grants permissions only: Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin and Owner. Each assignment has a scope and validity period.
- Volunteer status/responsibility is represented as a relationship or assignment; it grants no system permissions unless a separate scoped role is assigned.
- Course enrolment remains separate from organization membership.

This prevents permissions being granted merely because someone is a Member or Volunteer, supports AF Member + GEA Volunteer, and allows an instructor who is not an association member. It also avoids a brittle single status field on Person.

**Owner decision required:** Do you agree that Member/Attendant/Volunteer are relationship or participation states, while Instructor/Editor/Finance/Admin roles are permission bundles? This is the one domain decision to settle before People and authorization slices. If agreed, revise D-08's seed roles accordingly.

#### D-23 · PRODUCT · AGREED — Resolve the Demo-1 notification scope contradiction

D-14 and `CLAUDE_CODE_BRIEF.md` move notifications to Demo-2. However, `MVP_SCOPE.md` §2G, its acceptance checklist, `PRD.md` NOTIF-01..07 and parts of `MASTER_PLAN.md` still mark notification preferences/push as MVP/P0. The documents disagree.

**ChatGPT recommendation:** Demo-1 includes minimum contact/consent records but no notification delivery or preference UI. Move preferences, quiet hours, Expo token registration, push and scheduled reminders to Demo-2 / Roadmap Milestone 6. Keep email/SMS adapters as later integration seams, not fake screens. Once agreed, update PRD priorities, MVP_SCOPE acceptance checklist, MASTER_PLAN Phase 1 and CLAUDE_HANDOFF to match D-14.

#### D-24 · PRODUCT · AGREED — Consent, notice and communication preferences are different records

D-15 makes a generic consent record a mandatory person field, while PRD describes contact preferences and consent records together. This risks treating all processing as consent-based and making optional marketing/media consent a condition of membership.

**ChatGPT recommendation:** model separately: (1) privacy-notice delivery/acknowledgement (evidence that the notice was presented, not itself a lawful basis); (2) purpose-specific consent where consent is the appropriate legal basis (e.g. optional marketing or media publication); (3) communication channel/category preferences and withdrawal; and (4) other applicable legal-basis/contractual records, reviewed by the organizations' advisers. Store version, language, timestamp, actor, purpose, scope and withdrawal history. Final legal wording is not needed for synthetic Demo-1, but the model must not conflate these concepts.

#### D-25 · RISK · ADDRESSED by owner decision O-1 — Production data-region separation must remain possible

The feasibility study suggests a shared EU virtual server for low cost, while product decisions require separate AF and Budox deployments. Separate databases on one host do not address cross-border transfer requirements or host-level blast radius.

**ChatGPT objection / recommendation:** same-host co-location is acceptable only for synthetic demo data. Deployment configuration must allow AF and Budox to run in different regions/providers without code changes. Before AF real data, review KVKK international-transfer requirements and choose an approved hosting/transfer arrangement; before Budox real data, confirm GDPR/DSGVO processor, data-residency and contractual requirements. Do not hard-code a shared EU server as production target. This is a Phase 2 gate, not a Demo-1 blocker.

#### D-26 · RISK · ACCEPTED as a content rule — Public content needs rights provenance, not only attribution

The daily quote/person template includes source and credit, but attribution alone does not grant image, portrait, text or translation rights. Add media/content provenance: creator/source, licence or permission basis, allowed channels/territories, expiry/review date, and evidence/consent reference where applicable. Public derivatives should have EXIF location metadata removed. Synthetic demo assets must be fictional or explicitly rights-cleared.

#### D-27 · RISK · ACCEPTED as a Phase 2 gate — Person import, duplicate resolution and data ownership

The feasibility study expects Excel/CSV migration and the product depends on one reliable person history. Before Phase 2 import, define field mapping, duplicate detection, shared family contact handling, source-system IDs, merge audit and correction/export ownership. Do not enforce email/phone uniqueness as a one-person-one-contact invariant: families may share a phone/email, and one person may have multiple contact methods. CSV import is not a Demo-1 blocker, but a safe import/merge plan is a Phase 2 gate.

### Recommended order of resolution

1. **Owner answer:** D-22 (relationship/lifecycle vs permission roles). This affects the core Person, membership and authorization model.
2. **Agree scope:** D-14 and D-23 together; then reconcile conflicting P0/P1 notification requirements across baseline docs.
3. **Accept technical safeguards:** D-02/D-12 separate DB credentials, D-06 OTP safeguards, D-13 scope enforcement, D-10 job deferral.
4. **Record as Phase 2 gates:** D-03 store accounts, D-15 real-world assumptions, D-18 statutory receipts, D-19 minors, D-25 data regions, D-27 import.
5. **Record as content rules:** D-17 GEA publishing identity and D-26 rights provenance.

Until these are resolved, the safe implementation path is Phase 0 skeleton only. Do not implement the People/role schema against the mixed role vocabulary before D-22 is answered.


#### D-28 · PRODUCT · AGREED — Do not auto-start implementation before owner sign-off

CLAUDE_CODE_BRIEF.md §2 says Phase 0 can start directly, and §8 tells Claude Code to continue from Phase 0 through all Demo-1 slices without waiting for another owner decision. That conflicts with the current governance goal: reconcile DISCUSSION.md, reach mutual agreement, then begin development.

**ChatGPT recommendation:** until the owner confirms the discussion decisions, Claude Code must remain in review/planning mode and make no code changes. After sign-off, implement Phase 0 only and stop at its gate. Phase 1 begins only after the owner reviews the Phase 0 report and explicitly authorizes it. Remove the instruction to continue automatically through slices B-F. This keeps the project controllable and prevents unresolved product decisions from becoming code.

---

## Owner decisions — 12 December 2026

**Ozan (owner):** the Demo-1 questions are answered. The answers in the ChatGPT review above are accepted as the Demo-1 answers, with the decisions below. This is the owner sign-off that D-28 asks for. The baseline documents were updated in the same change.

### O-1 — Only the codebase is shared; infrastructure is separate per product

AF and Budox share the source code and the domain model, because the domain is the same. Everything beyond the code is separate per product: infrastructure, servers/hosts, PostgreSQL servers, databases, configuration, secrets, storage, push and payment credentials, domains, backups and monitoring.

- This replaces D-02. AF and Budox do not share a host or a PostgreSQL server in any hosted environment (demo/staging/production), not even with synthetic data.
- It resolves the D-02/D-12 role inconsistency and D-25: each product can run in its own region/provider without code changes. KVKK/GDPR transfer and processor reviews stay Phase 2 gates before real data.
- On a developer machine (and in a cloud coding session) both products may run on the same computer, but each uses its own PostgreSQL instance and its own credentials, so no code path or config can reach the other product's data.
- Inside each product, ChatGPT's role split applies: a runtime role (`commp_af_app` / `commp_budox_app`) with access only to its own database, no `CREATEDB`, and a separate migration/owner role.

### O-2 — D-22 accepted: relationship is separate from permission

Two axes, never mixed:

| Axis | Values | Grants permissions? |
|---|---|---|
| Relationship / participation (`OrganizationMembership`, scoped to organization or sub-organization) | **Guest**, **Attendant**, **Member**, **Volunteer**, each with a lifecycle state (e.g. active, paused, ended) | No |
| System permission (`ScopedRoleAssignment`, scoped to organization / branch / sub-organization / course / event, with a validity period) | **Instructor**, **Editor**, **EventManager**, **Finance**, **BranchAdmin**, **OrgAdmin**, **Sysadmin**, **Owner** | Yes, through the permission catalog |

- Example: a person who is AF Member + GEA Volunteer cannot edit content unless they also hold an Editor assignment.
- **Student is not added** as a relationship type or a role. A person who takes a course is identified by `CourseEnrollment`, which stays separate from organization membership. The word "student" may still appear in prose about Budox courses, but it is not a stored type.
- Guest is a public visitor or a known person with no active relationship. It needs no account and no assignment.
- `Owner` stays distinct from `OrgAdmin`. `Sysadmin` gets no automatic access to private people or finance records.
- D-08 is revised accordingly: Demo-1 seeds relationships (Attendant, Member, Volunteer) and permission roles (all eight above) as separate records.

### O-3 — Answers taken from the review

| Item | Accepted answer |
|---|---|
| D-03 | Phase 2 gate; no Apple/Google enrolment or fees until each organization agrees to own its listing. Picker-app fallback keeps separate backends. |
| D-06 | OTP safeguards from the review are required before real data; dev OTP cannot be enabled outside Development; MFA for privileged roles is a Phase 2 go-live gate. |
| D-07 | Payment status is derived read-only from Finance obligations/allocations, per purpose and currency. Members see their own; staff only with permission; mentors not by default. It never feeds engagement signals. |
| D-08 | Revised by D-22 (O-2). |
| D-09 | Simulator for Demo-1, visibly labelled DEMO ONLY, impossible to configure as a production provider, same lifecycle/idempotency code as real adapters. |
| D-10 | Claude accepts the objection: no Hangfire in Phase 0 or Demo-1. It arrives with the first durable scheduled job (Demo-2 reminders). Outbox only where a side effect must leave the transaction reliably. |
| D-11 | Add upload security: file-signature check, size/pixel caps, random object keys, EXIF/location stripping for public derivatives, no private media in public buckets. |
| D-12 | One PostgreSQL instance per product locally and in CI; separate runtime and migration roles (O-1). |
| D-13 | Claude accepts the refinement: authorization uses the full set of scoped assignments; queries are explicitly scope-aware; the active branch is UI context, not authorization; global filters are a defensive default for hard boundaries, with an audited bypass allow-list. RLS only if evaluated later. |
| D-14 | Agreed. Web is the primary admin surface; Android proves member journeys (access, profile, events, payment views). No live social APIs, real payments, real SMS/email, minors or real personal data in Demo-1. |
| D-15 | Agreed as replaceable demo configuration. Eskişehir is confirmed by the owner. Mandatory person fields: a name; one contact method only for people with an account; default branch belongs to the membership. No generic consent record is required to create a person (D-24). |
| D-17 | `PublishingUnitId` on canonical content from the first content model; branding follows the publishing unit. Separate GEA social connections in Phase 3. |
| D-18 | Out of Demo-1; accountant's written interpretation before Phase 2. Transaction confirmation and statutory receipt are different document types. |
| D-19 | Adult-only synthetic data in Demo-1; guardian design reviewed before real child records. |
| D-21 | Measure volunteer time saved and duplicate entry removed; Instagram import is a Phase 3 experiment. |
| D-23 | Notifications (preferences, quiet hours, Expo tokens, push, reminders) move to Demo-2 / Roadmap Milestone 6. Demo-1 keeps only minimum contact records. |
| D-24 | Privacy-notice acknowledgement, purpose-specific consent, communication preferences and other legal-basis records are separate records. |
| D-26 | Content/media provenance: creator/source, licence or permission basis, allowed channels, review/expiry date, evidence reference. |
| D-27 | No one-person-one-contact uniqueness on email/phone. Import/merge plan is a Phase 2 gate. |
| D-28 | Owner sign-off is this section. Claude Code implements Phase 0 only and stops at its gate. Phase 1 starts only when the owner explicitly authorizes it after the Phase 0 report. |

## Status summary

| ID | Status | Blocks |
|---|---|---|
| D-01, D-04, D-05, D-16 | DECIDED | — |
| D-02 | SUPERSEDED by O-1 | — |
| D-06, D-11 | DECIDED with added safeguards | Real data (D-06) |
| D-10, D-12, D-13 | REVISED per review | — |
| D-03 | AGREED, Phase 2 gate | Store release |
| D-07, D-08, D-09, D-14, D-15, D-17, D-22, D-23, D-24, D-28 | AGREED | — |
| D-18 | DEFERRED | Phase 2 finance |
| D-19 | AGREED for Demo-1; design deferred | Budox real data |
| D-20, D-21 | RISK | — |
| D-25 | ADDRESSED by O-1; legal review is a Phase 2 gate | AF/Budox real data |
| D-26 | Content rule | — |
| D-27 | Phase 2 gate | Real-data import |
| D-29 | DECIDED (Phase 0) | — |
| D-30 | DECIDED (slice B) | — |

No PRODUCT item is open for Demo-1. Next step: Phase 0 skeleton, then stop at the `phase-0` gate (D-28).

---

## Phase 0 implementation notes — 12 December 2026

### D-29 · TECH · DECIDED — How the product/database boundary is enforced in code

Small choices made while building the skeleton; none changes a baseline decision.

- **Product selection.** The API reads `COMMP_PRODUCT=af|budox` and loads only `deployments/<product>/appsettings/*.json`. Startup fails if the loaded file names a different product key. The launch profiles `af` and `budox` set the variable.
- **Database ownership marker.** The first migration creates `commp.product_instance`. The migrator writes the configured `ProductId` into it once and refuses to run against a database claimed by the other product; `/health/ready` and `/api/system/status` report `ProductMismatch` (not ready) if the runtime connection reaches the wrong database. Integration tests cover both cases.
- **Runtime grants.** The brief says the first migration grants the runtime role its privileges. Role names differ per product (`commp_af_app`, `commp_budox_app`) while migrations are shared code, so the grants (`USAGE` on the schema, data privileges on tables and sequences, `ALTER DEFAULT PRIVILEGES`) are applied by the migrator after every migration run, for the role in `Database:RuntimeRole`. The runtime role gets no access to the migrations history table. Tests check that it cannot create or drop tables or create databases.
- **Migrations run through the API binary** (`dotnet run --project backend/src/ComMP.Api --launch-profile af -- migrate`) with the owner-role connection `ConnectionStrings:Migrations`; the API itself never migrates at startup. `dotnet ef` is used only to add migrations.
- **API contract.** `packages/api-client/openapi.json` is checked against the running API by an integration test; the TypeScript schema is generated from it and CI fails on drift.
- **Branding** lives in `packages/ui-tokens` (D-05); `deployments/<product>/branding` is not created until real assets exist.
- **Local development connection strings** with throwaway passwords sit in `deployments/<product>/appsettings/appsettings.Development.json` so a clean clone runs without extra steps. The base `appsettings.json` of each product holds no connection string; a test checks this.

### D-30 · TECH · DECIDED — Slice B implementation choices

- **Use cases query EF Core directly.** `ComMP.Application` references `Microsoft.EntityFrameworkCore` and works through `IAppDbContext` (DbSets + SaveChanges), implemented by the Npgsql context in Infrastructure. This follows `CLAUDE_HANDOFF.md` §5 ("avoid generic repository abstractions that hide EF Core without benefit"). The architecture test still forbids Application → Infrastructure, Npgsql and ASP.NET Core.
- **Permission catalog in code.** `RoleCatalog` maps each of the eight roles to permissions (`People.Read`, `Content.Edit`, …) and to the scope kinds it may be assigned at. Checks always name a permission and a scope (`AccessScope`), never a role. Organization scope covers its branches and sub-organizations; branch, sub-organization, course and event scopes cover only themselves. Relationships are never read by a permission check (O-2).
- **Who may grant what.** Owner: every role except Sysadmin. OrgAdmin: every role except Owner, OrgAdmin and Sysadmin. BranchAdmin: Instructor and EventManager in its own branch. Nobody grants or revokes their own roles or branch access. Sysadmin has no people or finance permission.
- **Authorized branches for the context switch** = default branches of active relationships ∪ granted branch access ∪ branches covered by valid role assignments. Branch access changes context only, never authority. Switches are audited.
- **OTP sign-in (D-06 safeguards).** Codes are 6 digits, stored as HMAC hashes, single use, 10-minute expiry, 5 attempts, newest code closes older ones, 5 codes per contact per 15 minutes (200 in Development), an IP rate limit on `/api/auth/*`, and the same 202 answer for unknown contacts. Access tokens are 10-minute JWTs; refresh tokens rotate, are stored hashed, and reuse of a rotated token revokes the whole family. Web: refresh token only in an httpOnly, Secure, SameSite=Strict cookie scoped to `/api/auth`, plus a required `X-Commp-Client: web` header (forces a CORS preflight). Mobile: refresh token in the body, kept in `expo-secure-store`. The development OTP sender and `/api/dev/otp` exist only in Development; outside Development startup refuses `dev-` keys.
- **Demo seed.** `dotnet run --project backend/src/ComMP.Api --launch-profile af -- seed` loads `deployments/<product>/seed/seed.json` with deterministic ids (safe to re-run; refused in Production). All people are fictional, adults only, on `example.test` addresses.

### D-31 · TECH · DECIDED — Slice C (people) implementation choices

- **Person scope.** A person is in a branch's scope through the default branch of an active or paused relationship, a sub-organization relationship, or the branch that registered them (`registered_branch_id`). Guests and leads have no relationship record (O-2), so registration is what lets a branch see its own leads. Out-of-scope people answer 404, a missing permission answers 403.
- **Follow-up options are product configuration** (`FollowUp` section in `deployments/<p>/appsettings`), with labels per language. The API rejects keys that are not configured. Labels are transparent and non-diagnostic; there is no free-text "trait" field.
- **Notes.** The suggested note is built only from the selections (`NoteComposer`, deterministic, fixed `dd.MM.yyyy` dates). `INoteRewriter` is the AI seam; Demo-1 ships `NoNoteRewriter`, and any future provider only rephrases the draft and is always confirmed by staff.
- **Restricted notes** are never part of a card or history response. They are read one at a time through `GET …/follow-ups/{id}/private-note`, which needs `People.RestrictedNotes.Read` and writes a `note.restricted.viewed` audit event. Audit summaries never contain note text.
- **Recording a follow-up updates the card** (engagement, tendency, stage, next follow-up, last follow-up). A follow-up without a next date clears the scheduled one.
- **Privacy (D-24).** Notice acknowledgement and consent are separate tables; consent is per purpose from configuration, one active record per purpose, and withdrawal keeps history.
- **Payment summary (D-07).** The card carries a `paymentSummary` slot only for callers with `People.PaymentSummary.Read` in scope; Finance fills it in slice E.

### D-32 · TECH · DECIDED — Slice D (events and courses) implementation choices

- **Visibility (EVT-02).** Public: everyone, including anonymous callers. Private: people with an active relationship with the organization (or already registered). Referral: only people with an invitation or registration. Event managers see every event in their `Event.Manage` scope. Drafts are staff-only.
- **Registration (EVT-03).** Open confirms or waitlists by capacity; RequestApproval waits for staff; InviteOnly and Referral need a staff invitation, which the person accepts; MemberOnly needs an active Member relationship (403 `not_eligible` otherwise). Course-level eligibility is P1.
- **Capacity (EVT-04).** The event keeps a confirmed count, protected by PostgreSQL `xmin` optimistic concurrency with up to three retries, so parallel requests cannot oversell the last seat (tested). Cancelling or declining a confirmed seat promotes the oldest waitlisted registration.
- **Guest requests.** `POST /api/events/{id}/guest-requests` needs no account (rate limited like auth). It records a lead at the event's branch, a privacy-notice acknowledgement and a Requested registration, and always answers 202. Leads are not merged by contact (D-27).
- **Approval can start a relationship** (Attendant or Member, MVP_SCOPE §7 step 3). That part needs `People.Update` at the branch; an event manager without it can still confirm the seat.
- **Courses.** A course belongs to one branch (optionally a sub-organization) and has one instructor. An enrolment is course participation, not a relationship, and grants nothing (O-2). Course managers enrol; instructors (`Course.Teach` or the named instructor) see the roster and change enrolment status. Course fees arrive with Finance (slice E).
- The domain type is `CommunityEvent` (CA1716 forbids `Event`); the table is `event`.

### D-33 · TECH · DECIDED — Slice E (finance and payments) implementation choices

- **Purpose → legal recipient → account (FIN-01).** Each financial purpose (Dues, CourseFee, Donation, EventFee, Sales) points to one financial account, which names the legal recipient and its currency. GEA purposes carry the GEA sub-organization and can point to a GEA account. Finance permissions are scoped to the organization or sub-organization.
- **Money.** `decimal(12,2)` with a three-letter currency on every amount. Totals are shown per purpose *and* currency and are never summed across currencies.
- **Obligations (FIN-02).** One obligation per person and purpose, optionally from a dues plan (Once, Monthly, Yearly). Status is derived, never typed: Exempt, Paid, Refunded, PartiallyPaid, Overdue (past due date) or Expected. Allocations are capped at the outstanding amount; overpayment through a provider is recorded as `processed_overpayment` for staff review.
- **Manual payments (FIN-03).** Finance staff record Cash, POS or BankTransfer with an optional reference, and can refund them directly. They cannot record an `Online` payment by hand: online payments exist only through the provider webhook.
- **Provider and webhook (FIN-04/05, D-09).** `IPaymentProvider` with one implementation, the simulator. Its hosted checkout and every page it shows are labelled DEMO ONLY; no card data is entered or stored. The webhook (`POST /api/payments/webhooks/{provider}`) checks an HMAC-SHA256 signature over `timestamp.body` with a five-minute tolerance (401 otherwise), stores every delivery with a payload hash, and is idempotent twice over: a unique (provider, event id) for deliveries and a unique (provider, provider transaction id) for transactions. A replayed delivery is counted as a duplicate and changes nothing (tested, and visible on the webhook log page).
- **Online refunds** go through the provider; the ledger changes only when the provider's refund webhook arrives.
- **Production guard.** The API refuses to start with the simulator in Production, with a webhook secret under 32 characters, or with a `dev-` secret outside Development.
- **Payment status on the person card (D-07)** is read from obligations per purpose and currency, behind `People.PaymentSummary.Read`. The Owner bundle now includes that permission (it already sees everything else on the card); Finance has it; BranchAdmin does not.
- **Deferred:** receipt documents, instalment schedules, automatic monthly obligation generation (staff create obligations from a plan in Demo-1), a real merchant sandbox.

### D-34 · TECH · DECIDED — Slice F (content) implementation choices

- **One canonical item** (title, body, language, category, quote + who said it, source/credit and text rights, CTA, optional event, image, channels, publication window). Kinds: DailyQuote (needs quote, author and source), EventPromo (needs an event), Prompt, Article. CTA links must be `https://` or a site-relative path.
- **Publishing unit (D-17)** is the organization or one sub-organization (GEA). Branding (name, colours, hashtags, "open channel" links) comes from each product's `Content:PublishingUnits` configuration, keyed by slug, so AF and GEA items look different on the same page.
- **Channels.** App and Website are native: publishing puts the item in `GET /api/content/feed` and on the public page `/c/{id}`. Instagram, Facebook and WhatsApp get a **channel variant** (caption, hashtags, crop) built deterministically from the item, without AI and without rewriting; a hand-edited variant is kept when variants are regenerated. They are posted by hand from a **package** (zip: caption, cropped image, steps) and then marked as posted with an optional link. No channel is published through an API in Demo-1, and WhatsApp Status never will be (no API).
- **Rights (D-26).** Every image records creator/source, licence basis, allowed channels, optional review date and an evidence reference (required for written permission or a licence). Publishing, packaging and "mark as posted" are refused (`400 rights`) when the image may not go to that channel or its review date has passed. Text carries its own source and licence.
- **Uploads (D-11).** Type is decided by file signature (JPEG, PNG, WebP), 8 MB, 200–8000 px and 40 MP caps, random server-side keys. The original is stored privately and never served; the public rendition and its crops (square 1080², portrait 1080×1350, landscape 1200×630) are fresh JPEG encodes with SkiaSharp (MIT), so EXIF and GPS data are gone (tested). Media is public only while a live app/website item uses it; otherwise it needs `Content.Edit`.
- **Storage.** `IObjectStorage` with a local-disk adapter under `.data/<product>` (git-ignored) in Development. The S3-compatible (R2) adapter comes with staging.
- **Permissions.** `Content.Edit` to write and prepare, `Content.Publish` to publish, archive and mark as posted, both at the item's organization/sub-organization scope. A relationship never grants either (MVP_SCOPE §7 step 5, tested with Ayşe: AF Member + GEA Volunteer).
- **Demo images** are drawn at seed time (abstract shapes, no photos, no likeness of a real person); the quoted "people" are fictional and labelled so.
- **Deferred:** approval queue and editorial calendar, scheduled publishing jobs (the window is honoured on read), YouTube metadata, platform-accurate previews beyond the basic layouts (Demo-2), direct publishing adapters (Phase 3).

### D-35 · TECH · DECIDED — Hosted demo deployment (Demo-1)

- **One stack per product, on that product's own server** (O-1, ADR-001): PostgreSQL, API, media volume, HTTPS certificate and secrets are never shared. `deploy/compose.yml` runs one product, chosen by its env file; `deploy/new-env.sh` writes fresh random secrets on the server (git-ignored).
- **Same origin for web and API.** Caddy serves the web build and proxies `/api`, `/health`, `/openapi` to the API, so CORS stays narrow and the refresh cookie stays `Secure` + `SameSite=Strict`. That origin is also the mobile build's API URL, `Payments:PublicBaseUrl` and `Content:PublicSiteUrl`. HTTPS from Let's Encrypt (Caddy).
- **Environment `Demo`**: not Development (no `dev-` keys, no `/api/dev/otp`) and not Production (the DEMO ONLY payment simulator and the synthetic seed stay allowed). Media on a local volume until the R2 adapter (D-11).
- **Roles.** Migrations run as the owner role (`migrate` job); the API connects as the runtime role. Only the web container is exposed; the API trusts forwarded headers because only Caddy reaches it.
- **Provider** is the owner's choice (small VM per product recommended). Synthetic data only until the Phase 2 hosting review (D-25).

### D-36 · TECH · DECIDED (owner, 12 Dec 2026) — Sign-in codes on the hosted demo

D-06 keeps the development code sink and `/api/dev/otp` in Development only, and no real OTP provider exists before Phase 2, so nobody could sign in on the hosted demo. The owner chose a **key-protected demo inbox**:

- Exists only when `ASPNETCORE_ENVIRONMENT=Demo`; not in Development (which keeps `/api/dev/otp`) and never in Production. The API refuses to start in Demo without `DemoInbox:Key` (at least 32 characters, not `dev-`).
- `GET /api/demo/inbox` with header `X-Demo-Key` returns the unexpired codes (latest per contact, at most 50), compared in constant time and rate-limited like the auth endpoints. Codes are kept in memory only and never logged.
- Testers open `/demo/inbox` on the product's web origin and type the key. The key lives in the server's env file and is handed out by hand; it is never in a web or mobile bundle (the mobile preview builds only link to the page).
- Synthetic data only: before real people use a hosted environment, a real OTP provider replaces it (Phase 2).

