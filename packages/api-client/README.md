# @commp/api-client

Typed client for the ComMP API, generated from `openapi.json` (DISCUSSION.md D-05).

- `openapi.json` is written by the backend contract test: `COMMP_UPDATE_OPENAPI=1 dotnet test backend/tests/ComMP.IntegrationTests`.
- `src/schema.ts` is generated from it: `pnpm generate:api`. Do not edit it by hand.
- CI fails if either file is out of date.
