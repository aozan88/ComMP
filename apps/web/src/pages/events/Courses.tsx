import { unwrap, type Course, type CourseEnrolment, type OrganizationStructure, type PersonListItem } from '@commp/api-client';
import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { api } from '../../api';
import { formatDate, formatDateTime, t, todayIso } from '../../i18n';
import { useSession } from '../../session';
import { errorText } from '../people/util';

const enrolmentStatuses = ['Active', 'Paused', 'Completed', 'Withdrawn'] as const;

export function Courses() {
  const { can, me } = useSession();
  const [courses, setCourses] = useState<Course[] | null>(null);
  const [org, setOrg] = useState<OrganizationStructure | null>(null);
  const [selected, setSelected] = useState<Course | null>(null);
  const [roster, setRoster] = useState<CourseEnrolment[]>([]);
  const [people, setPeople] = useState<PersonListItem[]>([]);
  const [creating, setCreating] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const manage = can('Course.Manage');

  const loadCourses = useCallback(async () => {
    try {
      setCourses(unwrap(await api.GET('/api/manage/courses')));
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  const open = useCallback(async (c: Course) => {
    setSelected(c);
    try {
      setRoster(unwrap(await api.GET('/api/manage/courses/{courseId}/enrolments', { params: { path: { courseId: c.id } } })));
      setError(null);
    } catch (err) {
      setError(errorText(err));
    }
  }, []);

  useEffect(() => {
    api.GET('/api/manage/courses').then((r) => setCourses(unwrap(r)), (err: unknown) => setError(errorText(err)));
    api.GET('/api/organization').then((r) => setOrg(unwrap(r)), () => undefined);
  }, []);

  useEffect(() => {
    if (!can('People.Read')) return;
    api.GET('/api/people').then((r) => setPeople(unwrap(r)), () => undefined);
  }, [can]);

  async function act(call: () => Promise<{ response: Response; error?: unknown; data?: unknown }>) {
    try {
      unwrap(await call());
      if (selected) await open(selected);
      await loadCourses();
    } catch (err) {
      setError(errorText(err));
    }
  }

  async function create(e: FormEvent<HTMLFormElement>) {
    e.preventDefault();
    const f = new FormData(e.currentTarget);
    const capacity = f.get('capacity') as string;
    await act(() =>
      api.POST('/api/manage/courses', {
        body: {
          title: f.get('title') as string,
          description: null,
          schedule: (f.get('schedule') as string) || null,
          startsOn: f.get('startsOn') as string,
          endsOn: null,
          capacity: capacity ? Number(capacity) : null,
          branchId: f.get('branchId') as string,
          subOrganizationId: null,
          instructorPersonId: me?.personId ?? null,
        },
      }),
    );
    setCreating(false);
  }

  return (
    <>
      <div className="row">
        <h1>{t.courses}</h1>
        {manage && !creating && <button onClick={() => setCreating(true)}>{t.newCourse}</button>}
      </div>
      {error && (
        <p className="error" role="alert">
          {error}
        </p>
      )}
      {creating && org && (
        <form className="card stack" onSubmit={(e) => void create(e)}>
          <h2>{t.newCourse}</h2>
          <div className="grid2">
            <label>
              {t.title}
              <input name="title" required />
            </label>
            <label>
              {t.schedule}
              <input name="schedule" />
            </label>
            <label>
              {t.startsOn}
              <input name="startsOn" type="date" required defaultValue={todayIso()} />
            </label>
            <label>
              {t.capacity}
              <input name="capacity" type="number" min={1} />
            </label>
            <label>
              {t.branch}
              <select name="branchId">
                {org.branches.map((b) => (
                  <option key={b.id} value={b.id}>
                    {b.name}
                  </option>
                ))}
              </select>
            </label>
          </div>
          <div className="row start">
            <button>{t.create}</button>
            <button type="button" className="secondary" onClick={() => setCreating(false)}>
              {t.cancel}
            </button>
          </div>
        </form>
      )}
      <div className="split">
        <section className="card">
          <h2>{t.courses}</h2>
          <ul className="plain">
            {courses?.map((c) => (
              <li key={c.id}>
                <button className={`link${selected?.id === c.id ? ' selected' : ''}`} onClick={() => void open(c)}>
                  {c.title}
                </button>
                <div className="small muted">
                  {c.schedule ?? formatDate(c.startsOn)} · {c.instructorName ?? '—'} · {c.activeEnrolments}
                  {c.capacity ? `/${c.capacity}` : ''}
                </div>
              </li>
            ))}
          </ul>
        </section>
        <section className="card">
          {!selected ? (
            <p className="muted">{t.selectCourse}</p>
          ) : (
            <>
              <h2>{selected.title}</h2>
              <p className="small muted">
                {selected.branchName} · {selected.schedule} · {t.instructor}: {selected.instructorName ?? '—'}
              </p>
              <h3>{t.roster}</h3>
              <p className="small muted">{t.enrolmentHint}</p>
              <table className="table">
                <tbody>
                  {roster.map((r) => (
                    <tr key={r.id}>
                      <td>{r.personName}</td>
                      <td className="small muted">{formatDateTime(r.enrolledAtUtc)}</td>
                      <td>
                        <select
                          aria-label={t.status}
                          value={r.status}
                          onChange={(e) =>
                            void act(() =>
                              api.PUT('/api/manage/courses/{courseId}/enrolments/{enrolmentId}', {
                                params: { path: { courseId: selected.id, enrolmentId: r.id } },
                                body: { status: e.target.value },
                              }),
                            )
                          }
                        >
                          {enrolmentStatuses.map((s) => (
                            <option key={s} value={s}>
                              {t.enrolmentStatus[s]}
                            </option>
                          ))}
                        </select>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {manage && people.length > 0 && (
                <form
                  className="row start"
                  onSubmit={(e) => {
                    e.preventDefault();
                    const personId = new FormData(e.currentTarget).get('personId') as string;
                    if (personId)
                      void act(() =>
                        api.POST('/api/manage/courses/{courseId}/enrolments', { params: { path: { courseId: selected.id } }, body: { personId } }),
                      );
                  }}
                >
                  <select name="personId" aria-label={t.enrol}>
                    <option value="">—</option>
                    {people
                      .filter((p) => !roster.some((r) => r.personId === p.id && (r.status === 'Active' || r.status === 'Paused')))
                      .map((p) => (
                        <option key={p.id} value={p.id}>
                          {p.displayName}
                        </option>
                      ))}
                  </select>
                  <button className="secondary">{t.enrol}</button>
                </form>
              )}
            </>
          )}
        </section>
      </div>
    </>
  );
}
