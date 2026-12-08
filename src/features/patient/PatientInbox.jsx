import { useState } from 'react';
import { Bell, MailCheck } from 'lucide-react';
import { Button, Card, StatusBadge } from '@/components/ui/index.js';
import { useDemo } from '@/app/DemoProvider.jsx';
import styles from './PatientInbox.module.css';

export default function PatientInbox() {
  const { data } = useDemo();
  const [readItems, setReadItems] = useState([]);

  function markRead(index) {
    setReadItems((current) => (current.includes(index) ? current : [...current, index]));
  }

  return (
    <div className={styles.page}>
      <section className={styles.intro}>
        <p>Inbox</p>
        <h2>Updates that help you stay in the loop.</h2>
        <span>These examples are local only. No email or text message is sent.</span>
      </section>
      <div className={styles.list}>
        {data.inbox.map((item, index) => {
          const isRead = readItems.includes(index);
          const status = isRead ? 'Completed' : item.state.split('·')[0].trim();
          return (
            <Card
              className={`${styles.item} ${isRead ? styles.read : ''}`}
              key={`${item.title}-${index}`}
            >
              <span className={styles.icon}>
                {isRead ? (
                  <MailCheck aria-hidden="true" size={21} />
                ) : (
                  <Bell aria-hidden="true" size={21} />
                )}
              </span>
              <div className={styles.copy}>
                <div className={styles.titleRow}>
                  <h3>{item.title}</h3>
                  <StatusBadge status={status} />
                </div>
                <p>{item.detail}</p>
              </div>
              {!isRead && (
                <Button onClick={() => markRead(index)} variant="quiet">
                  Mark read
                </Button>
              )}
            </Card>
          );
        })}
      </div>
      <p className={styles.note}>
        A provider accepting a request would not mean a message was delivered or read. Failed
        delivery does not undo an appointment.
      </p>
    </div>
  );
}
