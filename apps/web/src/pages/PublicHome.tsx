import { theme } from '../env';
import { StatusCard } from '../StatusCard';

export function PublicHome() {
  return (
    <>
      <section className="hero">
        <h1>{theme.displayName}</h1>
        <p>{theme.tagline}</p>
      </section>
      <StatusCard />
    </>
  );
}
