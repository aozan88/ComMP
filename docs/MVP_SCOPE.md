# ComMP — MVP Scope and Demo Definition

**Purpose:** Deliver a credible end-to-end demo quickly, while establishing a foundation that can be extended into a complete beta.  
**MVP target:** AF one-branch demo + Budox one-location demo.  
**Principle:** The first demo is not the entire roadmap. It proves the critical workflows with synthetic data.

## 1. MVP release definition

The MVP has two layers:

- **MVP-Demo:** the smallest demonstrable implementation that proves the product's core value.
- **MVP-Beta Foundation:** production-minded architecture, security, operational workflows and integration seams required before real users/data are onboarded.

Do not confuse “not visible in the demo” with “not architected.” Some concerns (audit, tenant boundaries, payment idempotency, privacy) must exist from the first commit.

## 2. MVP-Demo — must work end to end

### A. Organization setup
- Separate AF and Budox configuration profiles.
- Separate database and deployment configuration per application.
- One AF branch and one Budox location seeded.
- AF includes GEA as a sub-organization/program sharing AF identity.
- Logo, app name, colors and public content are configurable.
- Branch context and default branch are visible.

### B. Identity and roles
- Email/phone OTP using adapter interfaces; development OTP provider allowed locally.
- Guest/public mode.
- Attendant, Member, Volunteer/Instructor, Editor, Finance, Branch Admin, Organization Admin and Sysadmin demo accounts.
- Multiple scoped roles per user.
- Branch access list + one default branch.
- Admin context switch across authorized branches.

### C. People and relationship follow-up
- Search/list/filter people.
- Profile card with photo/avatar, membership status, default branch, role badges, course/event history and dues status.
- Quick follow-up form with configurable selections.
- Generate suggested note from selected facts using deterministic templates first; AI provider can be plugged in later.
- Confirm/edit before save.
- Restricted notes and audit trail.

### D. Events and courses
- Public, Private and Referral visibility.
- Request/approval, invite-only and open registration.
- Capacity and waitlist.
- Event list/detail and registration management.
- Course definition and student enrolment.
- Attendance can be manual in demo; QR check-in is P1.

### E. Dues and payment
- Dues plans and obligations.
- Manual payment recording (cash, POS, bank transfer).
- Online payment sandbox flow for one selected provider per country/pilot.
- Webhook verification and idempotency.
- Separate financial purposes and account mapping.
- Basic finance dashboard: due, paid, overdue, exempt, refunded.
- Never store card data.

### F. Content and distribution
- Canonical content editor with title, body, image, category, language, source/credit and CTA.
- Daily quote/person template with portrait, attributed quote, context and source.
- In-app feed and website preview/public endpoint.
- Channel-specific preview (Instagram square/portrait, Facebook, YouTube metadata).
- Copy/download publishing package for manual posting.
- Direct publishing only as a feature-flagged experiment for an eligible test account; manual workflow remains available.

### G. Notifications
- User preference screen by category.
- Quiet hours and frequency settings.
- Event reminder scheduling.
- Push test on physical Android development build.
- Email/SMS remain adapter-based and can call existing provider.
- In-app notification center.

## 3. Role-specific screens

| Role | Primary screens |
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
- Branch: one selected pilot branch (confirm branch before seeding).
- Sub-organization: GEA.
- People: 12–20 synthetic records across Guest/Attendant/Member/Volunteer/Editor/Finance/Admin.
- One person holds AF Member + GEA Volunteer.
- One person holds AF Volunteer + GEA Member or another deliberately contrasting combination.
- Events: public philosophy seminar, private member workshop, referral dinner, volunteer activity.
- Course: Tai Chi or Yoga sample.
- Dues: monthly/annual dues plan, one paid, one due, one exempt.
- Content: quote + portrait, event promo, daily wellness prompt.

### ComMP-Budox
- Organization: Budox (synthetic demo organization).
- Location: one selected pilot location.
- Courses: Boxing, MMA, Kickboxing, Taekwondo.
- People: synthetic guest, trial student, active student, instructor, finance, admin.
- Events: public Fight Night and invite/eligibility-based camp.
- Dues/course fee: one paid, one overdue, one manual POS payment.
- Inventory: branded shirt/gloves as simple stock/order examples.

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
- [ ] Payment sandbox callback updates the correct obligation exactly once.
- [ ] Member can configure notification categories and quiet hours.
- [ ] Branch admin and organization admin have different access boundaries.

### Engineering
- [ ] Separate AF/Budox app configuration.
- [ ] Separate database connection and deployment secret set.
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
5. Show AF Member + GEA Volunteer roles on the same person.
6. Create a dues obligation and pay through sandbox; show webhook-confirmed payment.
7. Open Editor, create a daily quote/person content item and preview the app/website/social formats.
8. Show manual publish package and optional eligible-account direct publish experiment.
9. Switch to Budox demo; show courses, student, fee, attendance and camp eligibility.
10. Finish with branch-level vs organization-level admin view.
