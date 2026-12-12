# Hosted demo: one stack per product

This folder runs ComMP-AF or ComMP-Budox as a hosted **demo** (synthetic data, DEMO ONLY
payment simulator). Each product runs on **its own server** with its own PostgreSQL, media
volume, HTTPS certificate and secrets (owner decision O-1, ADR-001). Nothing here is
shared between AF and Budox except the source code and the Dockerfiles.

| Container | What it does |
|---|---|
| `postgres` | PostgreSQL 17 for this product only. `init-roles.sh` creates the owner role (migrations) and the runtime role (the API). Not exposed to the internet. |
| `api` | ASP.NET Core API, `ASPNETCORE_ENVIRONMENT=Demo`. Port 8080, reachable only by `web`. |
| `web` | Caddy: serves the admin/web app and proxies `/api`, `/health`, `/openapi` to `api`. Gets a Let's Encrypt certificate for `COMMP_SITE_ADDRESS`. |
| `migrate`, `seed` | One-shot jobs (profile `jobs`). |

Web and API share one origin, for example `https://af-demo.example.org`. That origin is
also the mobile app's API URL, `Payments:PublicBaseUrl` and `Content:PublicSiteUrl`.

## First start on a new server

Prerequisites: a Linux VM with Docker Engine + Compose plugin, ports 80 and 443 open, and a
DNS name pointing at the VM. Without a domain, `<name>.<server-ip>.sslip.io` works
(for example `af-demo.203.0.113.10.sslip.io`).

```sh
git clone https://github.com/aozan88/ComMP.git && cd ComMP/deploy
./new-env.sh af af-demo.example.org      # writes af.env with random secrets (git-ignored)
D="docker compose --env-file af.env -f compose.yml"
$D build
$D up -d postgres
$D run --rm migrate                       # owner role; grants the runtime role
$D run --rm seed                          # synthetic demo data + demo images
$D up -d
curl https://af-demo.example.org/health/ready   # -> Healthy
grep COMMP_DEMO_INBOX_KEY af.env                # key for the demo code inbox
```

On the Budox server do the same with `budox` and the Budox host name. Never copy one
product's env file to the other server.

## Update to a newer main

```sh
git pull
$D build && $D run --rm migrate && $D up -d
```

## Back up, reset

```sh
$D exec postgres pg_dump -U postgres -Fc commp_af > commp_af-$(date +%F).dump
# Reset the demo: deletes this product's database and media volumes.
$D down -v && $D up -d postgres && $D run --rm migrate && $D run --rm seed && $D up -d
```

## Safety rules

- The `Demo` environment refuses `dev-` keys: `new-env.sh` generates fresh ones.
- The payment simulator works in `Demo` and can never run in `Production`.
- Demo seed data is refused in `Production`.
- `/api/dev/otp` does not exist outside Development (D-06). Testers read their sign-in code at
  `https://<host>/demo/inbox` with the `COMMP_DEMO_INBOX_KEY` from the env file (D-36). The key
  is typed in by hand: never put it in a web or mobile build. Change it with a new value in the
  env file and `$D up -d api`.
- Only synthetic data. Before any real person's data: the Phase 2 hosting review (D-25),
  a real OTP provider and backups off the server.

## Run both on one PC (no domain)

For a local trial both stacks can run side by side with Caddy's local certificate:
set `COMMP_SITE_ADDRESS=localhost`, `COMMP_PUBLIC_URL=https://localhost:8443`,
`COMMP_HTTP_PORT=8180`, `COMMP_HTTPS_PORT=8443` in `af.env` (Budox: 9443/8280). The browser
warns about the certificate; Android release builds will not accept it.
