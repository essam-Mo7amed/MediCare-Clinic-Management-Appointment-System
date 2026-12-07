import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { useDemo } from '@/app/DemoProvider.jsx';
import { useToast } from '@/hooks/useToast.js';
import styles from './ManagerStaffAdmin.module.css';

export default function ManagerStaffAdmin() {
  const { data } = useDemo();
  const { showToast } = useToast();
  return (
    <Card className={styles.card} title="Staff and doctor administration">
      <p className={styles.note}>Only the four supported roles are available. Removing the last active Manager is guarded.</p>
      <div className={styles.list}>
        {data.staffActions.map((item) => (
          <div className={styles.row} key={item.title}>
            <div><h3>{item.title}</h3><p>{item.detail}</p></div>
            <div><StatusBadge status="Pending" /><Button onClick={() => showToast(`${item.action} shown only. No account or profile changed.`, 'info')} variant="secondary">{item.action}</Button></div>
          </div>
        ))}
      </div>
    </Card>
  );
}
