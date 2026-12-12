# Claude Code Handoff — ComMP

This file is the implementation contract for Claude Code. Read all documents in this folder before changing architecture or generating code.

## 1. Mission

Implement ComMP as a maintainable modular monolith with:
- .NET 10 / ASP.NET Core;
- PostgreSQL;
- React + TypeScript for web;
- React Native + Expo for mobile;
- separate AF and Budox deployments/databases;
- shared source code and domain model;
- AF/GEA shared identity with scoped roles;
- payment, content and people workflows as the first critical vertical slices.

The first objective is a demonstrable AF one-branch + Budox one-location environment with synthetic data.

## 2. Non-negotiable decisions

1. Do not change the stack without explicit approval.
2. Do not introduce microservices for MVP.
3. Do not create a shared AF/Budox production database or cross-product identity.
4. GEA is an AF sub-organization/program, not a separate deployment/tenant in the first model.
5. One person may have different roles in AF and GEA scopes.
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
- user/person;
- role assignments and permissions;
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
- basic attendance.

### Slice E — Finance
- dues plan/obligation;
- financial purpose/recipient/account mapping;
- manual payments;
- sandbox provider and verified webhook.

### Slice F — Content
- canonical content and media;
- daily quote/person template;
- app feed/public website;
- channel-ready manual package.

### Slice G — Notifications and role-aware UI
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
- `OrganizationMembership`
- `ScopedRoleAssignment`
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
- `ContentItem`
- `ContentVariant`
- `ChannelConnection`
- `NotificationPreference`
- `FollowUpSignal`
- `FollowUpNote`
- `AuditEvent`

Avoid ambiguous `Customer` for association members; use `Person`, `Member`, `Student` or `Attendant` according to domain context.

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

## 8. Questions to raise rather than assume

Stop and ask before implementing:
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

Then implement only Milestone 0.
