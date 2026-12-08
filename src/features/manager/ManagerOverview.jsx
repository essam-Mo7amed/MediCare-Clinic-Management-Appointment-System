import { ArrowRight, CalendarClock, ChartNoAxesCombined, MessagesSquare } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useDemo } from '@/app/DemoProvider.jsx';
import { Card, MetricTile } from '@/components/ui/index.js';
import styles from './ManagerOverview.module.css';

export default function ManagerOverview() {
  const { appointments, contacts } = useDemo();
  const confirmed = appointments.filter((item) => item.status === 'Confirmed').length;
  const waiting = appointments.filter((item) => item.status === 'Checked in').length;
  const openContacts = contacts.filter((item) => item.status !== 'Completed').length;

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Clinic operations</p>
        <h2>See the whole clinic day, clearly.</h2>
        <span>Operational decisions stay separate from clinical record access.</span>
      </section>
      <div className={styles.metrics}>
        <MetricTile detail="Synthetic current list" label="Confirmed appointments" value={confirmed} />
        <MetricTile detail="Scheduled-time order" label="Checked in" value={waiting} />
        <MetricTile detail="Until patient agreement" label="Open contact work" value={openContacts} />
      </div>
      <div className={styles.links}>
        <Link to="/workspace/manager/managerSchedule"><Card className={styles.linkCard}><CalendarClock aria-hidden="true" size={22} /><strong>Review schedule impact</strong><span>Refresh changed affected lists before a decision.</span><ArrowRight aria-hidden="true" size={18} /></Card></Link>
        <Link to="/workspace/manager/finance"><Card className={styles.linkCard}><ChartNoAxesCombined aria-hidden="true" size={22} /><strong>Review financials</strong><span>Separate charge, collection, refund, and balance.</span><ArrowRight aria-hidden="true" size={18} /></Card></Link>
        <Link to="/workspace/manager/contact"><Card className={styles.linkCard}><MessagesSquare aria-hidden="true" size={22} /><strong>Resolve contact work</strong><span>A delivery attempt is not patient agreement.</span><ArrowRight aria-hidden="true" size={18} /></Card></Link>
      </div>
    </div>
  );
}
