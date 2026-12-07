import { Placeholder } from 'react-bootstrap';
import styles from './Skeleton.module.css';

export default function Skeleton({ lines = 3, title = false }) {
  return (
    <div aria-busy="true" aria-label="Loading content" className={styles.skeleton} role="status">
      <span className="visually-hidden">Loading content</span>
      <Placeholder animation="glow" as="div" className={styles.lines}>
        {title && <Placeholder as="span" className={`${styles.line} ${styles.title}`} />}
        {Array.from({ length: lines }, (_, index) => (
          <Placeholder
            as="span"
            className={`${styles.line} ${index === lines - 1 ? styles.short : ''}`}
            key={index}
          />
        ))}
      </Placeholder>
    </div>
  );
}
