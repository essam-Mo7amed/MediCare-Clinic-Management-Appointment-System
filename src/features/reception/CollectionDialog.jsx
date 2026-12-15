import { useEffect, useRef, useState } from 'react';
import { Form, Modal } from 'react-bootstrap';
import { useDemo } from '@/app/DemoProvider.jsx';
import { canRecordCollection, canRecordRefund } from '@/logic/finance.js';
import FormField from '@/components/ui/FormField.jsx';
import { Button } from '@/components/ui/index.js';
import { useToast } from '@/hooks/useToast.js';
import styles from './CollectionDialog.module.css';

export default function CollectionDialog({ mode = 'collection', onHide, show }) {
  const [amount, setAmount] = useState('');
  const [method, setMethod] = useState('');
  const [reason, setReason] = useState('');
  const [errors, setErrors] = useState({});
  const { finance, recordCollection, recordRefund } = useDemo();
  const { showToast } = useToast();
  const submitLock = useRef(false);
  const isRefund = mode === 'refund';

  useEffect(() => {
    if (show) submitLock.current = false;
  }, [show]);

  function submit(event) {
    event.preventDefault();
    if (submitLock.current) return;
    const value = Number(amount);
    const nextErrors = {};
    if (isRefund) {
      if (!canRecordRefund(value, finance)) nextErrors.amount = 'Refund must be positive and cannot exceed net collected.';
      if (!reason.trim()) nextErrors.reason = 'Enter a reason for this manager adjustment.';
    } else {
      if (!canRecordCollection(value, finance)) nextErrors.amount = 'Collection must be positive and cannot exceed the remaining charge.';
      if (!method.trim()) nextErrors.method = 'Enter a method label.';
    }
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;
    submitLock.current = true;
    const entry = {
      amount: value,
      occurredAt: 'Example date',
      ...(isRefund ? { reason: reason.trim() } : { method: method.trim() }),
    };
    if (isRefund) recordRefund(entry);
    else recordCollection(entry);
    onHide();
    showToast(isRefund ? 'Adjustment simulated. No transaction was processed.' : 'Collection simulated. No payment was processed.', 'success');
  }

  return (
    <Modal aria-describedby="collection-description" aria-labelledby="collection-title" centered onHide={onHide} show={show}>
      <Form noValidate onSubmit={submit}>
        <Modal.Header closeButton><Modal.Title id="collection-title">{isRefund ? 'Refund or adjustment' : 'Record manual collection'}</Modal.Title></Modal.Header>
        <Modal.Body>
          <p id="collection-description">{isRefund ? 'Manager action only. Keep the original entry and enter a reason.' : 'Positive partial or full collections only. This interface does not process a payment.'}</p>
          <FormField error={errors.amount} id="collection-amount" label={isRefund ? 'Refund amount (EGP example)' : 'Amount (EGP example)'} required>
            <Form.Control aria-invalid={Boolean(errors.amount)} min="0.01" onChange={(event) => setAmount(event.target.value)} step="0.01" type="number" value={amount} />
          </FormField>
          {isRefund ? (
            <FormField error={errors.reason} id="refund-reason" label="Reason" required>
              <Form.Control aria-invalid={Boolean(errors.reason)} onChange={(event) => setReason(event.target.value)} rows={3} as="textarea" value={reason} />
            </FormField>
          ) : (
            <FormField error={errors.method} id="collection-method" label="Method label" required>
              <Form.Control aria-invalid={Boolean(errors.method)} onChange={(event) => setMethod(event.target.value)} value={method} />
            </FormField>
          )}
          {errors.amount && <p className={styles.context}>Current charge {finance.charge} EGP · net collected {finance.collection - finance.refund} EGP.</p>}
        </Modal.Body>
        <Modal.Footer>
          <Button onClick={onHide} variant="secondary">Cancel</Button>
          <Button type="submit" variant={isRefund ? 'danger' : 'primary'}>{isRefund ? 'Apply adjustment' : 'Record in demo'}</Button>
        </Modal.Footer>
      </Form>
    </Modal>
  );
}
