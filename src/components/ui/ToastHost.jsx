import { Toast, ToastContainer } from 'react-bootstrap';
import { useToast } from '@/hooks/useToast.js';
import styles from './ToastHost.module.css';

const headings = { success: 'Complete', error: 'Needs attention', info: 'Update' };
const toneClasses = { success: styles.success, error: styles.error, info: styles.info };

export default function ToastHost() {
  const { dismissToast, toasts } = useToast();

  return (
    <ToastContainer
      aria-live="polite"
      className={styles.host}
      containerPosition="fixed"
      position="top-end"
    >
      {toasts.map((toast) => (
        <Toast
          autohide
          className={`${styles.toast} ${toneClasses[toast.tone] ?? styles.info}`}
          delay={5000}
          key={toast.id}
          onClose={() => dismissToast(toast.id)}
          role="status"
          show
        >
          <Toast.Header closeButton>
            <strong className={styles.heading}>{headings[toast.tone] ?? headings.info}</strong>
          </Toast.Header>
          <Toast.Body>{toast.message}</Toast.Body>
        </Toast>
      ))}
    </ToastContainer>
  );
}
