# ComMP Product Requirements Document (PRD)

**Version:** 0.9 — baseline for implementation  
**Date:** 12 December 2026  
**Product:** ComMP  
**Initial applications:** ComMP-AF, ComMP-Budox

## 1. Product vision

ComMP gives associations, clubs and training organizations one practical place to manage people, participation, dues, learning journeys and communications. It reduces administrative friction while preserving direct human contact.

The product is intentionally designed for small and medium organizations with limited budgets, part-time administrators and volunteers. It must be usable without a dedicated IT department.

## 2. Problem statement

Current operations are fragmented across WhatsApp, Instagram/Facebook, websites, spreadsheets, physical POS, bank transfers and personal memory.

This creates five recurring problems:

1. A participant's history and next step are not visible to the people responsible for welcoming or supporting them.
2. Dues, course fees, event payments and commercial sales are tracked inconsistently.
3. Public/private/referral events require manual invitation, eligibility and attendance work.
4. Content is recreated and published separately across channels; websites become stale.
5. The organization depends on a few people remembering what happened and following up.

## 3. Product outcomes

### Primary outcomes

- A new participant can be captured, followed up and converted into a member/student without losing context.
- A member can see relevant events, courses, dues and payment status.
- An authorized staff member can create an event and manage its audience and attendance.
- Finance staff can reconcile manual and online payments, with dues and sales mapped to the correct financial destination.
- An editor can create one canonical content item and distribute it to supported channels or use a low-friction manual publishing package.
- A manager can see a concise view of key contacts, expertise and organization-level follow-up status.

### Success metrics for the pilot

Measure actual usage rather than downloads:

- % of active members with a complete minimum profile;
- % of dues expected vs collected and overdue;
- time required to create and publish one content item to multiple channels;
- event registration-to-attendance conversion;
- % of new participants with a recorded follow-up state;
- weekly active staff/editor/finance users;
- number of operational spreadsheets or duplicate data-entry steps retired.

Do not define success as “all conversations move into the app.” WhatsApp and face-to-face contact remain valid channels.

## 4. Target organizations and personas

### Organization archetypes

- Association / NGO with branches, volunteers and member dues.
- Training center / sports club with courses, instructors, students and camps.
- Hybrid organization with a non-profit association and a related commercial entity.

### Personas

| Persona | Primary needs |
|---|---|
| Guest / public visitor | Discover content and public events; subscribe to bulletin; request attendance; make eligible purchases |
| Attendant | Manage registrations, pay fees, receive event updates |
| Member / student | View membership/course status, dues, events, progress and personal preferences |
| Volunteer | See assigned tasks, events, shifts and responsibilities |
| Mentor / instructor | Quickly record follow-up signals; manage own learners/courses; take attendance |
| Editor | Create, approve and distribute content with minimal repeated work |
| Event manager | Create event, define visibility/eligibility, manage registrations and attendance |
| Finance | Track dues, fees, donations, sales and reconciliation |
| PR / leadership | View authorized high-level contacts, expertise and communication context |
| Branch admin | Manage one or more branches within delegated scope |
| Organization admin | Manage organization structure, staff, policies and configuration |
| Sysadmin | Manage technical configuration and integrations without automatic access to all private records |
| Owner | Organization-level ownership, billing and top-level administration |

## 5. Identity, roles and scope

Roles are not a single hierarchy. A person may be Member in the association and Volunteer in GEA, or Member in one branch and Instructor in another.

Authorization is based on:
- user identity;
- organization membership;
- role assignment;
- scope (organization, branch, sub-organization, course, event);
- explicit permissions.

A person has exactly one **default branch** for normal app context. They may have access to additional branches. Authorized managers can switch operational context across branches without changing the person's default branch. Context switching must be visible and auditable.

For the initial AF model:
- Aktiffelsefe is the organization.
- Branches are organizational locations.
- GEA is a sub-organization/program under the same organization identity and data boundary.
- A user can hold different roles in Aktiffelsefe and GEA.
- GEA is not a separate tenant in the initial AF deployment.

Budox is a completely separate application/deployment/database. No person identity or production data is shared between AF and Budox.

## 6. Functional requirements

Priority definitions:
- **P0:** required for first demonstrable pilot.
- **P1:** required for beta/pilot operations after demo.
- **P2:** later enhancement.

### 6.1 Authentication and profile

| ID | Requirement | Priority |
|---|---|---|
| AUTH-01 | Sign in with email and/or phone using organization-approved verification flow | P0 |
| AUTH-02 | Email/SMS OTP provider is configurable and uses the organization's existing provider | P0 |
| AUTH-03 | Guest/public browsing can be available without an account where configured | P0 |
| AUTH-04 | One user can hold multiple scoped role assignments | P0 |
| AUTH-05 | User profile supports contact details, preferred language, default branch and consent records | P0 |
| AUTH-06 | Family relationship filter/grouping is supported with explicit relationship type and privacy controls | P1 |
| AUTH-07 | User can export/request correction/deletion of applicable personal data | P1 |

### 6.2 People and relationship follow-up

| ID | Requirement | Priority |
|---|---|---|
| PEOPLE-01 | Staff can create a lead/attendant/member/student record with minimal required fields | P0 |
| PEOPLE-02 | Record source, first contact, responsible staff member and next follow-up date can be tracked | P0 |
| PEOPLE-03 | Mentor/instructor can enter a follow-up in a few taps using configurable choices | P0 |
| PEOPLE-04 | Choices generate a concise suggested note; staff reviews/confirms before saving | P0 |
| PEOPLE-05 | Keep operational payment state separate from subjective “financial capacity” or wealth scoring | P0 |
| PEOPLE-06 | Development stage and participation tendency are organization-configurable, transparent and non-diagnostic | P0 |
| PEOPLE-07 | Private notes are field-level restricted and audit logged | P0 |
| PEOPLE-08 | PR/leadership directory exposes only approved basic contact and expertise fields | P1 |

Suggested quick follow-up controls:
- Engagement: New / Exploring / Regular / Paused / Re-engagement needed.
- Participation tendency: Interested / Considering / Committed / Temporarily unavailable.
- Development journey: Introductory / Active / Advanced / Mentor-ready (organization-configurable).
- Follow-up action: Call / Message / Invite to event / Course information / No action.
- Payment status: Current / Due soon / Overdue / Exempt / Not applicable (not a wealth estimate).

AI-generated note example:
“Participant attended the introductory seminar and expressed interest in the next philosophy workshop. Follow-up invitation recommended within seven days.”

The AI must only transform staff-selected facts into readable prose. It must not infer health, ideology, income, personality, motivation or other sensitive traits.

### 6.3 Events

| ID | Requirement | Priority |
|---|---|---|
| EVT-01 | Support seminar, workshop, debate, trip, camp, concert, exhibition, sports and custom event types | P0 |
| EVT-02 | Visibility: Public / Private / Referral (invitation or reference required) | P0 |
| EVT-03 | Registration: open, request/approval, invite-only, member-only, course-level eligibility | P0 |
| EVT-04 | Capacity, waitlist, cancellation and attendance status | P0 |
| EVT-05 | Event may be associated with branch, sub-organization, course and financial purpose | P0 |
| EVT-06 | QR check-in or manual attendance | P1 |
| EVT-07 | Event feedback and attendance insights | P1 |

### 6.4 Courses and development

| ID | Requirement | Priority |
|---|---|---|
| COURSE-01 | Course/program definition with instructor, branch, schedule, price/dues plan and capacity | P0 |
| COURSE-02 | Enrolment and status tracking | P0 |
| COURSE-03 | Attendance recording | P1 |
| COURSE-04 | Development milestones/levels configurable per course or program | P1 |
| COURSE-05 | Camps and advanced activities can require course level or instructor approval | P1 |

### 6.5 Finance, dues and payment

| ID | Requirement | Priority |
|---|---|---|
| FIN-01 | Define dues plans, amounts, recurrence, exemptions, discounts and effective dates | P0 |
| FIN-02 | Track expected, paid, partially paid, overdue, exempt and refunded states | P0 |
| FIN-03 | Record cash, physical POS, bank transfer and online payments | P0 |
| FIN-04 | Online payment integration uses the organization's own merchant account/provider credentials | P0 |
| FIN-05 | Webhook-confirmed payment updates ledger; client redirect alone never marks a payment as paid | P0 |
| FIN-06 | Separate financial purposes: association dues, course fees, donations, event fees and commercial sales | P0 |
| FIN-07 | Map each purpose to a financial account / legal recipient; multiple purposes may map to the same account | P0 |
| FIN-08 | Reconciliation and audit trail for provider transaction, settlement and refund | P1 |
| FIN-09 | Basic income/expense reports and export | P1 |
| FIN-10 | Invoice/e-document generation is not built into MVP; integrate with local accounting provider or record external document reference | P2 |

Important distinction:
- “Financial account” is a destination/ledger mapping, not a separate bank account necessarily.
- If dues and sales use the same bank account, they share one account record but retain separate purpose/category/cost-center ledger entries.
- If dues belong to the association and sales belong to a related business, they must map to the correct legal recipient and merchant account.
- ComMP must not pool, hold or route customer funds through its own account.

### 6.6 Content and public relations

| ID | Requirement | Priority |
|---|---|---|
| CONTENT-01 | One canonical content item with text, images/video, tags, language, owner and publication status | P0 |
| CONTENT-02 | Content can be published to in-app feed and public website/CMS | P0 |
| CONTENT-03 | Channel-specific variants can be stored (caption, aspect ratio, hashtags, CTA) | P0 |
| CONTENT-04 | Editor can prepare a channel-ready package for manual publishing | P0 |
| CONTENT-05 | Supported channels can be connected via OAuth and publish API where account type/permissions allow | P1 |
| CONTENT-06 | Each channel reports capability, draft/publish support, errors and last successful sync | P1 |
| CONTENT-07 | AI assists with copy, summaries, translations, image concepts and content templates; human approval required | P1 |
| CONTENT-08 | Daily editorial template supports quote + author portrait/image + source/attribution + date/context | P1 |
| CONTENT-09 | PR directory provides top-level authorized users with basic contact and expertise data | P1 |

Content types:
- Announcement;
- Event promotion;
- Daily quote/person;
- Daily movement / discipline / wellness prompt;
- Book / film / music / art recommendation;
- Historical or calendar-day content;
- Newsletter;
- Course / product promotion.

A daily “person of the day” post should not be only a plain quote. Standard composition:
1. portrait or rights-cleared image;
2. short attributed quote;
3. author name and one-line context;
4. source/credit;
5. organization branding;
6. optional CTA or event link.
Never use unlicensed images or fabricated quote attributions.

### 6.7 Notifications

| ID | Requirement | Priority |
|---|---|---|
| NOTIF-01 | Notification categories configurable by organization | P0 |
| NOTIF-02 | User can opt in/out by category, channel and quiet hours | P0 |
| NOTIF-03 | Event reminders support configurable schedules | P0 |
| NOTIF-04 | Payment reminders and membership notices are configurable | P0 |
| NOTIF-05 | Daily content and wellness messages are opt-in and frequency-limited | P1 |
| NOTIF-06 | Email/SMS remain with organization's existing providers | P0 |
| NOTIF-07 | Push provider is abstracted; Expo Push Service is initial implementation | P0 |

Suggested categories:
- Critical organization notices;
- Event invitations and updates;
- Event reminders;
- Membership/dues/payment;
- Course schedule and attendance;
- Daily content;
- Wellness/discipline;
- Newsletter digest;
- Product/order updates.

### 6.8 Inventory, orders and suppliers

P1: lightweight products, SKU, stock count, supplier, purchase order, sales order, fulfilment status and basic export. No full e-commerce/warehouse/accounting system in MVP.

### 6.9 PR and organization contacts

P1: a restricted directory for leadership-level roles showing approved contact channels, expertise, organizational responsibilities and relationship owner. No sensitive profiling or unrestricted “people intelligence” database.

## 7. Non-functional requirements

- Tenant isolation is achieved by separate application deployments and databases for AF and Budox.
- Within each deployment, branch and sub-organization access is enforced server-side.
- All sensitive operations are audited.
- Secrets and OAuth tokens are encrypted at rest and never stored in source control.
- Payment state is webhook-driven and idempotent.
- Background tasks are retryable and observable.
- Backups and restore tests are documented.
- Data export and deletion workflows are supported.
- UI supports Turkish and German initially; English may be added as a shared language.
- Accessibility and low-bandwidth usage are considered.
- Mobile app must be testable as an Android development build/APK; iOS builds can follow with Apple credentials.
- Demo dataset contains synthetic people and payments only.

## 8. Explicit exclusions from first demo

- Full accounting/ERP, tax return or statutory reporting.
- Payroll.
- Full inventory/warehouse.
- Full e-commerce, shipping labels and marketplace.
- Automated publishing to every social network.
- WhatsApp Status publishing.
- AI autonomous decisions about membership, eligibility, payment ability or personal development.
- Health diagnosis, stress inference or medical record storage.
- Mini-games, meditation library and advanced wellness program.
- Cross-organization shared user identity/data.
- Live streaming platform.
- Multi-country legal/tax automation.

## 9. Key user journeys

### Journey A — AF public visitor to member
1. Guest views daily content and public seminar.
2. Requests attendance.
3. Editor/event manager reviews request if required.
4. Attendance is recorded.
5. Staff selects quick follow-up signals.
6. Suggested note is generated and confirmed.
7. Admin approves member status and assigns default branch.
8. Member sees dues, private/referral events and relevant content.

### Journey B — GEA volunteer
1. Existing AF user is invited to GEA sub-organization.
2. Same person record receives GEA Volunteer role at GEA scope.
3. GEA responsibilities and events appear according to role.
4. AF membership role remains unchanged.
5. A person may be active in AF but only a volunteer in GEA, or vice versa.

### Journey C — Budox student
1. Guest requests trial training.
2. Staff records follow-up state.
3. Student enrols in a course.
4. Course fee/dues plan is assigned.
5. Student pays online or in person.
6. Instructor tracks attendance and level.
7. Eligible student receives camp invitation.

### Journey D — Dues payment
1. Finance creates a dues obligation.
2. Member pays through provider-hosted checkout.
3. Provider webhook confirms payment.
4. ComMP records provider transaction and allocates it to the configured dues financial account.
5. If provider settlement differs from gross payment, fee and net settlement are reconciled separately.

### Journey E — Single content workflow
1. Editor creates one content item and attaches media.
2. AI may suggest a caption and channel variants.
3. Editor chooses in-app, website and social destinations.
4. Supported adapters publish; unsupported channels produce a ready-to-copy package.
5. Results/errors are visible in one publishing screen.
6. A failed adapter never silently loses the original content.

## 10. Open questions requiring pilot validation

1. What are the exact dues cycles and exemption rules at AF and Budox?
2. Which entity is legally entitled to receive each payment type?
3. Are AF/Budox social profiles eligible to convert to Meta Professional accounts?
4. Which website platform/CMS does each organization currently use?
5. What are the existing SMS/email providers and API capabilities?
6. Which data fields are genuinely needed for member onboarding?
7. Who can see private follow-up notes and PR directory fields?
8. What is the exact branch-switching policy for managers?
9. What is the expected media retention period and approximate monthly upload volume?
10. Which accounting/e-document software is used in Türkiye and Germany?
11. Does the organization want a public newsletter subscription independent of app installation?
12. What legal entity is merchant of record for AF dues, Budox course fees and product sales?

## 11. Acceptance criteria for demo

A demo is acceptable when:
- AF and Budox run as separate branded applications/environments.
- Each environment has its own database and synthetic dataset.
- A user can be assigned a default branch and additional authorized branch scopes.
- AF demo shows Aktiffelsefe + GEA role distinction with one shared person record.
- Budox demo shows a student, course, dues and attendance lifecycle.
- A finance user can create a dues obligation and record a manual payment.
- A test online payment can be completed in provider sandbox and confirmed by webhook.
- A content editor can create one post, preview app/website output and produce channel-specific manual publishing assets.
- Guest, Attendant, Member, Volunteer/Instructor, Editor, Finance, Branch Admin and Organization Admin views are demonstrable.
- Notification preferences can be configured by category and event reminder.
- No real personal/sensitive data is used.
