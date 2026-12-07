import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Button, Card } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import { formatReportRate } from '@/logic/reporting.js';
import styles from './ManagerReports.module.css';

export default function ManagerReports() {
  const [period, setPeriod] = useState('current');
  const [dimension, setDimension] = useState('all');
  const [applied, setApplied] = useState({ period: 'current', dimension: 'all' });
  const { data } = useDemo();
  const { showToast } = useToast();
  const filters = `${applied.period === 'current' ? 'Current month' : 'Previous month'} · ${applied.dimension === 'all' ? 'All doctors' : applied.dimension}`;
  const report = data.reports[applied.period][applied.dimension];

  function exportReport(format) {
    showToast(`${format} export simulated with ${filters}. No file was generated.`, 'info');
  }

  function applyFilters() {
    setApplied({ period, dimension });
    showToast(`Filters applied to the synthetic preview: ${period === 'current' ? 'Current month' : 'Previous month'} · ${dimension === 'all' ? 'All doctors' : dimension}.`, 'success');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Reports and exports</p>
        <h2>Read the measure, not just the number.</h2>
        <span>Current-state examples include numerator, denominator, and zero-denominator handling.</span>
      </section>
      <Card className={styles.filters} title="Report filters">
        <Form.Group controlId="report-period"><Form.Label>Period</Form.Label><Form.Select onChange={(event) => setPeriod(event.target.value)} value={period}><option value="current">Current month</option><option value="previous">Previous month</option></Form.Select></Form.Group>
        <FormField id="report-dimension" label="Dimension">
          <Form.Select onChange={(event) => setDimension(event.target.value)} value={dimension}><option value="all">All doctors</option><option value="Cardiology">Cardiology</option><option value="Dermatology">Dermatology</option></Form.Select>
        </FormField>
        <Button onClick={applyFilters} variant="primary">Apply filters</Button>
      </Card>
      <Card className={styles.report} title="Report preview">
        <p className={styles.summary}>Showing {filters.toLowerCase()} synthetic data.</p>
        {/* Keep the scroll region keyboard-focusable so its table can be navigated on narrow screens. */}
        {/* eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
        <div aria-label="Scrollable synthetic report table" className={styles.tableRegion} role="region" tabIndex={0}>
          <table>
            <thead><tr><th scope="col">Measure</th><th scope="col">Numerator</th><th scope="col">Denominator</th><th scope="col">Rate</th></tr></thead>
            <tbody>{report.rows.map((row) => <tr key={row.measure}><th scope="row">{row.measure}</th><td>{row.numerator}</td><td>{row.denominator}</td><td>{formatReportRate(row.numerator, row.denominator)}</td></tr>)}</tbody>
          </table>
        </div>
        <p className={styles.summary}>Rescheduled appointments count once at current scheduled time. No-show denominator: completed + no-show + arrived-but-not-seen. These synthetic values imply no performance claim.</p>
        <div aria-label={report.chart.map((row) => `${row.label}: ${row.count}`).join('; ')} className={styles.chart} role="img">
          {report.chart.map((row) => <div key={row.label}><span>{row.label} · {row.count}</span><i style={{ '--bar-width': `${row.barWidth}%` }} /></div>)}
        </div>
        <div className={styles.actions}><Button onClick={() => exportReport('PDF')} variant="primary">Simulate PDF export</Button><Button onClick={() => exportReport('Excel')} variant="secondary">Simulate Excel export</Button></div>
        <p className={styles.notice}>Exports are local simulations. No clinical notes are included and no file is generated.</p>
      </Card>
    </div>
  );
}
