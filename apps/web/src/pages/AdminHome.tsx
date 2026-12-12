import { theme } from '../env';
import { StatusCard } from '../StatusCard';

export function AdminHome() {
  return (
    <>
      <h1>{theme.displayName} · Admin</h1>
      <p className="muted">Staff area. Sign-in and modules arrive in Phase 1.</p>
      <StatusCard />
    </>
  );
}
