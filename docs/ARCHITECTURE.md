# ComMP — Architecture and Technical Decisions

**Baseline:** .NET 10 + React + PostgreSQL + Expo  
**Architecture style:** Modular monolith, clean boundaries, separate branded deployments.

## 1. Deployment model: shared code, isolated products

ComMP-AF and ComMP-Budox are separate products at runtime:

- separate app identity, name, icon, splash and theme;
- separate infrastructure: hosts/servers, network, backups and monitoring;
- separate backend deployment;
- separate PostgreSQL server/instance and database, with a runtime role (no `CREATEDB`, access only to its own database) and a separate migration/owner role;
- separate configuration and secrets;
- separate object-storage bucket/prefix and credentials;
- separate push credentials and app registrations;
- separate OAuth/social provider credentials;
- separate payment merchant accounts;
- separate SMS/email provider configuration;
- no cross-product identity federation or shared user data.

They share **only** the source code and domain model, because the domain is the same (owner decision O-1 in `DISCUSSION.md`, which replaces D-02). Nothing from infrastructure upward is shared, in any hosted environment (demo, staging, production), even with synthetic data. Each product can therefore run in its own region and provider without code changes (D-25). This is not a shared multi-tenant SaaS database.

On a developer machine or in a cloud coding session, both products may run on the same computer, but each uses its own PostgreSQL instance and credentials.

Within each product deployment, the application supports multiple branches and sub-organizations.

## 2. Repository strategy

### Recommendation: one monorepo first; no Git submodules in MVP

Suggested structure:

```text
ComMP/
├── apps/
│   ├── api/                    # ASP.NET Core host
│   ├── admin-web/              # React + TypeScript
│   ├── public-web/             # React public pages / CMS output
│   └── mobile/                 # Expo React Native
├── src/
│   ├── ComMP.Domain/
│   ├── ComMP.Application/
│   ├── ComMP.Infrastructure/
│   ├── ComMP.Contracts/
│   └── ComMP.SharedKernel/
├── modules/
│   ├── IdentityAccess/
│   ├── Organization/
│   ├── People/
│   ├── Events/
│   ├── Courses/
│   ├── Finance/
│   ├── Content/
│   ├── Notifications/
│   ├── Integrations/
│   ├── Inventory/
│   └── PublicRelations/
├── deployments/
│   ├── af/
│   │   ├── appsettings/
│   │   ├── branding/
│   │   ├── compose/
│   │   └── seed/
│   └── budox/
│       ├── appsettings/
│       ├── branding/
│       ├── compose/
│       └── seed/
├── tests/
│   ├── unit/
│   ├── integration/
│   └── architecture/
├── docs/
└── README.md
```

The exact physical layout can change, but module boundaries and deployment separation must remain explicit. The layout actually adopted is in `DISCUSSION.md` D-01, D-04, D-05 and `CLAUDE_CODE_BRIEF.md` §4 (four backend projects with module folders, one web app, pnpm workspaces).

### Why not submodules now?

Git submodules introduce pinned commit references, detached-HEAD confusion, independent update/release steps and additional onboarding friction. They solve a problem only when the shared component genuinely has an independent lifecycle and consumers need to pin versions.

For this project:
- keep the core in the ComMP repository;
- use separate build/deploy profiles for AF and Budox;
- use CI variables/secrets to select product configuration;
- use Git tags/releases for deployable versions;
- if a third party needs source, create a controlled private fork or release branch and define an upstream update policy.

If the shared domain later becomes a separately versioned library used by unrelated repositories, publish stable .NET projects as private NuGet packages. Use Git submodules only if there is a concrete operational reason and the team accepts the maintenance overhead.

## 3. Backend architecture

Use a modular monolith, not microservices.

Recommended layers:
- **Domain:** entities, value objects, domain rules, events.
- **Application:** use cases, commands/queries, authorization checks, orchestration.
- **Infrastructure:** EF Core/PostgreSQL, storage, payment and channel adapters, SMS/email/push.
- **API host:** authentication, request pipeline, API versioning, dependency injection, health checks.

Use ASP.NET Core on .NET 10 LTS. As of 12 Dec 2026, .NET 10 is supported through November 2028. Do not start a new production baseline on .NET 8/9, which have reached end of support.

EF Core is the default persistence choice unless a specific technical reason favors another library. Use explicit migrations and integration tests against PostgreSQL.

## 4. Domain boundaries

| Module | Owns |
|---|---|
| IdentityAccess | User accounts, authentication links, permission-role assignments, permissions, sessions |
| Organization | Organization profile, branches, sub-organizations, scope tree, settings |
| People | Person profile, organization relationships (Attendant/Member/Volunteer and their lifecycle), privacy-notice acknowledgements, consents, communication preferences, relationship follow-ups |
| Events | Event definition, visibility, invitations, registrations, waitlists, attendance |
| Courses | Course/program, instructor assignment, enrolment, attendance, milestones |
| Finance | Dues plans, obligations, payment attempts, transactions, allocations, financial accounts, refunds |
| Content | Canonical content with publishing unit, media metadata and provenance, editorial calendar, approvals, channel variants |
| Notifications | Preferences, schedules, templates, delivery attempts, in-app inbox |
| Integrations | OAuth connections, provider capabilities, tokens, webhooks, health status |
| Inventory | Products, suppliers, stock movements, orders |
| PublicRelations | Restricted contact directory, expertise and organization responsibilities |
| Audit | Security and business audit events (cross-cutting) |

Avoid circular module references. Modules communicate through application interfaces and domain events.

## 5. Organization, branch and sub-organization model

Core model:

```text
Organization
 ├── Branch A
 ├── Branch B
 └── Sub-organization / Program (e.g. GEA)
      ├── Team
      └── Program
```

Person identity belongs to the application deployment's organization ecosystem. Relationships and permissions are two separate, scoped axes (`DISCUSSION.md` D-22, accepted by the owner):

```text
Person                                   (may exist without a login)
 ├── UserAccount                         (only when the person claims an account)
 ├── OrganizationMembership (Aktiffelsefe: Member, active, default branch: Eskişehir)
 ├── OrganizationMembership (GEA: Volunteer, active)
 ├── ScopedRoleAssignment   (Eskişehir branch: Instructor, valid from/to)
 ├── CourseEnrollment       (Tai Chi course: enrolled)
 └── BranchAccess           (Branch B: authorized)
```

- `OrganizationMembership` holds the relationship: Attendant, Member or Volunteer, with a configurable lifecycle state (active, paused, ended). Guest is a public visitor or a person with no active relationship and needs no record.
- `ScopedRoleAssignment` holds permissions only: Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner. Each has a scope and a validity period.
- A relationship never grants permissions. AF Member + GEA Volunteer cannot edit content without an Editor assignment.
- There is no "Student" type. Course participation is `CourseEnrollment`, separate from organization membership; an instructor need not be an association member.

GEA is modeled as a sub-organization/program inside the AF deployment, not as a separate tenant. A person can have different relationships and roles at AF and GEA.

Budox is isolated in another deployment/database. Do not create a shared global person table.

### Default branch and context switching

- Each active organization membership has one default branch (the default branch belongs to the membership, not to global person identity).
- Additional branch access is granted separately.
- The user's normal experience opens in their default branch.
- A manager may switch to another authorized branch from a visible context selector.
- Context switching changes the active operational scope, not the user's default branch.
- Changes made while acting in another branch include active scope in audit records.
- A user cannot grant themselves additional branch access.

## 6. RBAC and policy authorization

Use permission-role assignments + permissions + scope, not a hard-coded role hierarchy. Relationships (Member, Volunteer, …) are not inputs to permission checks, except where a rule is explicitly about eligibility (e.g. a member-only event registration).

Example:
- Person A: Member relationship at Aktiffelsefe; Volunteer relationship at GEA; no permissions from either.
- Person A: EventManager role for one event.
- Person B: BranchAdmin role for Branch 1 and Member relationship with default branch Branch 2.

Authorization should be expressed through policy checks such as:
- `People.Read` at branch scope;
- `People.Update` at organization scope;
- `Finance.Reconcile` at designated financial-account scope;
- `Content.Publish` for assigned channels;
- `Event.Manage` for selected events.

Never rely on hiding a UI button as the security boundary. Enforce permissions in application/API layer and test negative access cases.

Scope enforcement (`DISCUSSION.md` D-13, revised):
- authorization is evaluated from the complete set of the user's scoped role assignments, not from the active branch alone;
- the active branch is UI context, not proof of authorization, and not necessarily the only scope a user may query (organization-level dashboards, content distributed across branches);
- application queries are explicitly scope-aware;
- EF Core global filters are a defensive default for hard boundaries only, never the sole branch authorization mechanism; any bypass is on a small audited allow-list enforced by an architecture test;
- tests cover cross-branch, cross-sub-organization, course/event scope, context switching and organization-wide views;
- PostgreSQL RLS may be evaluated later as a second layer, only if request scope can be safely set and reset under connection pooling and background jobs.

## 7. Financial model

Do not model dues and commercial sales as one undifferentiated “payment.”

Core concepts:
- `FinancialPurpose`: MembershipDues, CourseFee, EventFee, Donation, ProductSale.
- `LegalRecipient`: association, related company, or other approved entity.
- `FinancialAccount`: bank/provider settlement destination or internal ledger account.
- `DuesPlan`: recurrence and amount rules.
- `Receivable/Obligation`: amount owed by a person for a purpose.
- `PaymentAttempt`: checkout/session state.
- `PaymentTransaction`: provider-confirmed gross amount, currency, reference and status.
- `PaymentAllocation`: allocation of a transaction to one or more obligations/purposes.
- `ProviderFee`: payment processor fee.
- `Settlement`: net amount paid out by provider.
- `Refund`: linked to original transaction.

A purpose maps to a legal recipient and financial account. Multiple purposes can map to the same bank account. In that case, use one account record with separate categories/cost centers and ledger lines; do not duplicate a bank account merely to separate reporting.

If dues belong to an association and product sales belong to a related business, the checkout must identify the correct seller/recipient and use the appropriate merchant account. ComMP must not act as a payment aggregator or hold funds.

### Payment lifecycle

```text
Obligation created
  -> Payment attempt created
  -> Hosted checkout / provider redirect
  -> Provider webhook received
  -> Signature verified
  -> Idempotency checked
  -> Transaction recorded
  -> Obligation allocated/settled
  -> Reconciliation queue
```

Never mark an obligation paid solely because the browser returns to a success URL. Webhook signature validation, idempotency and reconciliation are mandatory.

Payment status shown on a profile is derived from obligations and allocations, per purpose and currency, never a manually maintained person field (D-07).

Demo-1 uses `SimulatedPaymentProvider` behind the same provider interface (D-09): visibly labelled DEMO ONLY, impossible to configure as a production provider, using the same lifecycle and idempotency code as real adapters. Tests cover success, failure, cancellation, duplicate webhook, invalid signature, replay, partial allocation and refund. Simulator tests are not proof of a real PayTR/Stripe integration.

### Provider strategy

- Türkiye: implement a provider interface; obtain written offers from PayTR and iyzico. PayTR currently advertises 7-day settlement rates starting at 2.19%, negotiated by business profile and volume. iyzico help center lists 4.29% + 0.25 TL for corporate merchants. These are not apples-to-apples until settlement, card mix, refunds, chargebacks, installment costs and VAT/BSMV terms are confirmed.
- Germany: Stripe is a candidate if the German organization/entity can onboard. Stripe's global availability list includes Germany but not Türkiye. A Stripe account in another country requires the relevant local entity, tax ID, address, phone and bank account prerequisites.
- Never assume that a Turkish association can use a German Stripe account just because it serves German customers.
- The organization owns the provider account and keys. ComMP stores encrypted credentials per deployment.
- Payment provider fees are passed through to the organization; ComMP does not add a platform fee in the pilot.

## 8. Content and channel adapter model

### Canonical content

One content item is the source of truth:
- title/body;
- media references;
- language;
- category/tags;
- author/editor;
- publishing unit (AF or GEA); branding resolves from it (D-17);
- source/credit and rights provenance: creator/source, licence or permission basis, allowed channels/territories, review/expiry date, evidence/consent reference (D-26);
- CTA and target URL;
- publication window;
- approval state.

A channel variant may override:
- caption and hashtag set;
- image/video crop/aspect ratio;
- title/description;
- visibility/schedule;
- link handling.

### Channel adapter interface

Each adapter declares capabilities:
- can publish media;
- supported media types;
- supported aspect ratios/durations;
- supports scheduling;
- supports draft creation;
- supports editing/deleting;
- account type prerequisites;
- token/permission health.

Do not pretend every channel supports the same operations.

Recommended initial channel handling:
- **ComMP feed:** native publishing.
- **Website:** native CMS/API output; this is the most reliable owned channel.
- **Facebook Page:** adapter after page/admin permissions verified.
- **Instagram:** adapter only after conversion to eligible Professional Business/Creator account and required Meta linkage/permissions. Current personal/consumer accounts are not API-publishable.
- **YouTube:** upload API can be implemented later with OAuth, quota and upload handling.
- **WhatsApp Status:** manual share/export package only; do not promise Status API publishing.
- **X/Twitter and other channels:** evaluate individually based on current API terms, cost and permission model.

### Volunteer-friendly publishing UX

1. Create canonical post once.
2. Choose channels.
3. ComMP prepares platform-specific variants.
4. For supported channels: show publish action and status.
5. For unsupported channels: provide “copy caption”, “download media”, “open channel” and “mark as published”.
6. A failed platform does not block publishing to other channels.

Direct publish should be a feature flag and pilot experiment, not the only workflow. A manual fallback is a product requirement, not a temporary hack.

## 9. Media storage and CDN

Leading candidate: Cloudflare R2 + custom media domain + Cloudflare caching/CDN.

As of 12 Dec 2026, R2 Standard includes 10 GB-month storage, 1 million Class A operations and 10 million Class B operations monthly at no charge; egress is free. Storage beyond the allowance is billed. Cloudflare announced that new pay-as-you-go subscriptions from 1 Jan 2027 will use $0.0185/GB-month for Standard storage.

Implementation rules:
- keep originals only when needed;
- generate optimized WebP/AVIF image variants and thumbnails;
- limit upload size and allowed MIME types;
- use signed upload URLs;
- verify file signatures instead of trusting MIME headers; cap file size and pixel dimensions;
- generate random server-side object keys;
- strip EXIF/location metadata from public derivatives;
- store metadata and object key in PostgreSQL, not binary files;
- use lifecycle/retention rules for temporary assets;
- keep public media separate from private member documents;
- do not use social platforms as the only copy of critical media;
- document backup/export process for media.

Do not describe R2 as unlimited free storage.

## 10. Notifications

Notifications are Demo-2 scope (D-14, D-23); nothing below is built in Demo-1.

Start with Expo Notifications / Expo Push Service for mobile push. Expo abstracts much of the FCM/APNs delivery complexity and is free to use. The server sends push messages using the user's Expo push token.

Keep a `PushProvider` interface so direct FCM/APNs can be adopted if advanced control is needed.

Notification pipeline:
- domain event (event created, reminder due, payment due);
- recipient resolution and consent/preferences;
- quiet-hours/frequency policy;
- scheduled job;
- provider delivery;
- receipt/error tracking;
- retry/dead-letter policy.

Store category preferences, per-channel opt-in, quiet hours, digest frequency and device tokens. Push is not the same as SMS/email; preserve the organizations' existing SMS/email integrations.

Remote push requires proper credentials and development/production builds. Test on physical devices; Expo Go is not the Android remote-push test target from SDK 53.

## 11. Authentication, privacy and security

- Email/SMS OTP verifies control of a contact method; it does not automatically establish consent or legal basis for every processing purpose.
- Collect the minimum profile fields.
- Keep separate records (D-24): (1) privacy-notice delivery/acknowledgement, which is evidence the notice was shown, not a legal basis; (2) purpose-specific consent where consent is the right legal basis (e.g. optional marketing, media publication); (3) communication channel/category preferences and withdrawal; (4) other legal-basis/contractual records reviewed by the organizations' advisers. Store version, language, timestamp, actor, purpose, scope and withdrawal history. Refusing optional consent never blocks membership or event registration, and no generic consent record is required to create a person.
- Do not enforce email/phone uniqueness as one-person-one-contact: families may share a contact and one person may have several (D-27).
- OTP safeguards (D-06): hash OTPs at rest; short expiry, single use; rate-limit by contact and IP; generic responses that do not reveal whether an account exists; rotating refresh tokens with reuse detection; short access-token lifetime; secure `httpOnly` `SameSite` refresh cookie with CSRF protection; no tokens in localStorage; `expo-secure-store` on mobile; the development OTP provider cannot be enabled outside Development.
- Separate operational follow-up notes from sensitive/health data.
- Health information is not required for MVP. If a future course requires a participant's self-declared limitation, collect only the minimum necessary, make it optional where possible, restrict access and define deletion/retention.
- Do not infer health, ideology, income, personality or financial capacity using AI.
- “Payment status” is an operational fact; “financial progress/ability” as a subjective profile should not be stored.
- Obtain separate media/image consent where required; record scope, channel, validity and withdrawal.
- PR contact directory is field-level restricted.
- Encrypt secrets and provider tokens; rotate them.
- Use audit log for sensitive reads/updates, role changes, exports, payments and branch context switches.
- Use rate limits, MFA for privileged roles (a Phase 2 go-live gate), secure cookies/token storage and OWASP-aligned controls.
- Define KVKK/GDPR retention, access, correction, deletion, export and breach response with qualified legal advice before live personal data.

## 12. SMS and email

Keep provider-neutral interfaces:
- `ISmsSender`
- `IEmailSender`

Each deployment supplies its own provider credentials and templates. The MVP can include a development fake provider and a provider adapter once the organizations share API documentation. Avoid replacing existing providers without a clear operational benefit.

## 13. AI integration

AI is assistive and optional. Use a provider abstraction and feature-level controls.

First AI use cases:
- turn selected follow-up choices into a short neutral note;
- draft social copy from approved facts;
- create channel-specific variants;
- translate content;
- suggest image brief/alt text;
- summarize event feedback.

Controls:
- human review before saving/publishing;
- no autonomous eligibility, membership, financial or health decisions;
- avoid sending identifiable or sensitive data to third-party models;
- log model/provider and prompt template version where appropriate;
- support deterministic templates when AI is disabled or unavailable.

## 14. Observability and operations

Minimum:
- structured logs with correlation IDs;
- health/readiness endpoints;
- background job monitoring (from the first durable scheduled job; no job scheduler in Phase 0/Demo-1, D-10);
- payment webhook failure dashboard;
- integration token-expiry warnings;
- audit log;
- database backup and restore test;
- media storage usage monitoring;
- uptime/error monitoring;
- release version and environment metadata.

## 15. Environments and deployment

Each product has its own:
- development;
- staging/demo;
- production.

Each hosted environment of a product runs on that product's own infrastructure: AF and Budox never share a host, PostgreSQL server, bucket, secret store or backup target (O-1). Schema migrations run with a migration/owner role; the application runs with a runtime role that owns no schemas, cannot create databases and can connect only to its own database; `PUBLIC CONNECT` is revoked.

Suggested product config:
- `ProductId=ComMP.AF` / `ComMP.Budox`;
- app identifiers and display name;
- theme/assets;
- enabled modules/features;
- provider credential references;
- database connection;
- storage bucket;
- push credentials;
- allowed origins/domains.

Never compile secrets into the mobile app. Mobile app receives only public API configuration; secrets stay server-side.

## 16. Architecture decision records (ADRs)

### ADR-001 — Separate product deployments
**Decision:** AF and Budox share only the codebase. Infrastructure, servers, PostgreSQL servers, databases, configuration and credentials are separate per product in every hosted environment (owner decision O-1, 12 Dec 2026).  
**Reason:** independent organizations, legal/data boundaries (KVKK/GDPR, data region) and branding; host-level blast radius.  
**Consequence:** shared code but separate infrastructure, release configuration and operations; each product can move region/provider by configuration.

### ADR-002 — AF/GEA relationship
**Decision:** GEA is a sub-organization/program within AF deployment.  
**Reason:** shared identity and organization ecosystem, with scoped roles.  
**Consequence:** same person may hold an AF Member relationship and a GEA Volunteer relationship, with permissions only from separate role assignments (ADR-011).

### ADR-003 — Monorepo before submodules
**Decision:** one ComMP monorepo initially.  
**Reason:** core domain is evolving rapidly and is not independently released.  
**Consequence:** use product build profiles and release tags; revisit NuGet package extraction only when needed.

### ADR-004 — Modular monolith
**Decision:** .NET modular monolith.  
**Reason:** one developer/low-ops project; microservices would add deployment and observability burden without current scale need.

### ADR-005 — .NET 10 LTS
**Decision:** use .NET 10 LTS as baseline.  
**Reason:** supported through Nov 2028 as of 12 Dec 2026.

### ADR-006 — Payment recipient separation
**Decision:** purpose-to-recipient-to-account mapping; shared bank account is allowed.  
**Reason:** dues and sales may belong to different legal entities but may settle to one bank account in some cases.

### ADR-007 — Draft-first, capability-based publishing
**Decision:** canonical content + channel variants + adapter capability model + manual fallback.  
**Reason:** channel APIs differ and pilot accounts may not qualify for API publishing.

### ADR-008 — R2 media candidate
**Decision:** Cloudflare R2 is the preferred first evaluation.  
**Reason:** free allowance and no egress fee; not unlimited free.

### ADR-009 — Expo push first
**Decision:** Expo Notifications/Push Service first, abstract provider.  
**Reason:** quickest cross-platform mobile implementation with migration path to direct FCM/APNs.

### ADR-010 — AI suggestions are human-approved
**Decision:** no autonomous decisions or inferred sensitive attributes.  
**Reason:** preserve human accountability and reduce privacy/discrimination risk.

### ADR-011 — Relationship is separate from permission
**Decision:** relationships (Guest, Attendant, Member, Volunteer) and permission roles (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner) are separate records; there is no Student type (`DISCUSSION.md` D-22, owner decision O-2).  
**Reason:** being a member or volunteer must not grant system permissions; supports AF Member + GEA Volunteer and instructors who are not members.  
**Consequence:** `OrganizationMembership` and `ScopedRoleAssignment` are distinct; course participation is `CourseEnrollment`.

### ADR-012 — No job scheduler until a real scheduled job exists
**Decision:** Hangfire (or another scheduler) is introduced with the first durable scheduled/recurring job, currently Demo-2 reminders (`DISCUSSION.md` D-10, revised).  
**Reason:** avoid scheduler storage, dashboard and operational cost before there is a use case.  
**Consequence:** an outbox is used only where a side effect must reliably leave the transaction boundary.
