import {
  ApiError,
  permissionRoles,
  unwrap,
  type OrganizationStructure,
  type PersonAccess,
  type PersonSummary,
} from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { api } from '../../api';
import { formatDateTime, t } from '../../i18n';

type ScopeOption = { kind: 'Organization' | 'Branch' | 'SubOrganization'; id: string; label: string };

function scopeOptions(org: OrganizationStructure): ScopeOption[] {
  return [
    { kind: 'Organization', id: org.id, label: `${t.organization}: ${org.name}` },
    ...org.branches.map((b) => ({ kind: 'Branch' as const, id: b.id, label: `${t.branch}: ${b.name}` })),
    ...org.subOrganizations.map((s) => ({ kind: 'SubOrganization' as const, id: s.id, label: `${t.subOrganization}: ${s.name}` })),
  ];
}

function message(err: unknown): string {
  if (err instanceof ApiError) {
    return err.status === 403 ? t.forbidden : err.message;
  }
  return String(err);
}

export function AccessAdmin() {
  const [org, setOrg] = useState<OrganizationStructure | null>(null);
  const [people, setPeople] = useState<PersonSummary[] | null>(null);
  const [search, setSearch] = useState('');
  const [selected, setSelected] = useState<PersonAccess | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  const loadPeople = useCallback(async (term: string) => {
    try {
      setPeople(unwrap(await api.GET('/api/admin/people', { params: { query: { search: term || undefined } } })));
      setError(null);
    } catch (err) {
      setError(message(err));
    }
  }, []);

  useEffect(() => {
    api.GET('/api/organization').then((r) => setOrg(unwrap(r)), (err: unknown) => setError(message(err)));
    api.GET('/api/admin/people').then((r) => setPeople(unwrap(r)), (err: unknown) => setError(message(err)));
  }, []);

  const open = useCallback(async (personId: string) => {
    try {
      setSelected(unwrap(await api.GET('/api/admin/people/{personId}/access', { params: { path: { personId } } })));
      setNotice(null);
    } catch (err) {
      setError(message(err));
    }
  }, []);

  return (
    <>
      <h1>{t.access}</h1>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      <div className="split">
        <section className="card">
          <h2>{t.people}</h2>
          <form
            className="row"
            onSubmit={(e) => {
              e.preventDefault();
              void loadPeople(search);
            }}
          >
            <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t.search} aria-label={t.search} />
            <button>{t.search}</button>
          </form>
          {people === null ? (
            <p className="muted">{t.loading}</p>
          ) : (
            <ul className="plain list">
              {people.map((p) => (
                <li key={p.id}>
                  <button className={`link ${selected?.personId === p.id ? 'selected' : ''}`} onClick={() => void open(p.id)}>
                    {p.displayName}
                  </button>
                  <div className="small muted">
                    {p.relationships.join(', ') || '—'}
                    {p.roles.length > 0 && <> · {p.roles.join(', ')}</>}
                  </div>
                </li>
              ))}
            </ul>
          )}
        </section>

        <section className="card">
          {!selected || !org ? (
            <p className="muted">{t.selectPerson}</p>
          ) : (
            <PersonAccessPanel
              access={selected}
              org={org}
              onChanged={async (note) => {
                setNotice(note);
                await open(selected.personId);
                await loadPeople(search);
              }}
              onError={setError}
            />
          )}
          {notice && <p className="ok-text">{notice}</p>}
        </section>
      </div>
    </>
  );
}

function PersonAccessPanel({
  access,
  org,
  onChanged,
  onError,
}: {
  access: PersonAccess;
  org: OrganizationStructure;
  onChanged: (notice: string) => Promise<void>;
  onError: (error: string) => void;
}) {
  const scopes = scopeOptions(org);
  const [role, setRole] = useState<string>('Instructor');
  const [scope, setScope] = useState<string>(scopes[1]?.id ?? scopes[0]!.id);
  const [validTo, setValidTo] = useState('');
  const [branch, setBranch] = useState<string>(org.branches[0]?.id ?? '');

  async function grant(e: FormEvent) {
    e.preventDefault();
    const target = scopes.find((s) => s.id === scope)!;
    try {
      unwrap(
        await api.POST('/api/admin/role-assignments', {
          body: {
            personId: access.personId,
            role,
            scopeKind: target.kind,
            scopeId: target.id,
            validToUtc: validTo ? new Date(validTo).toISOString() : null,
          },
        }),
      );
      await onChanged(t.saved);
    } catch (err) {
      onError(message(err));
    }
  }

  async function revoke(assignmentId: string) {
    try {
      unwrap(await api.DELETE('/api/admin/role-assignments/{assignmentId}', { params: { path: { assignmentId } } }));
      await onChanged(t.saved);
    } catch (err) {
      onError(message(err));
    }
  }

  async function grantBranch(e: FormEvent) {
    e.preventDefault();
    try {
      unwrap(await api.POST('/api/admin/branch-access', { body: { personId: access.personId, branchId: branch } }));
      await onChanged(t.saved);
    } catch (err) {
      onError(message(err));
    }
  }

  return (
    <>
      <h2>{access.displayName}</h2>
      <p className="small muted">{access.hasAccount ? t.hasAccount : t.noAccount}</p>

      <h3>{t.relationships}</h3>
      <ul className="plain">
        {access.relationships.map((r) => (
          <li key={r.id}>
            <span className="badge">{r.type}</span> {r.unitName}
            {r.defaultBranchName && <span className="muted"> · {r.defaultBranchName}</span>}
          </li>
        ))}
        {access.relationships.length === 0 && <li className="muted">—</li>}
      </ul>

      <h3>{t.roles}</h3>
      <ul className="plain">
        {access.roles.map((r) => (
          <li key={r.id} className="row">
            <span>
              <span className="badge role">{r.role}</span> {r.scopeName}
              {r.validToUtc && (
                <span className="muted">
                  {' '}
                  · {t.validUntil} {formatDateTime(r.validToUtc)}
                </span>
              )}
            </span>
            <button className="secondary" onClick={() => void revoke(r.id)}>
              {t.revoke}
            </button>
          </li>
        ))}
        {access.roles.length === 0 && <li className="muted">{t.noRoles}</li>}
      </ul>

      <form onSubmit={grant} className="stack">
        <h3>{t.grantRole}</h3>
        <label>
          {t.role}
          <select value={role} onChange={(e) => setRole(e.target.value)}>
            {permissionRoles.map((r) => (
              <option key={r}>{r}</option>
            ))}
          </select>
        </label>
        <label>
          {t.scope}
          <select value={scope} onChange={(e) => setScope(e.target.value)}>
            {scopes.map((s) => (
              <option key={s.id} value={s.id}>
                {s.label}
              </option>
            ))}
          </select>
        </label>
        <label>
          {t.validTo}
          <input type="date" value={validTo} onChange={(e) => setValidTo(e.target.value)} />
        </label>
        <button>{t.grant}</button>
      </form>

      <h3>{t.authorizedBranches}</h3>
      <p className="small">{access.authorizedBranches.map((b) => b.name).join(', ') || '—'}</p>
      <form onSubmit={grantBranch} className="row">
        <select value={branch} onChange={(e) => setBranch(e.target.value)} aria-label={t.branch}>
          {org.branches.map((b) => (
            <option key={b.id} value={b.id}>
              {b.name}
            </option>
          ))}
        </select>
        <button>{t.grantBranchAccess}</button>
      </form>
    </>
  );
}
