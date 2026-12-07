import styles from './MetricTile.module.css';

export default function MetricTile({ detail, label, value }) {
  return (
    <article className={styles.metric}>
      <strong>{value}</strong>
      <span>{label}</span>
      {detail && <small>{detail}</small>}
    </article>
  );
}
