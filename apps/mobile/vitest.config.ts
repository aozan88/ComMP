import { defineConfig } from 'vitest/config';

// Unit tests cover plain TypeScript modules (session, middleware, formatting);
// screens are checked by typecheck, lint and the Android export in CI.
export default defineConfig({
  test: { include: ['src/**/*.test.ts'], environment: 'node' },
});
