import { useNavigate } from 'react-router-dom';
import { KeyRound, LogOut, UserRound } from 'lucide-react';
import { Button, Card } from '@/components/ui/index.js';
import styles from './AccountProfile.module.css';

export default function AccountProfile({ role }) {
  const navigate = useNavigate();

  function signOut() {
    navigate('/');
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Account</p>
        <h2>Your MediCare account.</h2>
        <span>Review your signed-in role and access options.</span>
      </section>
      <Card className={styles.card} title="Account details">
        <dl className={styles.details}>
          <div>
            <dt><UserRound aria-hidden="true" size={16} /> Name</dt>
            <dd>{role?.label ?? 'User'} account</dd>
          </div>
          <div>
            <dt><KeyRound aria-hidden="true" size={16} /> Roles</dt>
            <dd>{role?.label ?? 'User'}</dd>
          </div>
        </dl>
        <div className={styles.actions}>
          <Button
            onClick={() => navigate('/workspace/patient/access?mode=recover')}
            variant="secondary"
          >
            Password recovery
          </Button>
          <Button onClick={signOut} variant="danger">
            <LogOut aria-hidden="true" size={16} /> Sign out
          </Button>
        </div>
      </Card>
    </div>
  );
}
