import { useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Button, Card } from '@/components/ui/index.js';

export default function ClinicAssistant({ onClose }) {
  const { request } = useAuth();
  const [question, setQuestion] = useState('');
  const [messages, setMessages] = useState([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  async function ask(e) {
    e.preventDefault();
    const trimmed = question.trim();
    if (!trimmed || busy) return;
    setBusy(true);
    setError('');
    setMessages((prev) => [...prev, { role: 'user', text: trimmed }]);
    setQuestion('');
    try {
      const reply = await request('/assistant/ask', {
        method: 'POST',
        body: { message: trimmed },
      });
      setMessages((prev) => [
        ...prev,
        {
          role: 'assistant',
          text: reply.answer,
          mode: reply.mode,
          isFallback: reply.isFallback,
          refused: reply.refused,
          disclaimer: reply.disclaimer,
        },
      ]);
    } catch (err) {
      setError(err.message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <Card title="Clinic assistant">
      <div className="d-flex justify-content-between align-items-start gap-2 mb-2">
        <small>
          Informational guide only. Cannot diagnose, prescribe, access private medical records, or
          book/cancel/reschedule appointments.
        </small>
        {onClose && (
          <Button type="button" variant="secondary" onClick={onClose}>
            Close assistant
          </Button>
        )}
      </div>

      <div className="d-grid gap-2 mb-3">
        {messages.length === 0 && (
          <p>
            Ask about specialties, approved doctors, booking steps, or cancellation and rescheduling
            policies.
          </p>
        )}
        {messages.map((m, i) => (
          <div
            key={i}
            className="p-2 border rounded"
            style={{ background: m.role === 'user' ? 'rgba(15, 118, 110, 0.08)' : 'transparent' }}
          >
            <strong>{m.role === 'user' ? 'You' : 'Assistant'}</strong>
            {m.role === 'assistant' && (
              <span className="ms-2 badge text-bg-secondary">
                {m.refused
                  ? 'Safety boundary'
                  : m.isFallback
                    ? 'FAQ fallback mode active'
                    : m.mode}
              </span>
            )}
            <p className="mb-1 mt-1">{m.text}</p>
            {m.disclaimer && <small className="text-muted">{m.disclaimer}</small>}
          </div>
        ))}
      </div>

      {busy && <p role="status">Thinking…</p>}
      {error && <p role="alert">{error}</p>}

      <form className="d-flex gap-2" onSubmit={ask}>
        <label className="visually-hidden" htmlFor="assistant-question">
          Ask clinic assistant
        </label>
        <input
          id="assistant-question"
          className="form-control"
          maxLength={500}
          placeholder="Ask about specialties, doctors, booking, or policies…"
          value={question}
          onChange={(e) => setQuestion(e.target.value)}
        />
        <Button type="submit" disabled={busy || !question.trim()}>
          Ask
        </Button>
      </form>
    </Card>
  );
}
