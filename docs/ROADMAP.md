# ComMP — Implementation Roadmap

This roadmap is ordered by dependency and demo value, not by calendar promises. One developer using Claude Code should work in vertical slices and keep the app runnable at all times.

Mapping to the agreed demos (`DISCUSSION.md` D-14, D-23): **Demo-1** = Milestones 0–5 without attendance; **Demo-2** = attendance, Milestones 6–7. Claude Code stops at every phase gate; Phase 1 (Milestones 1–5) starts only after the owner explicitly authorizes it following the Milestone 0 report (D-28).

## Milestone 0 — Repository and developer experience

**Outcome:** clean repo builds locally.

- [x] Confirm repository layout and branch strategy.
- [x] Add `.editorconfig`, `.gitignore`, formatting/linting and solution files.
- [x] Add .NET 10 solution and API host.
- [x] Add React admin shell and Expo mobile shell.
- [x] Add PostgreSQL via local Docker Compose: one instance per product, separate runtime and migration roles (O-1).
- [x] Add environment variable templates (`.env.example`, no secrets).
- [x] Add health endpoint and structured logging.
- [x] Add CI build/test workflow.
- [x] Add architecture decision record template (`docs/adr/0000-template.md`).
- [x] Document local run commands.

**Gate:** clean clone → start dependencies → run migrations → API health check → web/mobile shells load.

## Milestone 1 — Organization and access foundation

- [x] Organization, branch, sub-organization entities.
- [x] Person and user-account distinction (a person may exist without a login).
- [x] Relationships (Attendant, Member, Volunteer, with lifecycle state) and scoped permission-role assignments (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner) as separate records; no Student type (D-22).
- [x] Permission catalog and policy authorization.
- [x] Default branch and additional branch access.
- [x] Authorized branch context switch.
- [x] Audit events for role/scope changes.
- [x] Seed AF + GEA and Budox sample configurations.
- [x] Unit/integration tests for cross-scope denial, context switching and organization-wide views (D-13).

**Gate:** AF Member + GEA Volunteer works on one person and is denied content editing without an Editor role; Budox runs on its own infrastructure and database.

## Milestone 2 — People and profile card

- [x] Person list/search/filter.
- [x] Person profile card.
- [x] Minimum contact records; privacy-notice acknowledgement and purpose-specific consent as separate records (D-24). Preference UI is Milestone 6.
- [x] Read-only payment status derived from Finance, permission-gated (D-07).
- [x] Follow-up selection model.
- [x] Deterministic note composer.
- [x] AI provider interface (no provider required initially).
- [x] Note confirmation/edit/save.
- [x] Private-note permissions and audit.

**Gate:** instructor/mentor can record a follow-up in under 30 seconds in usability test.

## Milestone 3 — Events and courses

- [x] Event types and visibility.
- [x] Registration modes and eligibility. *(Course-level eligibility, EVT-03/COURSE-05, is P1.)*
- [x] Request/approval flow.
- [x] Capacity and waitlist.
- [x] Member event list/detail.
- [x] Course and instructor assignment.
- [x] Course enrolment (separate from organization membership).
- [ ] Basic manual attendance *(Demo-2)*.
- [x] Event and course seed scenarios.

**Gate:** AF seminar request → approval, referral dinner invite and Budox course enrolment can be demonstrated (Fight Night ticketing is Demo-2).

## Milestone 4 — Finance and payments

- [x] Financial purpose, recipient and account mapping.
- [x] Dues plans and obligations.
- [x] Manual cash/POS/bank transfer records.
- [x] Provider interface and `SimulatedPaymentProvider`, labelled DEMO ONLY (D-09); real sandbox once merchant credentials exist.
- [x] Hosted checkout initiation.
- [x] Webhook signature verification.
- [x] Idempotent transaction processing.
- [x] Payment allocation and receipt status. *(Receipt documents are P1; status is derived from allocations.)*
- [x] Refund and failed payment states.
- [x] Basic finance dashboard and export.

**Gate:** simulated payment updates one dues obligation once; duplicate webhook does not duplicate receipt.

## Milestone 5 — Content and public experience

- [x] Public/Guest home.
- [x] Canonical content entity with publishing unit (AF/GEA branding, D-17).
- [x] Media upload and storage adapter with upload security and provenance fields (D-11, D-26). *(Local disk adapter; S3/R2 adapter with staging.)*
- [x] Daily quote/person template with image, quote, context and attribution.
- [x] Content editor and preview.
- [x] In-app feed.
- [x] Public website output/API.
- [x] Channel variant model.
- [x] Copy/download manual publishing package.
- [x] Publishing history and status.

**Gate:** one content item appears in app and public web; editor can prepare Instagram/Facebook assets without rewriting from scratch.

## Milestone 6 — Notifications *(Demo-2)*

The first durable scheduled jobs arrive here, so the job scheduler (Hangfire) is introduced in this milestone, not earlier (D-10).


- [ ] Notification category catalog.
- [ ] User preferences and quiet hours.
- [ ] Expo token registration.
- [ ] Expo push sender.
- [ ] Event reminder job.
- [ ] Payment reminder job.
- [ ] In-app notification center.
- [ ] Existing SMS/email adapter contracts.
- [ ] Delivery log and retry policy.

**Gate:** a member receives only opted-in categories and event reminders at configured times.

## Milestone 7 — Role-aware UI and demo polish *(Demo-2)*

- [ ] Guest screens.
- [ ] Attendant screens.
- [ ] Member screens.
- [ ] Volunteer/instructor screens.
- [ ] Editor screens.
- [ ] Event manager screens.
- [ ] Finance screens.
- [ ] PR/leadership directory (restricted).
- [ ] Branch admin screens.
- [ ] Organization admin screens.
- [ ] Sysadmin integration health screen.
- [ ] Mobile responsive/admin web polish.
- [ ] Seed/demo reset command.
- [ ] Demo script and acceptance run.

**Gate:** 10–12 minute demo completed without manual database edits.

## Milestone 8 — Beta hardening

- [ ] SMS/email integration with existing providers.
- [ ] Payment provider production onboarding and legal recipient review.
- [ ] Privacy notice and consent workflow review.
- [ ] Media rights/consent records.
- [ ] Backup/restore drill.
- [ ] Monitoring/alerting.
- [ ] Security review and dependency scan.
- [ ] Data import/export.
- [ ] Real-data migration rehearsal.
- [ ] Support and incident runbook.
- [ ] Phase 2 gates from `DISCUSSION.md`: store developer accounts (D-03), OTP safeguards and MFA for privileged roles (D-06), confirm demo assumptions with the organizations (D-15), statutory receipts (D-18), guardian model before child records (D-19), legal review of consent/notice wording (D-24), KVKK/GDPR region and transfer review (D-25), import/merge plan (D-27).

## Milestone 9 — Social channel adapters

- [ ] Confirm each account type and ownership.
- [ ] Meta developer app and permissions.
- [ ] Facebook Page publishing adapter.
- [ ] Instagram Professional account eligibility check.
- [ ] OAuth/token refresh and expiry alert.
- [ ] Per-channel media constraints.
- [ ] Direct publish experiment behind feature flag.
- [ ] Manual fallback and failure recovery tests.
- [ ] YouTube upload adapter only if requested.
- [ ] WhatsApp Status remains manual export/share unless an official supported API becomes available.

## Milestone 10 — Operations and ecosystem modules

- [ ] QR attendance.
- [ ] Volunteer tasks and hours.
- [ ] Family grouping.
- [ ] Feedback/polls.
- [ ] Document vault.
- [ ] Inventory and basic orders.
- [ ] Supplier list and purchase order.
- [ ] Mentor matching.
- [ ] Emergency broadcast.
- [ ] Finance reports and accounting exports.

## Milestone 11 — Wellness and adoption

- [ ] Mind content pack.
- [ ] Move content pack.
- [ ] Challenge/discipline pack.
- [ ] Optional badges/milestones.
- [ ] Organization feature toggles.
- [ ] Content rights and age controls.
- [ ] Usage metrics and pilot feedback.

## Priority rule

If time becomes constrained, preserve this order:

1. people + role/scope integrity;
2. dues + reliable payment status;
3. events/courses;
4. content + public website + manual channel package;
5. notifications;
6. social API automation;
7. wellness/gamification.

Do not delay the demo for social API approval or advanced AI. Those are not prerequisites for proving the core product.
