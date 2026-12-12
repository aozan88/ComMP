# Claude Code Handoff — ComMP

This file is the implementation contract for Claude Code. Read all documents in this folder before changing architecture or generating code. Agreed and decided items in `DISCUSSION.md` (owner sign-off 12 December 2026) override this file where they differ; `CLAUDE_CODE_BRIEF.md` is the working brief.

## 1. Mission

Implement ComMP as a maintainable modular monolith with:
- .NET 10 / ASP.NET Core;
- PostgreSQL;
- React + TypeScript for web;
- React Native + Expo for mobile;
- only the source code and domain model shared between AF and Budox; infrastructure, servers, PostgreSQL servers, databases, configuration and credentials separate per product;
- AF/GEA shared identity, with relationships (Attendant, Member, Volunteer) separate from scoped permission roles;
- payment, content and people workflows as the first critical vertical slices.

The first objective is a demonstrable AF one-branch + Budox one-location environment with synthetic data.

## 2. Non-negotiable decisions

1. Do not change the stack without explicit approval.
2. Do not introduce microservices for MVP.
3. Do not create a shared AF/Budox database, server, configuration or cross-product identity in any hosted environment. Only the codebase is shared.
4. GEA is an AF sub-organization/program, not a separate deployment/tenant in the first model.
5. One person may have different relationships and roles in AF and GEA scopes. A relationship (Guest, Attendant, Member, Volunteer) never grants permissions; permissions come only from scoped role assignments (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner). There is no Student type.
6. Every person membership has one default branch; additional branch access is separate.
7. Managers can switch to authorized branches without changing the user's default branch.
8. Finance separates purpose, legal recipient and financial account. Same bank account may receive multiple purposes.
9. Payment status is confirmed by verified provider webhook, not browser redirect.
10. Never store card data.
11. Content is canonical and channel variants are capability-based. Manual publishing fallback is mandatory.
12. Current personal Instagram accounts are not assumed API-publishable.
13. Do not claim WhatsApp Status publishing API support.
14. AI suggestions require human review and may not infer sensitive traits.
15. Mentor follow-up must be fast: selection-first, generated note, confirm/edit.
16. Use synthetic demo data until privacy/legal onboarding is approved.
17. Keep secrets out of Git and mobile bundles.

## 3. Before coding

1. Inspect the existing repository and preserve useful work.
2. Report current files, branch and existing implementation.
3. Propose a short implementation plan for the next vertical slice.
4. Identify any conflict with these documents before making architectural changes.
5. Do not generate the entire application in one pass.

## 4. Recommended implementation sequence

### Slice A — Runnable skeleton
- solution, API, React admin, Expo shell;
- PostgreSQL Docker Compose;
- health endpoint;
- EF Core migration;
- configuration for AF and Budox;
- CI build/test.

### Slice B — Organization/access
- organization/branch/sub-organization;
- person and user account;
- relationships (organization memberships) and scoped permission-role assignments as separate records;
- permission catalog;
- default branch and context switch;
- seed AF/GEA and Budox;
- authorization tests.

### Slice C — People
- profile card;
- search/list;
- quick follow-up selections;
- deterministic note composition;
- restricted notes/audit.

### Slice D — Events/courses
- event visibility and registration;
- course enrolment;
- basic attendance (Demo-2).

### Slice E — Finance
- dues plan/obligation;
- financial purpose/recipient/account mapping;
- manual payments;
- `SimulatedPaymentProvider` (DEMO ONLY) and verified webhook; real provider sandbox when credentials exist.

### Slice F — Content
- canonical content and media;
- daily quote/person template;
- app feed/public website;
- channel-ready manual package.

### Slice G — Notifications and role-aware UI (Demo-2)
- categories/preferences/quiet hours;
- Expo push;
- role-aware screens;
- demo polish.

## 5. Coding standards

- Use nullable reference types.
- Use async APIs and cancellation tokens for I/O.
- Keep controllers/endpoints thin.
- Put business rules in domain/application layers.
- Avoid generic repository abstractions that hide EF Core without benefit.
- Use DTOs/contracts; do not expose EF entities directly.
- Validate input at boundaries.
- Use UTC in persistence; render local organization timezone in UI.
- Use decimal for money; always store currency code.
- Use immutable identifiers and explicit status transitions.
- Add migrations and tests with each domain change.
- Add authorization tests for both allowed and denied cases.
- Use idempotency keys for webhooks and payment commands.
- Log correlation IDs; never log OTPs, secrets, full payment details or sensitive notes.
- Use feature flags for experimental integrations.
- Avoid premature abstraction; create interfaces at external provider boundaries.

## 6. Suggested domain naming

Prefer:
- `Organization`
- `Branch`
- `SubOrganization`
- `Person`
- `UserAccount`
- `OrganizationMembership` (relationship: Attendant / Member / Volunteer, with lifecycle state)
- `ScopedRoleAssignment` (permission role with scope and validity)
- `BranchAccess`
- `DefaultBranchId`
- `Event`
- `EventRegistration`
- `Course`
- `CourseEnrollment`
- `DuesPlan`
- `Receivable`
- `PaymentAttempt`
- `PaymentTransaction`
- `PaymentAllocation`
- `FinancialPurpose`
- `LegalRecipient`
- `FinancialAccount`
- `ContentItem` (with `PublishingUnitId`)
- `ContentVariant`
- `ChannelConnection`
- `PrivacyNoticeAcknowledgement`
- `ConsentRecord`
- `NotificationPreference` (Demo-2)
- `FollowUpSignal`
- `FollowUpNote`
- `AuditEvent`

Avoid ambiguous `Customer` for association members; use `Person` with its relationship (`Attendant`, `Member`, `Volunteer`). Do not introduce a `Student` type: course participation is `CourseEnrollment`.

## 7. Definition of done for a vertical slice

A slice is complete only when:
- domain/application implementation exists;
- database migration exists;
- API contract is documented;
- UI can exercise the use case;
- validation and authorization are implemented;
- happy-path and failure-path tests exist;
- logs/audit are present where needed;
- seed/demo data is updated;
- docs are updated;
- the application still starts from a clean clone.

## 8. Questions to confirm before real data

For Demo-1 these are answered with replaceable demo assumptions (`DISCUSSION.md` D-15); do not stop for them. They must be confirmed with the organizations before Phase 2 (real data):
- Which AF branch is the pilot branch?
- Which legal entity receives AF dues?
- Does AF have a separate related business for product sales?
- Which merchant provider is already available to AF/Budox?
- Which provider sandbox credentials can be used?
- What are the exact existing SMS/email provider APIs?
- Which CMS/platform powers each website?
- Can Instagram profiles be converted to eligible Professional accounts?
- Which person fields are mandatory for each organization?
- Who may view private mentor notes and PR contacts?
- Which timezone and languages are enabled per product?

## 9. Current external constraints to keep visible

- .NET 10 LTS support through November 2028.
- Stripe supports Germany but not Türkiye as a direct account country; cross-border account opening requires a qualifying local entity and bank/tax/address prerequisites.
- PayTR and iyzico pricing is negotiated/merchant-dependent; compare written offers, not marketing headline alone.
- Instagram publishing requires eligible Professional accounts and linked Meta assets/permissions.
- YouTube upload is supported through YouTube Data API with OAuth/quota considerations.
- WhatsApp Business messaging and WhatsApp Status are not the same thing.
- Cloudflare R2 has a limited free tier; egress is free but storage/operations beyond allowance are billed.
- Expo push uses FCM/APNs behind the scenes and requires real development/production credentials.

## 10. Required first response from Claude Code

Before implementation, produce:
1. repository inspection summary;
2. proposed folder/solution structure;
3. milestone 0 task list;
4. list of assumptions and blocking questions;
5. confirmation that the architecture decisions above are understood.

Then implement only Milestone 0. The review this section asks for is done (`DISCUSSION.md`, `CLAUDE_CODE_BRIEF.md`). After Milestone 0, stop at the gate; Phase 1 starts only when the owner authorizes it (D-28).
