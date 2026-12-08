import styles from './Card.module.css';

export default function Card({
  actions,
  as: Element = 'section',
  children,
  className = '',
  title,
}) {
  return (
    <Element className={`${styles.card} ${className}`}>
      {title && (
        <div className={styles.header}>
          <h2>{title}</h2>
          {actions}
        </div>
      )}
      {children}
    </Element>
  );
}
