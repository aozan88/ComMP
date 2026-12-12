import { NavLink, Outlet } from 'react-router';
import { theme } from './env';

export function Layout() {
  return (
    <>
      <header className="topbar">
        <strong className="brand">{theme.displayName}</strong>
        <nav>
          <NavLink to="/" end>
            Public
          </NavLink>
          <NavLink to="/admin">Admin</NavLink>
        </nav>
      </header>
      <main className="content">
        <Outlet />
      </main>
    </>
  );
}
