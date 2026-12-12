# ComMP — Master Plan

**Document role:** Product lifecycle plan and long-term scope  
**Baseline date:** 12 December 2026  
**Delivery philosophy:** Prove the critical workflow, stabilize the foundation, then expand based on pilot usage.

## 1. Strategic intent

ComMP is a long-term personal product project, not a short-term growth or monetization exercise. The first two pilots (Aktiffelsefe and Budox) are not expected to pay subscription fees; the goal is to demonstrate real value and cover only unavoidable store/hosting/provider costs where practical.

Long-term viability is based on:
- useful shared domain core;
- separate branded deployments on separate infrastructure (only the codebase is shared);
- low operational burden;
- optional paid support/customization for future adopters;
- realistic expectation that the market is niche and not every organization is a fit.

Do not optimize the architecture for hypothetical hundreds of thousands of users. Optimize for maintainability, data safety, low cost and ease of use by volunteers.

## 2. Product pillars

1. **People & Relationships:** participant journey, relationship lifecycle (Attendant/Member/Volunteer) kept separate from permission roles, course enrolment, quick mentor follow-up, scope.
2. **Activities & Learning:** public/private/referral events, courses, attendance, development stages.
3. **Finance & Contributions:** dues, fees, donations, payment collection, reconciliation and recipient/account mapping.
4. **Content & Reach:** canonical content, website, social adapters, newsletter, daily editorial standards.
5. **Organization Operations:** branches, teams, tasks, volunteers, suppliers, inventory and PR directory.
6. **Engagement & Wellness:** opt-in daily content, movement, concentration, meditation and small challenges.
7. **Platform Foundation:** privacy, audit, notifications, integrations, observability, deployment and data portability.

## 3. Lifecycle phases

### Phase 0 — Definition and repository foundation
**Goal:** lock the domain vocabulary and establish a clean implementation baseline.

Deliverables:
- PRD, MVP scope, architecture, master plan and roadmap;
- repo structure and solution skeleton;
- coding conventions and environment setup;
- first database migration;
- product configuration model for AF/Budox;
- seed data approach;
- CI build/test pipeline.

Exit criteria:
- clean clone builds;
- migrations run against local PostgreSQL;
- AF and Budox configs produce separate application profiles;
- no product-specific business rules are hard-coded into shared core.

### Phase 1 — Core demo (Demo-1)
**Goal:** show the three critical value propositions. Scope as agreed in `DISCUSSION.md` D-14; Phase 1 starts only when the owner authorizes it after the Phase 0 report (D-28).

Scope:
- authentication, relationships and scoped permission roles as separate records (D-22);
- organization/branch/sub-organization;
- people/profile card;
- quick follow-up choices + generated note;
- events and registration;
- dues plan/obligation;
- manual payment;
- one online payment path through the DEMO ONLY simulator (D-09);
- canonical content + app/web publishing;
- channel-ready manual package;
- web admin screens; Android member screens.

Not in Phase 1 (Demo-2, D-23): notification preferences, push and reminders, attendance, role-aware polish for all personas.

Demo environments:
- AF: one branch + GEA sub-organization + synthetic people.
- Budox: one location + courses + synthetic adult course participants.

Exit criteria:
- Demo-1 part of the acceptance checklist in `MVP_SCOPE.md` passes;
- payment webhook is idempotent;
- cross-branch authorization tests pass;
- content can be shown in app and public website;
- both products can be demonstrated without real personal data.

### Phase 2 — Pilot beta and operational hardening
**Goal:** move from demo to controlled real use.

Scope:
- confirm legal entities and merchant-of-record per payment type;
- provider onboarding and live payment test;
- SMS/email adapters to existing organization services;
- production push credentials;
- consent and privacy screens;
- data import templates and controlled migration;
- backup/restore and monitoring;
- branch administration and manager context switch;
- QR attendance;
- basic finance reconciliation and exports;
- public website CMS integration;
- editor approval workflow;
- incident and support runbook.

Exit criteria:
- each organization approves its workflows;
- privacy notice/consent and media permissions reviewed;
- live payment settlement and refund tested;
- real-data import signed off by organization;
- support owner and recovery process identified;
- `DISCUSSION.md` Phase 2 gates closed: each organization has (or agrees to open) its own Apple/Google developer accounts, otherwise fall back to one picker app with separate backends (D-03); OTP safeguards and MFA for privileged roles (D-06); demo assumptions confirmed (D-15); statutory receipt rule from the accountant (D-18); guardian model before child records (D-19); KVKK/GDPR hosting and transfer review per product (D-25); import/merge plan (D-27).

### Phase 3 — Content distribution and growth automation
**Goal:** reduce editor workload without promising unsupported automation.

Scope:
- Meta Professional account integration where eligible;
- Facebook Page publishing;
- Instagram publishing adapter;
- YouTube upload adapter if requested;
- content calendar and reusable templates;
- AI copy/translation/format suggestions;
- website CMS connector;
- newsletter integration;
- publishing status/error monitoring;
- multi-branch content distribution with optional local override.

Exit criteria:
- at least one real eligible channel successfully publishes;
- manual fallback remains usable;
- editors can publish one content item with less duplicated effort than current workflow.

### Phase 4 — Organization operations
**Goal:** extend beyond members/events/dues.

Scope:
- inventory and basic order management;
- suppliers and purchase orders;
- volunteer tasks and hours;
- mentor matching;
- family grouping;
- polls and feedback;
- document vault;
- emergency broadcast;
- public directory/discovery (only if organizations request it).

Exit criteria:
- modules are enabled only where useful;
- organization admins can configure without code changes.

### Phase 5 — Engagement, wellness and gamification
**Goal:** add optional engagement features that support, not distract from, the core platform.

Scope:
- Mind: concentration, breathing, meditation routines;
- Move: movement/Tai Chi/poomsae learning modules;
- Challenge: daily discipline, habit and puzzle challenges;
- badges and milestones;
- opt-in wellness notifications;
- organization-defined content packs.

Safety:
- no diagnosis or claims of measuring mental health;
- no coercive streak mechanics;
- all wellness content opt-in and configurable;
- age-appropriate controls if minors are supported.

### Phase 6 — Reuse and external adoption
**Goal:** make it practical for another organization to deploy.

Scope:
- deployment templates;
- self-service configuration wizard;
- localization;
- documented extension points;
- versioned release process;
- optional private NuGet packages if shared core becomes independently consumed;
- fork/upstream contribution policy;
- paid support/hosting options only if demand exists.

## 4. Module lifecycle and dependency order

Core dependencies:

```text
Identity & Access
   -> Organization & Scope
      -> People
         -> Events / Courses
         -> Finance
         -> Content
         -> Notifications
            -> Integrations
               -> Inventory / PR / Wellness / Gamification
```

Cross-cutting capabilities introduced early:
- audit;
- authorization;
- localization;
- configuration;
- file/media metadata;
- background jobs;
- data export;
- observability.

## 5. Product configuration model

Each deployment configures:
- product identity and branding;
- enabled modules;
- role templates and permission defaults;
- organization structure;
- financial purposes and recipient mappings;
- payment providers and merchant accounts;
- content categories and templates;
- notification categories and schedules;
- SMS/email providers;
- media retention and storage;
- languages and time zone;
- website domains and social channels.

Configuration must be validated and versioned. Avoid customer-specific source branches for ordinary settings.

## 6. Pilot-specific validation plan

### Aktiffelsefe / GEA
Validate:
- public seminar registration;
- conversion from Attendant to Member relationship;
- private and referral event eligibility;
- GEA sub-organization role distinction;
- dues paid to association;
- optional sales mapped to related business if one exists;
- multi-branch visibility and central content distribution;
- mentor follow-up with minimal data entry.

### Budox
Validate:
- trial training to course enrolment;
- course enrolment and course fee;
- recurring dues/payment tracking;
- instructor attendance;
- camp eligibility;
- Fight Night public event registration;
- product stock/order tracking;
- business merchant account and sales reconciliation.

## 7. Sustainability and cost principles

- Keep pilot hosting small and separately measurable per deployment; each product has its own infrastructure and bill.
- Prefer free tiers for low-volume workloads, but never design as if free tiers are guaranteed forever.
- Media storage is quota-controlled; compress and retain only what is needed.
- Avoid paid third-party AI for every daily post; use templates and human editing for routine content.
- Payment fees remain provider costs; compare written merchant offers.
- Store fees and Apple Developer account costs are organization/product distribution costs, not hidden in the platform.
- No user-based charge in the pilot.
- If future adoption happens, price by deployment/organization and optional modules/storage/support rather than every member.

## 8. Risks and mitigations

| Risk | Mitigation |
|---|---|
| Scope creep | MVP acceptance checklist and phase gates |
| API fragility | Capability adapters, retries, manual fallback, provider health |
| Personal social profiles cannot publish | Convert eligible accounts or use manual publishing |
| Volunteer adoption is low | Very short flows, no duplicate data entry, keep WhatsApp |
| Sensitive data exposure | Data minimization, scoped access, audit, retention |
| Financial recipient ambiguity | Confirm legal recipient before live payments |
| Low revenue | Treat as long-term project; no assumption of commercial break-even |
| Separate app maintenance | Shared monorepo and automated product builds |
| Submodule overhead | Defer until independent version lifecycle exists |
| Free storage limits | Quotas, optimization, retention and cost alerts |
| AI inaccuracies | Human review and deterministic fallback |
| Branch permission mistakes | Server-side policies and negative authorization tests |
| Provider changes | Versioned adapters and contract tests |

## 9. Governance and change control

- PRD is the product requirement baseline.
- Architecture decisions are recorded as ADRs in `ARCHITECTURE.md`.
- MVP scope changes require explicit acceptance impact review.
- Claude Code should not silently change stack, data boundaries, role model or payment lifecycle.
- Each phase ends with a demo and acceptance checklist.
- Real data and live payment activation require organization sign-off.
- The Claude feasibility study and the ChatGPT review are reconciled in `DISCUSSION.md`; the owner signed off the Demo-1 decisions on 12 December 2026.
