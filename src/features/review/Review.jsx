import { useLanguage } from '@/app/language.js';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import {
  ArrowUpRight,
  CheckCircle2,
  Circle,
  Download,
  Flag,
  Search,
  ListChecks,
} from 'lucide-react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { roles, findRole } from '@/app/roles.js';
import LandingHeader from '@/features/landing/LandingHeader.jsx';
import flows from './flows.json';
import arabicFlows from './flows.ar.json';
import styles from './Review.module.css';

const groups = ['All workflows', ...new Set(flows.map((flow) => flow.group))];
const key = 'medicare.manual.v1';
function readResults() {
  try {
    const saved = JSON.parse(localStorage.getItem(key));
    return Object.fromEntries(
      flows
        .filter((f) => ['Passed', 'Flagged'].includes(saved?.[f.id]))
        .map((f) => [f.id, saved[f.id]]),
    );
  } catch {
    return {};
  }
}
function exportReview(results, entries, t, ar) {
  const lines = entries.map(
    (f) =>
      [
        f.id,
        f.title,
        t(f.role === 'guest' ? 'Guest' : findRole(f.role).label),
        t(results[f.id] || 'Untested'),
      ].join(' | ') +
      (results[f.id] === 'Flagged'
        ? ar
          ? '\nالمتوقع: ' + f.expected + '\nالفعلي: \nالتغيير المطلوب: \n'
          : '\nExpected: ' + f.expected + '\nActual: \nRequested change: \n'
        : ''),
  );
  const url = URL.createObjectURL(new Blob([lines.join('\n')], { type: 'text/plain' }));
  const link = document.createElement('a');
  link.href = url;
  link.download = 'MediCare-review.txt';
  link.click();
  setTimeout(() => URL.revokeObjectURL(url), 1000);
}
export default function Review() {
  const { ar, t } = useLanguage();
  const { session, logout } = useAuth();
  const [results, setResults] = useState(readResults);
  const [warning, setWarning] = useState(false);
  const [group, setGroup] = useState(groups[0]);
  const [role, setRole] = useState('');
  const [query, setQuery] = useState('');
  const [status, setStatus] = useState('');
  const [open, setOpen] = useState(() => {
    try {
      return sessionStorage.getItem('review.current') || '';
    } catch {
      return '';
    }
  });
  useEffect(() => {
    function sync(event) {
      if (event.key === key || event.key === null) setResults(readResults());
    }
    window.addEventListener('storage', sync);
    return () => window.removeEventListener('storage', sync);
  }, []);
  useEffect(() => {
    try {
      const current = sessionStorage.getItem('review.current');
      if (current)
        document.getElementById(current)?.scrollIntoView({ block: 'center', behavior: 'instant' });
    } catch {
      // Progress remains usable in memory when browser storage is blocked.
    }
  }, []);
  function remember(id) {
    try {
      sessionStorage.setItem('review.current', id);
    } catch {
      setWarning(true);
    }
  }
  const checked = Object.keys(results).length;
  const flagged = Object.values(results).filter((value) => value === 'Flagged').length;
  function update(next) {
    setResults(next);
    try {
      localStorage.setItem(key, JSON.stringify(next));
      setWarning(false);
    } catch {
      setWarning(true);
    }
  }
  function mark(id, value) {
    const next = { ...results };
    if (results[id] === value) delete next[id];
    else next[id] = value;
    update(next);
  }
  const entries = ar ? flows.map((f) => ({ ...f, ...arabicFlows[f.id] })) : flows;
  const visible = entries.filter(
    (f) =>
      (group === groups[0] || group === f.group) &&
      (!role || role === f.role) &&
      (!status || status === (results[f.id] || 'Untested')) &&
      [f.id, f.title, f.steps, f.expected, f.role]
        .join(' ')
        .toLowerCase()
        .includes(query.trim().toLowerCase()),
  );
  const expanded = visible.some((f) => f.id === open)
    ? open
    : open === 'closed'
      ? ''
      : visible[0]?.id;
  return (
    <>
      <LandingHeader />
      <main className={styles.guide}>
        <section className={styles.intro}>
          <div>
            <h1>{t('Test the clinic')}</h1>
            <p>
              {ar ? (
                'استخدم حسابات تجريبية وتابع الزيارة من التسجيل حتى الدفع أو اختر اختبارًا من القائمة.'
              ) : (
                <>
                  Use synthetic accounts. Follow a visit from registration to payment, or pick a
                  workflow to review.
                </>
              )}
            </p>
            <div className={styles.tools}>
              <button onClick={() => exportReview(results, entries, t, ar)}>
                <Download size={17} /> {t('Download results')}
              </button>
              {session && <button onClick={logout}>{t('Sign out')}</button>}
              {checked > 0 && (
                <button
                  onClick={() => {
                    if (
                      window.confirm(
                        ar
                          ? 'هل تريد مسح نتائج الاختبار في هذا المتصفح؟'
                          : 'Clear this browser’s review results?',
                      )
                    )
                      update({});
                  }}
                >
                  {t('Reset results')}
                </button>
              )}
            </div>
          </div>
          <div className={styles.score}>
            <ListChecks size={28} />
            <strong>
              {ar
                ? 'تمت مراجعة ' + checked + ' من ' + flows.length
                : checked + ' of ' + flows.length + ' reviewed'}
            </strong>
            <progress max={flows.length} value={checked} />
            <span aria-live="polite">
              {ar ? (
                'ناجح ' +
                (checked - flagged) +
                ' · للمراجعة ' +
                flagged +
                ' · متبقٍ ' +
                (flows.length - checked)
              ) : (
                <>
                  {checked - flagged} passed · {flagged} flagged · {flows.length - checked} left
                </>
              )}
            </span>
          </div>
        </section>
        {warning && (
          <p role="alert">Storage unavailable. Download results before leaving this page.</p>
        )}
        <div className={styles.grid}>
          <aside>
            <h2>{t('Workflows')}</h2>
            {groups.map((g) => (
              <button
                key={g}
                aria-pressed={group === g}
                onClick={() => {
                  setGroup(g);
                  setOpen('');
                }}
              >
                {t(g)}
                <span>{flows.filter((f) => g === groups[0] || g === f.group).length}</span>
              </button>
            ))}
            <p>
              {ar ? (
                'تُحفظ النتائج في هذا المتصفح. اضغط على النتيجة مرة أخرى لمسحها، أو نزّل القائمة لإضافة ملاحظاتك برقم الاختبار.'
              ) : (
                <>
                  Results stay in this browser. Select a result again to clear it. Download the list
                  to add comments by test ID.
                </>
              )}
            </p>
          </aside>
          <section>
            <div className={styles.filters}>
              <label>
                <Search size={18} />
                <input
                  aria-label={t('Search tests')}
                  placeholder={t('Search tests')}
                  value={query}
                  onChange={(e) => setQuery(e.target.value)}
                />
              </label>
              <select
                aria-label={ar ? 'تصفية حسب الدور' : 'Filter by role'}
                value={role}
                onChange={(e) => setRole(e.target.value)}
              >
                <option value="">{t('All roles')}</option>
                <option value="guest">{t('Guest')}</option>
                {roles.map((r) => (
                  <option key={r.id} value={r.id}>
                    {t(r.label)}
                  </option>
                ))}
              </select>
              <select
                aria-label={ar ? 'تصفية حسب النتيجة' : 'Filter by result'}
                value={status}
                onChange={(e) => setStatus(e.target.value)}
              >
                <option value="">{t('All results')}</option>
                {['Untested', 'Passed', 'Flagged'].map((x) => (
                  <option value={x} key={x}>
                    {t(x)}
                  </option>
                ))}
              </select>
            </div>
            {visible.length === 0 && (
              <p>
                {ar ? 'لا توجد نتائج.' : 'No tests match.'}{' '}
                <button
                  onClick={() => {
                    setGroup(groups[0]);
                    setQuery('');
                    setRole('');
                    setStatus('');
                  }}
                >
                  {t('Clear filters')}
                </button>
              </p>
            )}
            {visible.map((f) => {
              const guest = f.role === 'guest';
              const roleName = guest ? 'Guest' : findRole(f.role).label;
              const accessible = guest
                ? !session || f.page === 'directory'
                : session?.roles.includes(f.role);
              const page = guest
                ? f.page === 'access'
                  ? 'My account'
                  : 'Directory'
                : findRole(f.role).navigation.find((p) => p.id === f.page).label;
              const Icon =
                results[f.id] === 'Passed'
                  ? CheckCircle2
                  : results[f.id] === 'Flagged'
                    ? Flag
                    : Circle;
              return (
                <article id={f.id} key={f.id} className={styles.item} data-result={results[f.id]}>
                  <button
                    className={styles.row}
                    aria-expanded={expanded === f.id}
                    onClick={() => setOpen(expanded === f.id ? 'closed' : f.id)}
                  >
                    <Icon size={19} aria-label={t(results[f.id] || 'Untested')} />
                    <small>{f.id}</small>
                    <strong>{f.title}</strong>
                    <span>{t(roleName)}</span>
                  </button>
                  {expanded === f.id && (
                    <div className={styles.detail}>
                      <small>
                        {t(f.group)} / {t(page)}
                      </small>
                      <p dir="auto" lang={ar ? 'ar' : 'en'}>
                        {f.steps}
                      </p>
                      <div className={styles.expect}>
                        <strong>{t('Expected result')}</strong>
                        <p dir="auto" lang={ar ? 'ar' : 'en'}>
                          {f.expected}
                        </p>
                      </div>
                      <div className={styles.tools}>
                        {accessible ? (
                          <Link
                            onClick={() => remember(f.id)}
                            to={guest ? '/' + f.page : '/workspace/' + f.role + '/' + f.page}
                          >
                            {ar ? 'فتح' : 'Open'} {t(page)}
                            <ArrowUpRight size={16} />
                          </Link>
                        ) : session ? (
                          <button onClick={logout}>
                            {ar
                              ? 'تسجيل الخروج لاختبار دور ' + t(roleName)
                              : 'Sign out for ' + roleName.toLowerCase() + ' test'}
                          </button>
                        ) : (
                          <Link
                            to="/access"
                            state={{ reviewRole: f.role, reviewPage: f.page }}
                            onClick={() => remember(f.id)}
                          >
                            {ar
                              ? 'تسجيل الدخول بصفة ' + t(roleName)
                              : 'Sign in as ' + roleName.toLowerCase()}
                            <ArrowUpRight size={16} />
                          </Link>
                        )}
                        <button
                          aria-pressed={results[f.id] === 'Passed'}
                          onClick={() => mark(f.id, 'Passed')}
                        >
                          <CheckCircle2 size={16} />
                          {t('Pass')}
                        </button>
                        <button
                          aria-pressed={results[f.id] === 'Flagged'}
                          onClick={() => mark(f.id, 'Flagged')}
                        >
                          <Flag size={16} />
                          {t('Flag for changes')}
                        </button>
                      </div>
                    </div>
                  )}
                </article>
              );
            })}
          </section>
        </div>
      </main>
    </>
  );
}
