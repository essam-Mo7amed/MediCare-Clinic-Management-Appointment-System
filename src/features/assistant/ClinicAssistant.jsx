import { useEffect, useRef, useState } from 'react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { Button, Card } from '@/components/ui/index.js';

const suggestions = {
  patient: [
    'When is my next visit?',
    'How do I reschedule my appointment?',
    'Where are my records?',
    'How do I pay?',
  ],
  doctor: ['How do I start a consultation?', 'How can I request leave?'],
  manager: ['How do I approve a doctor?', 'Where can I export reports?', 'How do I review leave?'],
  receptionist: [
    'How do I check in a patient?',
    'Where do I collect payment?',
    'How do I arrange a replacement?',
  ],
};

export default function ClinicAssistant({ role = 'patient', onClose }) {
  const { request } = useAuth();
  const [question, setQuestion] = useState('');
  const [messages, setMessages] = useState([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');

  const history = useRef(null);
  useEffect(() => {
    if (history.current) history.current.scrollTop = history.current.scrollHeight;
  }, [messages]);

  async function ask(prompt) {
    const trimmed = prompt.trim();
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

      <div className="d-flex flex-wrap gap-2 my-3">
        {[...suggestions[role], 'My OTP never arrived'].map((prompt) => (
          <button
            type="button"
            className="btn btn-sm btn-outline-primary rounded-pill"
            key={prompt}
            disabled={busy}
            onClick={() => ask(prompt)}
          >
            {prompt}
          </button>
        ))}
      </div>
      <div
        ref={history}
        role="log"
        aria-label="Conversation"
        className="d-grid gap-2 mb-3 overflow-auto"
        style={{ maxHeight: '40vh' }}
      >
        {messages.map((m, i) => (
          <div
            key={i}
            className="p-2 border rounded"
            style={{ background: m.role === 'user' ? 'rgba(15, 118, 110, 0.08)' : 'transparent' }}
          >
            <strong>{m.role === 'user' ? 'You' : 'Assistant'}</strong>
            {m.role === 'assistant' && (
              <span className="ms-2 badge text-bg-secondary">
                {m.refused ? 'Outside my scope' : m.isFallback ? 'Clinic guide' : m.mode}
              </span>
            )}
            <p className="mb-1 mt-1 text-break" style={{ whiteSpace: 'pre-line' }}>
              {m.text}
            </p>
          </div>
        ))}
      </div>

      {busy && <p role="status">Thinking...</p>}
      {error && <p role="alert">{error}</p>}

      <form
        className="d-flex gap-2"
        onSubmit={(event) => {
          event.preventDefault();
          ask(question);
        }}
      >
        <label className="visually-hidden" htmlFor="assistant-question">
          Ask clinic assistant
        </label>
        <input
          id="assistant-question"
          className="form-control"
          maxLength={500}
          placeholder="Ask about MediCare. Keep passwords and codes private."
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
