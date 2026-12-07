import { cloneElement } from 'react';
import { AlertCircle } from 'lucide-react';
import { Form } from 'react-bootstrap';
import styles from './FormField.module.css';

export default function FormField({ children, error, id, label, required, hint }) {
  const errorId = `${id}-error`;
  const hintId = hint ? `${id}-hint` : undefined;
  const describedBy = [hintId, error ? errorId : null].filter(Boolean).join(' ') || undefined;

  return (
    <Form.Group className={styles.field} controlId={id}>
      <Form.Label>
        {label}{' '}
        {required && (
          <span aria-hidden="true" className={styles.required}>
            *
          </span>
        )}
      </Form.Label>
      {children &&
        cloneElement(children, {
          'aria-describedby': describedBy,
          'aria-invalid': Boolean(error),
          'aria-required': required || undefined,
        })}
      {hint && (
        <Form.Text className={styles.hint} id={hintId}>
          {hint}
        </Form.Text>
      )}
      {error && (
        <Form.Text className={styles.error} id={errorId} role="alert">
          <AlertCircle aria-hidden="true" size={15} /> {error}
        </Form.Text>
      )}
    </Form.Group>
  );
}
