import { useState } from 'react';
import { Form } from 'react-bootstrap';
import { Button, Card } from '@/components/ui/index.js';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import styles from './ManagerReports.module.css';

const reportRows = [
  { measure: 'Patient-requested cancellation', numerator: 7, denominator: 198 },
  { measure: 'Clinic cancellation', numerator: 4, denominator: 198 },
  { measure: 'No-show', numerator: 0, denominator: 0 },
];

export default function ManagerReports() {
  const [period, setPeriod] = useState('current');
  const [dimension, setDimension] = useState('all');
  const { showToast } = useToast();
  const filters = `${period === 'current' ? 'Current month' : 'Previous month'} · ${dimension === 'all' ? 'All doctors' : dimension}`;

  function exportReport(format) {
    showToast(`${format} export simulated with ${filters}. No file was generated.`, 'info');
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
        <Button onClick={() => showToast(`Filters applied to the synthetic preview: ${filters}.`, 'success')} variant="primary">Apply filters</Button>
      </Card>
      <Card className={styles.report} title="Current-state preview">
        {/* Keep the scroll region keyboard-focusable so its table can be navigated on narrow screens. */}
        {/* eslint-disable-next-line jsx-a11y/no-noninteractive-tabindex */}
        <div aria-label="Scrollable synthetic report table" className={styles.tableRegion} role="region" tabIndex={0}>
          <table>
            <thead><tr><th scope="col">Measure</th><th scope="col">Numerator</th><th scope="col">Denominator</th><th scope="col">Rate</th></tr></thead>
            <tbody>{reportRows.map((row) => <tr key={row.measure}><th scope="row">{row.measure}</th><td>{row.numerator}</td><td>{row.denominator}</td><td>{row.denominator === 0 ? 'N/A (zero denominator)' : `${((row.numerator / row.denominator) * 100).toFixed(1)}%`}</td></tr>)}</tbody>
          </table>
        </div>
        <p className={styles.summary}>Rescheduled appointments count once at current scheduled time. No-show denominator: completed + no-show + arrived-but-not-seen. These synthetic values imply no performance claim.</p>
        <div aria-label="Synthetic completed visits: 18; no-show: 2; clinic cancellations: 1" className={styles.chart} role="img">
          <div><span>Completed · 18</span><i style={{ '--bar-width': '86%' }} /></div>
          <div><span>No-show · 2</span><i style={{ '--bar-width': '18%' }} /></div>
          <div><span>Clinic cancelled · 1</span><i style={{ '--bar-width': '10%' }} /></div>
        </div>
        <div className={styles.actions}><Button onClick={() => exportReport('PDF')} variant="primary">Simulate PDF export</Button><Button onClick={() => exportReport('Excel')} variant="secondary">Simulate Excel export</Button></div>
        <p className={styles.notice}>Exports are local simulations. No clinical notes are included and no file is generated.</p>
      </Card>
    </div>
  );
}
