# ComMP — instructions for Claude Code

ComMP is a community management platform (members, events, dues, content) for associations and course centers. Two pilot products share this repo: **ComMP-AF** (Aktiffelsefe + GEA, pilot branch Eskişehir) and **ComMP-Budox**.

## Read first

1. `docs/CLAUDE_CODE_BRIEF.md` — current goal, environment setup, working rules. Start here.
2. `docs/DISCUSSION.md` — design items and the owner decisions (O-1…O-3, signed off 12 Dec 2026). Decided/revised `TECH` items, `AGREED` items and owner decisions override the baseline docs.
3. Baseline docs, in order: `docs/PRD.md`, `docs/MVP_SCOPE.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md`, `docs/CLAUDE_HANDOFF.md`.

## Non-negotiables (from `docs/CLAUDE_HANDOFF.md` §2, short form)

- Stack: .NET 10 + ASP.NET Core, PostgreSQL, React + TypeScript (Vite), Expo. Modular monolith. No microservices, no Git submodules.
- AF and Budox share only the codebase. Infrastructure, servers, PostgreSQL instances, databases, configuration and credentials are separate per product; no shared identity. GEA is a sub-organization inside AF.
- Relationship (Guest, Attendant, Member, Volunteer) is separate from permission roles (Instructor, Editor, EventManager, Finance, BranchAdmin, OrgAdmin, Sysadmin, Owner). A relationship grants no permissions. No Student type: course participation is a course enrolment.
- Scoped roles; one default branch per membership; auditable branch context switch; authorization enforced server-side with allowed + denied tests.
- Payments: confirmed only by a verified, idempotent webhook. Never store card data. Purpose → legal recipient → financial account.
- Content: canonical item + channel variants + mandatory manual fallback. No WhatsApp Status API claims.
- AI only rewrites staff-selected facts, with human confirmation. No inferred sensitive traits, no health data.
- Synthetic demo data only. No secrets in Git or in the mobile bundle.

## Working rules

- Work in vertical slices; keep the app runnable from a clean clone after every commit.
- A slice is done only when it meets `docs/CLAUDE_HANDOFF.md` §7 (migration, API contract, UI, validation, authorization, tests, seed, docs).
- Disagree with a baseline doc? Add or answer an item in `docs/DISCUSSION.md` instead of silently diverging.
- Stop at every phase gate with a short report; the next phase starts only when the owner authorizes it (D-28). Routine progress needs no report.
- Use UTC in the database, `decimal` + currency code for money, cancellation tokens for I/O. Never log OTPs, secrets, payment details or private notes.
