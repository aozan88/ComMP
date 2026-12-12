# ComMP — Community Management Platform

> A modular operating system for organizations that manage people, learning, activities, contributions and communications — without losing the human relationships and volunteer culture that make them work.

**Documentation baseline:** 12 December 2026  
**Status:** Pre-implementation baseline; Demo-1 decisions signed off by the owner on 12 December 2026 (`DISCUSSION.md`)  
**Repository:** https://github.com/aozan88/ComMP

## What ComMP is

ComMP is a configurable organization-management platform for associations, clubs, training centers and community-led organizations. It combines:

- people, membership and relationship follow-up;
- public, private and referral-based events;
- courses, attendance and development journeys;
- membership dues, payments and basic financial tracking;
- a central content workspace with website and social-channel distribution;
- configurable notifications;
- lightweight inventory, orders and supplier tracking;
- organization-level public relations/contact directory.

It is not intended to replace WhatsApp, Instagram or the human contact between a mentor, instructor and participant. It should make those relationships easier to maintain and prevent operational information from being lost.

## Initial pilot products

| Product | Deployment | Initial demo data |
|---|---|---|
| ComMP-AF | Separate app, infrastructure, backend deployment and database | One Aktiffelsefe branch; GEA represented as a sub-organization/program sharing the same person identity |
| ComMP-Budox | Separate app, infrastructure, backend deployment and database | One Budox location; sample courses, course enrolments, dues and events |

The products share only the codebase and domain model. Infrastructure, servers, PostgreSQL servers, databases, configuration and credentials are separate per product, in every hosted environment.

## Technology decisions

- Backend: **.NET 10 LTS / ASP.NET Core**
- Database: **PostgreSQL**
- Web admin/public web: **React + TypeScript**
- Mobile: **React Native + Expo**
- Media: S3-compatible object storage; Cloudflare R2 is the leading low-cost candidate
- Push: Expo Notifications initially, with provider abstraction for direct FCM/APNs later
- SMS/email: each organization keeps its existing providers
- Architecture: modular monolith, clean domain/application boundaries, separate deployments
- Repository: one ComMP monorepo initially; avoid Git submodules until there is a proven independent release need

.NET 10 is the recommended LTS baseline as of this document date; Microsoft lists support through November 2028. See [official support policy](https://dotnet.microsoft.com/en-us/platform/support/policy).

## Read the documents in order

1. `PRD.md` — product goals, users, journeys, functional requirements and acceptance criteria.
2. `MVP_SCOPE.md` — exactly what the first demonstrable release includes and excludes.
3. `ARCHITECTURE.md` — domain boundaries, tenancy, branch access, payment ledger, integrations and deployment model.
4. `MASTER_PLAN.md` — full lifecycle and phased product plan.
5. `ROADMAP.md` — implementation sequence and demo milestones.
6. `CLAUDE_HANDOFF.md` — implementation instructions and decisions for Claude Code.
7. `DISCUSSION.md` — review log and agreed decisions; these override the documents above where they differ.
8. `CLAUDE_CODE_BRIEF.md` — the current implementation brief.

## Guiding principles

1. Human connection before automation.
2. Configuration before customer-specific code.
3. One person can hold different relationships (Guest, Attendant, Member, Volunteer) and different permission roles in different organizational scopes. A relationship never grants permissions.
4. A person has one default branch, but authorized staff can work across branches.
5. Membership dues and commercial sales are distinct financial purposes and may settle into different accounts.
6. The organization remains the owner/controller of its data and credentials.
7. Social publishing is capability-based and has a manual fallback; no unsupported channel is promised.
8. AI drafts suggestions; a human confirms them.
9. Keep sensitive data out unless it is strictly necessary.
10. Demo with synthetic data. Do not import real member data before privacy, security and consent workflows are ready.

## Current known external constraints

- Instagram publishing APIs do not support consumer/personal accounts. Professional Business/Creator accounts and the required Meta account/Page linkage are prerequisites. The pilot organizations' current personal profiles therefore cannot be assumed publishable through API.
- WhatsApp Status is not treated as an available publishing API target. WhatsApp Business messaging is a separate capability and should not be confused with Status publishing.
- Stripe is not available for a business established in Türkiye. Stripe can be considered for a German legal entity with the required local business/bank/tax prerequisites.
- PayTR publishes rates starting at 2.19% with 7-day settlement, subject to a tailored offer. iyzico publicly lists 4.29% + 0.25 TL for corporate merchants in its help center. Final comparison must use written offers and total settlement terms.
- Cloudflare R2 has a 10 GB-month free Standard storage allowance and no egress charge. It is not unlimited free storage; usage above allowance is billed.
- Expo Push Service is free to use, but push requires platform credentials and a development/production build; Expo Go is not sufficient for remote push testing on Android from SDK 53 onward.

## Source and validation note

The Claude feasibility study is in this folder (Turkish) and has been reconciled in `DISCUSSION.md`, together with ChatGPT's independent review. The owner signed off the Demo-1 decisions on 12 December 2026, and the documents in this folder were updated to match.
