import { NavLink, Outlet } from 'react-router';
import { theme } from './env';
import { t } from './i18n';
import { useSession } from './session';

export function Layout() {
  const { me, signOut, switchBranch, can } = useSession();

  return (
    <>
      <header className="topbar">
        <strong className="brand">{theme.displayName}</strong>
        <nav>
          <NavLink to="/" end>
            {t.public}
          </NavLink>
          {me && (
            <>
              <NavLink to="/admin" end>
                {t.me}
              </NavLink>
              {can('People.Read') && <NavLink to="/admin/people">{t.peopleNav}</NavLink>}
              {can('Event.Manage') && <NavLink to="/admin/events">{t.events}</NavLink>}
              {(can('Course.Manage') || can('Course.Teach')) && <NavLink to="/admin/courses">{t.courses}</NavLink>}
              {can('Content.Edit') && <NavLink to="/admin/content">{t.content}</NavLink>}
              {can('Finance.Read') && <NavLink to="/admin/finance">{t.finance}</NavLink>}
              {can('Roles.Manage') && <NavLink to="/admin/access">{t.access}</NavLink>}
              {can('Audit.Read') && <NavLink to="/admin/audit">{t.audit}</NavLink>}
            </>
          )}
        </nav>
        <div className="session">
          {me ? (
            <>
              {me.authorizedBranches.length > 0 && (
                <label className="branch-select">
                  <span className="small">{t.activeBranch}</span>
                  <select value={me.activeBranchId ?? ''} onChange={(e) => void switchBranch(e.target.value)}>
                    {me.activeBranchId === null && <option value="">—</option>}
                    {me.authorizedBranches.map((b) => (
                      <option key={b.id} value={b.id}>
                        {b.name}
                        {b.isDefault ? ` (${t.default})` : ''}
                      </option>
                    ))}
                  </select>
                </label>
              )}
              <span>{me.givenName}</span>
              <button className="secondary" onClick={() => void signOut()}>
                {t.signOut}
              </button>
            </>
          ) : (
            <NavLink to="/login">{t.signIn}</NavLink>
          )}
        </div>
      </header>
      <main className="content">
        <Outlet />
      </main>
    </>
  );
}
