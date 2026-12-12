# ComMP — Architecture and Technical Decisions

**Baseline:** .NET 10 + React + PostgreSQL + Expo  
**Architecture style:** Modular monolith, clean boundaries, separate branded deployments.

## 1. Deployment model: shared code, isolated products

ComMP-AF and ComMP-Budox are separate products at runtime:

- separate app identity, name, icon, splash and theme;
- separate backend deployment;
- separate PostgreSQL database;
- separate object-storage bucket/prefix and credentials;
- separate push credentials and app registrations;
- separate OAuth/social provider credentials;
- separate payment merchant accounts;
- separate SMS/email provider configuration;
- no cross-product identity federation or shared user data.

They share the same source code and domain model. This is not a shared multi-tenant SaaS database.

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

The exact physical layout can change, but module boundaries and deployment separation must remain explicit.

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
| IdentityAccess | Users, authentication links, role assignments, permissions, sessions |
| Organization | Organization profile, branches, sub-organizations, scope tree, settings |
| People | Person profile, membership relationship, contact preferences, relationship follow-ups |
| Events | Event definition, visibility, invitations, registrations, waitlists, attendance |
| Courses | Course/program, instructor assignment, enrolment, attendance, milestones |
| Finance | Dues plans, obligations, payment attempts, transactions, allocations, financial accounts, refunds |
| Content | Canonical content, media metadata, editorial calendar, approvals, channel variants |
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

Person identity belongs to the application deployment's organization ecosystem. Roles and relationships are scoped:

```text
Person
 ├── OrganizationMembership (Aktiffelsefe: Member)
 ├── ScopedRoleAssignment (GEA: Volunteer)
 ├── BranchMembership (Branch A: default)
 └── AdditionalBranchAccess (Branch B: authorized)
```

GEA is modeled as a sub-organization/program inside the AF deployment, not as a separate tenant. A person can have different roles at AF and GEA.

Budox is isolated in another deployment/database. Do not create a shared global person table.

### Default branch and context switching

- Each active person membership has one default branch.
- Additional branch access is granted separately.
- The user's normal experience opens in their default branch.
- A manager may switch to another authorized branch from a visible context selector.
- Context switching changes the active operational scope, not the user's default branch.
- Changes made while acting in another branch include active scope in audit records.
- A user cannot grant themselves additional branch access.

## 6. RBAC and policy authorization

Use role assignments + permissions + scope, not a hard-coded role hierarchy.

Example:
- User A: Member at organization scope.
- User A: Volunteer at GEA sub-organization scope.
- User A: Event Editor for one event.
- User B: Branch Admin for Branch 1 and Member in Branch 2.

Authorization should be expressed through policy checks such as:
- `People.Read` at branch scope;
- `People.Update` at organization scope;
- `Finance.Reconcile` at designated financial-account scope;
- `Content.Publish` for assigned channels;
- `Event.Manage` for selected events.

Never rely on hiding a UI button as the security boundary. Enforce permissions in application/API layer and test negative access cases.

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
- source/credit/rights metadata;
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
- store metadata and object key in PostgreSQL, not binary files;
- use lifecycle/retention rules for temporary assets;
- keep public media separate from private member documents;
- do not use social platforms as the only copy of critical media;
- document backup/export process for media.

Do not describe R2 as unlimited free storage.

## 10. Notifications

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
- Store explicit consent records with purpose, policy version, timestamp and withdrawal.
- Separate operational follow-up notes from sensitive/health data.
- Health information is not required for MVP. If a future course requires a participant's self-declared limitation, collect only the minimum necessary, make it optional where possible, restrict access and define deletion/retention.
- Do not infer health, ideology, income, personality or financial capacity using AI.
- “Payment status” is an operational fact; “financial progress/ability” as a subjective profile should not be stored.
- Obtain separate media/image consent where required; record scope, channel, validity and withdrawal.
- PR contact directory is field-level restricted.
- Encrypt secrets and provider tokens; rotate them.
- Use audit log for sensitive reads/updates, role changes, exports, payments and branch context switches.
- Use rate limits, MFA for privileged roles, secure cookies/token storage and OWASP-aligned controls.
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
- background job monitoring;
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
**Decision:** AF and Budox have separate deployments and databases.  
**Reason:** independent organizations, legal/data boundaries and branding.  
**Consequence:** shared code but separate release configuration and operations.

### ADR-002 — AF/GEA relationship
**Decision:** GEA is a sub-organization/program within AF deployment.  
**Reason:** shared identity and organization ecosystem, with scoped roles.  
**Consequence:** same person may hold AF Member and GEA Volunteer roles.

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
