import react from '@vitejs/plugin-react';
import { defineConfig } from 'vite';

// One build per product: `--mode af` or `--mode budox` loads .env.af / .env.budox.
export default defineConfig(({ mode }) => {
  if (mode !== 'af' && mode !== 'budox' && mode !== 'test') {
    throw new Error(`Run Vite with --mode af or --mode budox (got "${mode}").`);
  }
  return {
    plugins: [react()],
    server: { port: mode === 'budox' ? 5174 : 5173, strictPort: true },
  };
});
