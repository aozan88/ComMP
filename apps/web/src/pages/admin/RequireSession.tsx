import type { ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router';
import { t } from '../../i18n';
import { useSession } from '../../session';

export function RequireSession({ children }: { children: ReactNode }) {
  const { me, ready } = useSession();
  const location = useLocation();
  if (!ready) {
    return <p className="muted">{t.loading}</p>;
  }
  if (!me) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }
  return <>{children}</>;
}
