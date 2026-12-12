# ComMP — Implementation Roadmap

This roadmap is ordered by dependency and demo value, not by calendar promises. One developer using Claude Code should work in vertical slices and keep the app runnable at all times.

## Milestone 0 — Repository and developer experience

**Outcome:** clean repo builds locally.

- [ ] Confirm repository layout and branch strategy.
- [ ] Add `.editorconfig`, `.gitignore`, formatting/linting and solution files.
- [ ] Add .NET 10 solution and API host.
- [ ] Add React admin shell and Expo mobile shell.
- [ ] Add PostgreSQL via local Docker Compose.
- [ ] Add environment variable templates (`.env.example`, no secrets).
- [ ] Add health endpoint and structured logging.
- [ ] Add CI build/test workflow.
- [ ] Add architecture decision record template.
- [ ] Document local run commands.

**Gate:** clean clone → start dependencies → run migrations → API health check → web/mobile shells load.

## Milestone 1 — Organization and access foundation

- [ ] Organization, branch, sub-organization entities.
- [ ] User and person distinction.
- [ ] Membership and scoped role assignments.
- [ ] Permission catalog and policy authorization.
- [ ] Default branch and additional branch access.
- [ ] Authorized branch context switch.
- [ ] Audit events for role/scope changes.
- [ ] Seed AF + GEA and Budox sample configurations.
- [ ] Unit/integration tests for cross-scope denial.

**Gate:** AF member + GEA volunteer works on one person; Budox remains separate database.

## Milestone 2 — People and profile card

- [ ] Person list/search/filter.
- [ ] Person profile card.
- [ ] Contact preferences and consent records.
- [ ] Follow-up selection model.
- [ ] Deterministic note composer.
- [ ] AI provider interface (no provider required initially).
- [ ] Note confirmation/edit/save.
- [ ] Private-note permissions and audit.

**Gate:** instructor/mentor can record a follow-up in under 30 seconds in usability test.

## Milestone 3 — Events and courses

- [ ] Event types and visibility.
- [ ] Registration modes and eligibility.
- [ ] Request/approval flow.
- [ ] Capacity and waitlist.
- [ ] Member event list/detail.
- [ ] Course and instructor assignment.
- [ ] Student enrolment.
- [ ] Basic manual attendance.
- [ ] Event and course seed scenarios.

**Gate:** AF seminar/referral dinner and Budox Fight Night/camp journeys can be demonstrated.

## Milestone 4 — Finance and payments

- [ ] Financial purpose, recipient and account mapping.
- [ ] Dues plans and obligations.
- [ ] Manual cash/POS/bank transfer records.
- [ ] Provider interface and sandbox configuration.
- [ ] Hosted checkout initiation.
- [ ] Webhook signature verification.
- [ ] Idempotent transaction processing.
- [ ] Payment allocation and receipt status.
- [ ] Refund and failed payment states.
- [ ] Basic finance dashboard and export.

**Gate:** sandbox payment updates one dues obligation once; duplicate webhook does not duplicate receipt.

## Milestone 5 — Content and public experience

- [ ] Public/Guest home.
- [ ] Canonical content entity.
- [ ] Media upload and storage adapter.
- [ ] Daily quote/person template with image, quote, context and attribution.
- [ ] Content editor and preview.
- [ ] In-app feed.
- [ ] Public website output/API.
- [ ] Channel variant model.
- [ ] Copy/download manual publishing package.
- [ ] Publishing history and status.

**Gate:** one content item appears in app and public web; editor can prepare Instagram/Facebook assets without rewriting from scratch.

## Milestone 6 — Notifications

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

## Milestone 7 — Role-aware UI and demo polish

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
