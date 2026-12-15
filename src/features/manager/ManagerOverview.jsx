import { useLanguage } from '@/app/language.js';
import { useMemo, useState } from 'react';
import { ArrowRight, CalendarClock, ChartNoAxesCombined, MessagesSquare } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useResource } from '@/hooks/useResource.js';
import { Button, Card, MetricTile } from '@/components/ui/index.js';
import ChartCanvas from '@/components/ui/ChartCanvas.jsx';
import styles from './ManagerOverview.module.css';

export default function ManagerOverview() {
  const { ar, t } = useLanguage();
  const { request } = useAuth();
  const [fromInput, setFromInput] = useState('');
  const [untilInput, setUntilInput] = useState('');
  const [applied, setApplied] = useState({ from: '', until: '' });
  const [revision, setRevision] = useState(0);

  const params = new URLSearchParams();
  if (applied.from) params.set('from', applied.from);
  if (applied.until) params.set('until', applied.until);
  const query = params.toString();

  const dashboard = useResource(
    '/Manager/dashboard' + (query ? '?' + query : ''),
    request,
    revision,
  );
  const data = dashboard.data;

  const appointmentsChart = useMemo(
    () =>
      data
        ? {
            labels: data.appointmentsOverTime.map((x) => x.date),
            datasets: [
              {
                label: 'Appointments',
                data: data.appointmentsOverTime.map((x) => x.count),
                borderColor: '#0f766e',
                backgroundColor: 'rgba(15, 118, 110, 0.2)',
                fill: true,
                tension: 0.25,
              },
            ],
          }
        : null,
    [data],
  );

  const statusChart = useMemo(
    () =>
      data
        ? {
            labels: data.statusDistribution.map((x) => x.status),
            datasets: [
              {
                label: 'Appointments by status',
                data: data.statusDistribution.map((x) => x.count),
                backgroundColor: [
                  '#0f766e',
                  '#0369a1',
                  '#2563eb',
                  '#15803d',
                  '#b91c1c',
                  '#d97706',
                  '#64748b',
                ],
              },
            ],
          }
        : null,
    [data],
  );

  const paymentsChart = useMemo(
    () =>
      data
        ? {
            labels: data.paymentsOverTime.map((x) => x.date),
            datasets: [
              {
                label: `Recorded payments (${data.currency})`,
                data: data.paymentsOverTime.map((x) => x.amount),
                backgroundColor: '#1d4ed8',
              },
            ],
          }
        : null,
    [data],
  );

  function applyRange(e) {
    e.preventDefault();
    setApplied({ from: fromInput, until: untilInput });
    setRevision((r) => r + 1);
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>{t('Clinic operations')}</p>
        <h2>{t('Clinic dashboard and analytics')}</h2>
        <span>
          {ar
            ? 'قارن عدد الزيارات بالمبالغ المحصّلة خلال الفترة المحددة.'
            : 'Compare scheduled visits and payments collected in the selected period.'}
        </span>
      </section>

      <form className="workspace-filters" onSubmit={applyRange}>
        <label>
          {t('From date')}{' '}
          <input
            type="date"
            value={fromInput || data?.fromDate || ''}
            onChange={(e) => setFromInput(e.target.value)}
          />
        </label>
        <label>
          {t('Until date')}{' '}
          <input
            type="date"
            value={untilInput || data?.untilDate || ''}
            onChange={(e) => setUntilInput(e.target.value)}
          />
        </label>
        <Button type="submit">{t('Apply range')}</Button>
        <Button variant="secondary" type="button" onClick={() => setRevision((r) => r + 1)}>
          {t('Refresh dashboard')}
        </Button>
      </form>

      {dashboard.loading && <p role="status">{t('Loading dashboard metrics…')}</p>}
      {dashboard.error && <p role="alert">{dashboard.error}</p>}

      {data && (
        <>
          <div className={styles.metrics}>
            <MetricTile
              detail={t('Active profiles')}
              label={t('Total patients')}
              value={data.totalPatients}
            />
            <MetricTile
              detail={t('Active and approved')}
              label={t('Approved doctors')}
              value={data.approvedDoctors}
            />
            <MetricTile
              detail={t('Active staff')}
              label={t('Receptionists')}
              value={data.activeReceptionists}
            />
            <MetricTile
              detail={`${t('Clinic date')} (${data.timeZoneId})`}
              label={t("Today's appointments")}
              value={data.todaysAppointments}
            />
            <MetricTile
              detail={t('Selected range')}
              label={t('Completed consultations')}
              value={data.completedConsultations}
            />
            <MetricTile
              detail={t('Selected range')}
              label={t('Cancelled appointments')}
              value={data.cancelledAppointments}
            />
            <MetricTile detail={t('Selected range')} label={t('No-shows')} value={data.noShows} />
            <MetricTile
              detail={t('Actual recorded payments')}
              label={t('Total recorded payments')}
              value={`${data.totalRecordedPayments.toFixed(2)} ${data.currency}`}
            />
            <MetricTile
              detail={t('Completed charges minus payments')}
              label={t('Outstanding balances')}
              value={`${data.outstandingBalances.toFixed(2)} ${data.currency}`}
            />
          </div>

          <div className={styles.charts}>
            <Card title={t('Appointments over time')}>
              {data.appointmentsOverTime.length === 0 ? (
                <p>No appointments in this date range.</p>
              ) : (
                <ChartCanvas
                  data={appointmentsChart}
                  label="Appointments over time chart"
                  type="line"
                />
              )}
            </Card>
            <Card title={t('Appointment status distribution')}>
              {data.statusDistribution.length === 0 ? (
                <p>No appointment statuses in this date range.</p>
              ) : (
                <ChartCanvas
                  data={statusChart}
                  label="Appointment status distribution chart"
                  type="bar"
                />
              )}
            </Card>
            <Card title={t('Recorded payments over time')}>
              {data.paymentsOverTime.length === 0 ? (
                <p>No recorded payments in this date range.</p>
              ) : (
                <ChartCanvas
                  data={paymentsChart}
                  label="Recorded payments over time chart"
                  type="bar"
                />
              )}
            </Card>
          </div>
        </>
      )}

      <div className={styles.links}>
        <Link to="/workspace/manager/managerSchedule">
          <Card className={styles.linkCard}>
            <CalendarClock aria-hidden="true" size={22} />
            <strong>{t('Review schedule impact')}</strong>
            <span>{t('Refresh changed affected lists before a decision.')}</span>
            <ArrowRight aria-hidden="true" size={18} />
          </Card>
        </Link>
        <Link to="/workspace/manager/finance">
          <Card className={styles.linkCard}>
            <ChartNoAxesCombined aria-hidden="true" size={22} />
            <strong>{t('Review financials')}</strong>
            <span>{t('Manage completed appointment charges and payments.')}</span>
            <ArrowRight aria-hidden="true" size={18} />
          </Card>
        </Link>
        <Link to="/workspace/manager/contact">
          <Card className={styles.linkCard}>
            <MessagesSquare aria-hidden="true" size={22} />
            <strong>{t('Resolve contact work')}</strong>
            <span>{t('A delivery attempt is not patient agreement.')}</span>
            <ArrowRight aria-hidden="true" size={18} />
          </Card>
        </Link>
      </div>
    </div>
  );
}
