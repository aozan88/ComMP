# ComMP mobile (Expo, Android first)

One app per product: `COMMP_PRODUCT=af|budox` selects name, package id, theme, strings and API (D-16). In Demo-1 the app covers the member journeys (D-14). Staff and admin screens are on the web.

| Tab | What it does | API |
|---|---|---|
| Home | Daily quote first, then the app feed. Cards follow the publishing unit's branding (AF / GEA). Detail shows source and image credit. | `ContentFeed`, `GetPublicContent` |
| Events | Upcoming events (guests: public only), my registrations and invitations, my courses and open courses. Join, ask to join, accept or decline an invitation, cancel. Guests can send a request without an account. | `ListEvents`, `GetEvent`, `RegisterForEvent`, `CancelMyRegistration`, `RequestEventAsGuest`, `ListMyEvents`, `ListMyCourses`, `ListOpenCourses` |
| Payments | My obligations per purpose and currency. Pay through the hosted checkout (DEMO ONLY simulator in Demo-1); the payment counts only after the provider's webhook. | `ListMyObligations`, `StartCheckout`, `GetMyPaymentAttempt` |
| Profile | Sign in with a one-time code. Shows relationships, permission roles and the default branch, and lets you switch the active branch. | `RequestOtp`, `VerifyOtp`, `RefreshToken`, `Logout`, `GetMe`, `SwitchBranch` |

Strings: Turkish for AF, German for Budox (`src/i18n.ts`). Times are shown in the organization's time zone (`src/product.ts`); storage is UTC.

## Run on an Android phone (Windows PC)

1. Start PostgreSQL, migrate and seed, then run the API on the LAN (see the root README):

   ```powershell
   dotnet run --project backend/src/ComMP.Api --launch-profile af -- seed
   dotnet run --project backend/src/ComMP.Api --launch-profile af -- --urls http://0.0.0.0:5080
   ```

2. Start the app. Use `--clear` whenever you switch product:

   ```powershell
   cd apps/mobile
   $env:COMMP_PRODUCT="af"                           # or budox (API on 5081)
   $env:COMMP_API_URL="http://192.168.1.20:5080"     # your PC's LAN IP
   npx expo start --dev-client --clear
   ```

   You need a development build (`eas build --profile development-af --platform android`); `expo-secure-store` and `expo-web-browser` are native modules. On the emulator, leave `COMMP_API_URL` unset and the app uses `10.0.2.2`.

3. Sign in with a demo account from the root README, e.g. `ayse@af.example.test` or `mert@budox.example.test`. Development builds have a "fetch dev code" button that reads the code from the Development-only `/api/dev/otp`, so you don't need the API console.

On the device, a checkout link that points at `localhost` is moved onto the API address the phone uses, but only in development builds. That way the DEMO ONLY checkout page opens on the phone without changing `Payments:PublicBaseUrl`.

## Builds for testers (EAS, two apps)

There is one EAS project and one APK per product (D-16, O-1). The profiles are in `eas.json`:

| Profile | What it is | API |
|---|---|---|
| `development-af` / `development-budox` | Dev client for `npx expo start --dev-client`; has the "fetch dev code" button | PC on the LAN (`COMMP_API_URL`) |
| `preview-af` / `preview-budox` | Installable release APK for testers | Hosted demo origin, `https` only |

A preview profile refuses to build until its `env.COMMP_API_URL` in `eas.json` is the product's hosted `https://` origin. Preview builds have no dev OTP button, because the hosted API runs as `Demo` without `/api/dev/otp` (D-06). Instead, the sign-in screen links to `<origin>/demo/inbox`. Testers enter the demo key on that page; the key is never part of the app.

One-time setup (owner):

1. On expo.dev, create the projects `commp-af` and `commp-budox`. Put each project ID into the matching profiles' `env.EAS_PROJECT_ID` in `eas.json`.
2. Create the Android signing key once per app from your PC. `--non-interactive` (CI) cannot create one:
   ```powershell
   cd apps/mobile
   npx eas-cli@latest login
   npx eas-cli@latest build -p android --profile preview-af      # answer "Generate a new Android Keystore": yes
   npx eas-cli@latest build -p android --profile preview-budox
   ```
3. Add an Expo access token as the GitHub Actions secret `EXPO_TOKEN`.

After that, use GitHub → Actions → **EAS build (Android)** → Run workflow, and choose `both`, `af` or `budox` and the profile. The APK links appear on expo.dev when the builds finish. Raise `COMMP_VERSION_CODE` in the profile env for each build you want to install over an older one.

## Android demo path (MVP_SCOPE §7)

1. **Home, as a guest:** the daily quote card, then the seminar promo.
2. **Events, as a guest:** the public seminar. Send a request as a guest, or sign in and ask to join.
3. **Profile:** sign in as Ayşe. She is a Member of Aktiffelsefe (default branch Eskişehir) and a GEA Volunteer, with no roles.
4. **Events → My registrations:** the referral dinner invitation. Accept it and the seat count drops.
5. **Payments:** pay the monthly dues. The DEMO ONLY page opens; confirm there, and the app shows "Ödeme onaylandı" after the webhook.
6. **Budox build** (`COMMP_PRODUCT=budox`): sign in as Mert. He has the Boxen enrolment, the camp invitation and his fee.

## Checks

```powershell
pnpm --filter mobile typecheck; pnpm --filter mobile lint; pnpm --filter mobile test
$env:COMMP_PRODUCT="af"; npx expo export --platform android   # what CI runs
```

Unit tests (Vitest) cover the plain TypeScript logic: session and token rotation, the bearer middleware, auth calls, the event action rules, payment polling and link rewriting, and feed ordering and link filtering. Screens are covered by typecheck and lint. A visual check runs the web preview (`npx expo start --web`), which keeps the refresh token in memory only.
