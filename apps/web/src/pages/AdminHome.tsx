import { formatDateTime, t } from '../i18n';
import { useSession } from '../session';
import { StatusCard } from '../StatusCard';
import { MyPayments } from './finance/MyPayments';

/** The signed-in person's relationships and permission roles: two separate axes (O-2). */
export function AdminHome() {
  const { me } = useSession();
  if (!me) {
    return null;
  }

  return (
    <>
      <h1>{me.displayName}</h1>
      <p className="muted">{me.loginContact}</p>

      <section className="card">
        <h2>{t.relationships}</h2>
        <p className="muted small">{t.relationshipsHint}</p>
        <ul className="plain">
          {me.relationships.map((r) => (
            <li key={r.id}>
              <span className="badge">{r.type}</span> {r.unitName}
              {r.defaultBranchName && (
                <span className="muted">
                  {' '}
                  · {r.defaultBranchName} ({t.default})
                </span>
              )}
              {r.state !== 'Active' && <span className="muted"> · {r.state}</span>}
            </li>
          ))}
        </ul>
      </section>

      <MyPayments />

      <section className="card">
        <h2>{t.roles}</h2>
        {me.roles.length === 0 ? (
          <p className="muted">{t.noRoles}</p>
        ) : (
          <ul className="plain">
            {me.roles.map((r) => (
              <li key={r.id}>
                <span className="badge role">{r.role}</span> {r.scopeName}
                {r.validToUtc && (
                  <span className="muted">
                    {' '}
                    · {t.validUntil} {formatDateTime(r.validToUtc)}
                  </span>
                )}
                {!r.isActive && <span className="muted"> · {t.inactive}</span>}
              </li>
            ))}
          </ul>
        )}
        <h3>{t.permissionsHere}</h3>
        <p className="small">{me.permissionsInActiveBranch.length ? me.permissionsInActiveBranch.join(', ') : t.none}</p>
      </section>

      <StatusCard />
    </>
  );
}
