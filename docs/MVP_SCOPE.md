# ComMP — MVP Scope and Demo Definition

**Purpose:** Deliver a credible end-to-end demo quickly, while establishing a foundation that can be extended into a complete beta.  
**MVP target:** AF one-branch demo + Budox one-location demo.  
**Principle:** The first demo is not the entire roadmap. It proves the critical workflows with synthetic data.

## 1. MVP release definition

The MVP has two layers:

- **MVP-Demo:** the smallest demonstrable implementation that proves the product's core value.
- **MVP-Beta Foundation:** production-minded architecture, security, operational workflows and integration seams required before real users/data are onboarded.

The MVP-Demo is delivered in two steps (`DISCUSSION.md` D-14, agreed 12 Dec 2026):

- **Demo-1 (critical):** sections A–F below, except the items marked *(Demo-2)*. Web is the primary operational/admin surface; the Android development build proves member journeys (access, profile, events, payment views). No live social APIs, real payment credentials, real SMS/email, minors or real personal data.
- **Demo-2:** section G (notifications), attendance, channel previews beyond the basic package, role-aware polish for all personas, inventory, PR directory, Budox Fight Night ticketing.

Do not confuse “not visible in the demo” with “not architected.” Some concerns (audit, tenant boundaries, payment idempotency, privacy) must exist from the first commit.

## 2. MVP-Demo — must work end to end

### A. Organization setup
- Separate AF and Budox configuration profiles.
- Separate infrastructure per application: only the codebase is shared; host, PostgreSQL instance, database, configuration and credentials are separate (owner decision O-1).
- One AF branch (Eskişehir) and one Budox location seeded.
- AF includes GEA as a sub-organization/program sharing AF identity.
- Logo, app name, colors and public content are configurable.
- Branch context and default branch are visible.

### B. Identity and roles
- Email/phone OTP using adapter interfaces; development OTP provider allowed locally.
- Guest/public mode.
- Relationship and permission are separate (D-22). Relationships: Attendant, Member, Volunteer (Guest needs no record). Permission roles: Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner. A relationship grants no permissions. No "Student" type: course participation is a course enrolment.
- Demo accounts cover each relationship and each permission role.
- Multiple relationships and multiple scoped role assignments per person.
- Branch access list + one default branch.
- Admin context switch across authorized branches.

### C. People and relationship follow-up
- Search/list/filter people.
- Profile card with photo/avatar, relationship badges, permission-role badges, default branch, course/event history and a read-only payment status derived from Finance, shown only to the person and to permitted staff (D-07).
- Quick follow-up form with configurable selections.
- Generate suggested note from selected facts using deterministic templates first; AI provider can be plugged in later.
- Confirm/edit before save.
- Restricted notes and audit trail.

### D. Events and courses
- Public, Private and Referral visibility.
- Request/approval, invite-only and open registration.
- Capacity and waitlist.
- Event list/detail and registration management.
- Course definition and course enrolment.
- Attendance *(Demo-2)*; QR check-in is P1.

### E. Dues and payment
- Dues plans and obligations.
- Manual payment recording (cash, POS, bank transfer).
- Online payment through `SimulatedPaymentProvider`, visibly labelled DEMO ONLY and impossible to enable in production (D-09). Real provider sandboxes follow when merchant credentials exist.
- Webhook verification and idempotency.
- Separate financial purposes and account mapping.
- Basic finance dashboard: due, paid, overdue, exempt, refunded.
- Never store card data.

### F. Content and distribution
- Canonical content editor with title, body, image, category, language, source/credit, CTA and publishing unit (AF or GEA; branding follows it, D-17).
- Media provenance: source, licence/permission basis, allowed channels, review date; EXIF location removed from public images (D-26).
- Daily quote/person template with portrait, attributed quote, context and source.
- In-app feed and website preview/public endpoint.
- Channel-specific preview (Instagram square/portrait, Facebook, YouTube metadata) *(Demo-2)*.
- Copy/download publishing package for manual posting.
- Direct publishing only as a feature-flagged experiment for an eligible test account *(Phase 3)*; manual workflow remains available.

### G. Notifications *(Demo-2, D-23)*

Demo-1 keeps only minimum contact records; none of the items below is built before Demo-2.

- User preference screen by category.
- Quiet hours and frequency settings.
- Event reminder scheduling.
- Push test on physical Android development build.
- Email/SMS remain adapter-based and can call existing provider.
- In-app notification center.

## 3. Role-specific screens

Rows Guest to Volunteer are relationships; the rest are permission roles that add screens to whatever relationship the person has. In Demo-1, staff screens are built on web only; Android covers the member-facing screens.

| Relationship / role | Primary screens |
|---|---|
| Guest | Home/feed, daily content, public events, event detail/request, bulletin subscription, public product/order request |
| Attendant | Guest screens + my registrations, payment link/status, invitation inbox |
| Member | Member home, profile card, my events, private/referral invitations, dues/payment history, courses, progress summary, notification preferences |
| Volunteer | Member screens + assigned tasks, shifts, volunteer hours, responsibilities, team calendar |
| Instructor | My courses, roster, attendance, learner quick follow-up, course milestones |
| Editor | Content calendar, editor, media library, approval queue, channel previews, publishing history |
| Event Manager | Event builder, eligibility/visibility, registrations, waitlist, attendance, event finance summary |
| Finance | Dues plans, obligations, payment records, online transactions, refunds, financial account mapping, reconciliation queue |
| PR / Leadership | Restricted contact directory, expertise filters, organization responsibilities, approved contact details |
| Branch Admin | Branch dashboard, people, courses, events, branch staff and branch reports |
| Organization Admin | Organization/branch/sub-organization settings, role assignment, policies, global event/content oversight |
| Sysadmin | Integration health, credentials status, background jobs, app configuration, backups/monitoring links |
| Owner | Organization ownership, top-level settings, billing/administrative control |

Avoid creating a separate app screen for every role. Use a role-aware navigation model with shared screens and conditional actions.

## 4. Demo seed data

### ComMP-AF
- Organization: Aktiffelsefe (synthetic demo tenant).
- Branch: Eskişehir (owner decision).
- Sub-organization: GEA.
- People: 12–20 synthetic adult records covering every relationship (Attendant, Member, Volunteer) and every permission role (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner).
- One person is AF Member + GEA Volunteer with no Editor role (cannot edit content).
- One person is AF Volunteer + GEA Member or another deliberately contrasting combination.
- One instructor who is not an association member.
- Events: public philosophy seminar, private member workshop, referral dinner, volunteer activity.
- Course: Tai Chi or Yoga sample.
- Dues: monthly/annual dues plan, one paid, one due, one exempt.
- Content: quote + portrait, event promo, daily wellness prompt.

### ComMP-Budox
- Organization: Budox (synthetic demo organization).
- Location: one selected pilot location.
- Courses: Boxing, MMA, Kickboxing, Taekwondo.
- People: synthetic adults only (D-19): a guest, a trial participant (Attendant), an enrolled participant (Member + course enrolment), an instructor, finance, admin.
- Events: public Fight Night and invite/eligibility-based camp.
- Dues/course fee: one paid, one overdue, one manual POS payment.
- Inventory *(Demo-2)*: branded shirt/gloves as simple stock/order examples.

All names, emails, phone numbers, payments and images must be fictional or rights-cleared.

## 5. Out of scope for MVP-Demo

- Full accounting, tax filing, invoicing/e-document issuance.
- Product catalogue marketplace and shipping integrations.
- Supplier procurement automation.
- Full volunteer matching and scheduling optimization.
- Advanced gamification, meditation, poomsae simulator and wellness programs.
- AI-generated video.
- Automated posting to WhatsApp Status or unsupported personal social accounts.
- Multi-branch operational complexity beyond a demonstrable branch switch.
- Real customer data migration.
- Production payment onboarding until legal recipient/provider contracts are confirmed.

## 6. Demo acceptance checklist

### Product
- [ ] Guest can discover public content and events.
- [ ] Guest can request event participation.
- [ ] Member sees membership/dues/course context.
- [ ] One person can hold AF and GEA roles with different scopes.
- [ ] Instructor can record a quick follow-up without typing a long note.
- [ ] Editor can create a quote/person post with image and attribution.
- [ ] Editor can publish to app/website and prepare manual social package.
- [ ] Finance can create and reconcile dues.
- [ ] Simulated payment webhook updates the correct obligation exactly once.
- [ ] A person with only a relationship (e.g. AF Member + GEA Volunteer) is denied content editing; with an Editor role it is allowed.
- [ ] *(Demo-2)* Member can configure notification categories and quiet hours.
- [ ] Branch admin and organization admin have different access boundaries.

### Engineering
- [ ] Separate AF/Budox app configuration.
- [ ] Separate PostgreSQL instance, runtime/migration database roles and secret set per product.
- [ ] Database migrations run from clean state.
- [ ] Seed scripts are deterministic and safe to re-run.
- [ ] Authorization tests cover branch and sub-organization boundaries.
- [ ] Payment webhook signature/idempotency tests pass.
- [ ] Audit events are created for privileged changes.
- [ ] No secrets in repository.
- [ ] Health check and structured logs available.
- [ ] Backup/restore procedure documented.

## 7. Suggested demo sequence (10–12 minutes)

1. Open AF Guest home and show daily quote card + public seminar.
2. Request seminar attendance.
3. Admin approves and converts the person to Attendant/Member.
4. Open the profile card and record quick follow-up selections; show generated note.
5. Show AF Member + GEA Volunteer relationships on the same person, and that this person cannot edit content without an Editor role.
6. Create a dues obligation and pay through the DEMO ONLY simulator; show webhook-confirmed payment.
7. Open Editor, create a daily quote/person content item and preview the app/website/social formats.
8. Show the manual publish package.
9. Switch to the Budox demo (separate deployment); show courses, a course enrolment, the fee and a camp invitation.
10. Finish with branch-level vs organization-level admin view.
