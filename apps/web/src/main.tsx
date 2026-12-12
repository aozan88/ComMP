import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { BrowserRouter, Route, Routes } from 'react-router';
import { theme } from './env';
import { Layout } from './Layout';
import { AdminHome } from './pages/AdminHome';
import { PublicHome } from './pages/PublicHome';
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
    <BrowserRouter>
      <Routes>
        <Route element={<Layout />}>
          <Route index element={<PublicHome />} />
          <Route path="admin" element={<AdminHome />} />
        </Route>
      </Routes>
    </BrowserRouter>
  </StrictMode>,
);
