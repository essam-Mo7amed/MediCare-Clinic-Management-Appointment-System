import styles from './Button.module.css';

const variants = {
  primary: styles.primary,
  secondary: styles.secondary,
  danger: styles.danger,
  quiet: styles.quiet,
};

export default function Button({
  children,
  className = '',
  disabled = false,
  onClick,
  type = 'button',
  variant = 'secondary',
}) {
  return (
    <button
      className={`${styles.button} ${variants[variant] ?? variants.secondary} ${className}`}
      disabled={disabled}
      onClick={onClick}
      type={type}
    >
      {children}
    </button>
  );
}
