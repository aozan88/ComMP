import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Route, Routes } from 'react-router';
import { theme } from './env';
import { Layout } from './Layout';
import { AdminHome } from './pages/AdminHome';
import { DemoInbox } from './pages/DemoInbox';
import { AccessAdmin } from './pages/admin/AccessAdmin';
import { AuditLog } from './pages/admin/AuditLog';
import { RequireSession } from './pages/admin/RequireSession';
import { Login } from './pages/Login';
import { ContentEditor } from './pages/content/ContentEditor';
import { ContentList } from './pages/content/ContentList';
import { ContentPage } from './pages/content/ContentPage';
import { Courses } from './pages/events/Courses';
import { ManageEvents } from './pages/events/ManageEvents';
import { Finance } from './pages/finance/Finance';
import { PeopleList } from './pages/people/PeopleList';
import { PersonCard } from './pages/people/PersonCard';
import { PublicHome } from './pages/PublicHome';
import { SessionProvider } from './session';
import './styles.css';

document.title = theme.displayName;
const root = document.documentElement;
root.lang = theme.key === 'af' ? 'tr' : 'de';
root.dataset.product = theme.key;
Object.entries(theme.colors).forEach(([name, value]) => root.style.setProperty(`--color-${name}`, value));
root.style.setProperty('--radius', `${theme.radius}px`);
root.style.setProperty('--font', theme.fontFamily);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <SessionProvider>
      <BrowserRouter>
        <Routes>
          <Route element={<Layout />}>
            <Route index element={<PublicHome />} />
            <Route path="login" element={<Login />} />
            <Route path="demo/inbox" element={<DemoInbox />} />
            <Route path="c/:contentId" element={<ContentPage />} />
            <Route
              path="admin"
              element={
                <RequireSession>
                  <AdminHome />
                </RequireSession>
              }
            />
            <Route
              path="admin/access"
              element={
                <RequireSession>
                  <AccessAdmin />
                </RequireSession>
              }
            />
            <Route
              path="admin/people"
              element={
                <RequireSession>
                  <PeopleList />
                </RequireSession>
              }
            />
            <Route
              path="admin/people/:personId"
              element={
                <RequireSession>
                  <PersonCard />
                </RequireSession>
              }
            />
            <Route
              path="admin/events"
              element={
                <RequireSession>
                  <ManageEvents />
                </RequireSession>
              }
            />
            <Route
              path="admin/courses"
              element={
                <RequireSession>
                  <Courses />
                </RequireSession>
              }
            />
            <Route
              path="admin/content"
              element={
                <RequireSession>
                  <ContentList />
                </RequireSession>
              }
            />
            <Route
              path="admin/content/:contentId"
              element={
                <RequireSession>
                  <ContentEditor />
                </RequireSession>
              }
            />
            <Route
              path="admin/finance"
              element={
                <RequireSession>
                  <Finance />
                </RequireSession>
              }
            />
            <Route
              path="admin/audit"
              element={
                <RequireSession>
                  <AuditLog />
                </RequireSession>
              }
            />
          </Route>
        </Routes>
      </BrowserRouter>
    </SessionProvider>
  </StrictMode>,
);
