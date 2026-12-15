import { useEffect, useRef, useState } from 'react';
import { Bot, RotateCcw, Send, Sparkles, UserRound } from 'lucide-react';
import { useAuth } from '@/app/AuthProvider.jsx';
import { useToast } from '@/hooks/useToast.js';
import { Button, Card, EmptyState } from '@/components/ui/index.js';
import { apiRoutes } from '@/logic/api.js';
import styles from './ClinicAssistant.module.css';

const suggestedPrompts = [
  'How do I find a doctor?',
  'How can I book an appointment?',
  'What is the cancellation policy?',
  'How do I view my upcoming appointments?',
];

export default function ClinicAssistant({ onClose }) {
  const { request } = useAuth();
  const { showToast } = useToast();
  const [question, setQuestion] = useState('');
  const [messages, setMessages] = useState([]);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [retryMessage, setRetryMessage] = useState('');
  const conversationRef = useRef(0);
  const controllerRef = useRef(null);
  const inputRef = useRef(null);
  const threadRef = useRef(null);

  useEffect(() => {
    threadRef.current?.scrollTo({ top: threadRef.current.scrollHeight, behavior: 'smooth' });
  }, [messages, busy]);

  useEffect(
    () => () => {
      controllerRef.current?.abort();
    },
    [],
  );

  async function ask(message, { addUserMessage = true } = {}) {
    const trimmed = message.trim();
    if (!trimmed || busy) return;
    const currentConversation = conversationRef.current;
    const controller = new AbortController();
    controllerRef.current = controller;
    setBusy(true);
    setError('');
    setRetryMessage(trimmed);
    if (addUserMessage) {
      setMessages((prev) => [...prev, { id: crypto.randomUUID(), role: 'user', text: trimmed }]);
      setQuestion('');
    }
    try {
      const reply = await request(apiRoutes.assistant.ask, {
        method: 'POST',
        body: { message: trimmed },
        signal: controller.signal,
      });
      if (currentConversation !== conversationRef.current) return;
      setMessages((prev) => [
        ...prev,
        {
          id: crypto.randomUUID(),
          role: 'assistant',
          text: reply.answer,
          mode: reply.mode,
          isFallback: reply.isFallback,
          refused: reply.refused,
          disclaimer: reply.disclaimer,
        },
      ]);
    } catch (err) {
      if (err.name !== 'AbortError' && currentConversation === conversationRef.current) {
        setError(err.message);
        showToast(err.message, 'error');
      }
    } finally {
      if (currentConversation === conversationRef.current) setBusy(false);
    }
  }

  function submit(event) {
    event.preventDefault();
    ask(question);
  }

  function startNewConversation() {
    conversationRef.current += 1;
    controllerRef.current?.abort();
    controllerRef.current = null;
    setMessages([]);
    setQuestion('');
    setBusy(false);
    setError('');
    setRetryMessage('');
    inputRef.current?.focus();
    showToast('Conversation cleared.', 'success');
  }

  return (
    <section aria-labelledby="assistant-title" className={styles.page}>
      <header className={styles.heading}>
        <div>
          <p className={styles.eyebrow}>Clinic guide</p>
          <h2 className={styles.title} id="assistant-title">Clinic assistant</h2>
          <p className={styles.description}>
            Get help finding your way around the clinic and understanding appointment processes.
          </p>
        </div>
        <div className="d-flex flex-wrap gap-2">
          <Button onClick={startNewConversation} variant="secondary">
            <RotateCcw aria-hidden="true" size={16} /> New conversation
          </Button>
          {onClose && (
            <Button onClick={onClose} variant="quiet">
              Close
            </Button>
          )}
        </div>
      </header>

      <Card className={styles.card}>
        <div className={styles.notice}>
          <Sparkles aria-hidden="true" size={19} />
          <div>
            <strong>Informational support only</strong>
            <p>
              The assistant cannot diagnose, prescribe, access private medical records, or book,
              cancel, or reschedule appointments.
            </p>
          </div>
        </div>

        <div aria-live="polite" aria-relevant="additions text" className={styles.thread} ref={threadRef} role="log">
          {messages.length === 0 ? (
            <div className={styles.empty}>
              <EmptyState
                description="Ask about clinic navigation, doctor discovery, booking steps, or appointment policies."
                icon={Bot}
                title="How can we help?"
              />
              <div aria-label="Suggested questions" className={styles.suggestions}>
                {suggestedPrompts.map((prompt) => (
                  <button
                    className={styles.suggestion}
                    disabled={busy}
                    key={prompt}
                    onClick={() => ask(prompt)}
                    type="button"
                  >
                    {prompt}
                  </button>
                ))}
              </div>
            </div>
          ) : (
            messages.map((message) => {
              const isUser = message.role === 'user';
              const Icon = isUser ? UserRound : Bot;
              return (
                <article
                  className={`${styles.message} ${isUser ? styles.userMessage : styles.assistantMessage}`}
                  key={message.id}
                >
                  <div className={styles.messageMeta}>
                    <Icon aria-hidden="true" size={15} />
                    <span>{isUser ? 'You' : 'Clinic assistant'}</span>
                    {!isUser && (
                      <span className="badge text-bg-secondary">
                        {message.refused
                          ? 'Safety boundary'
                          : message.isFallback
                            ? 'Clinic FAQ'
                            : message.mode}
                      </span>
                    )}
                  </div>
                  <p className={styles.messageText}>{message.text}</p>
                  {message.disclaimer && <p className={styles.disclaimer}>{message.disclaimer}</p>}
                </article>
              );
            })
          )}
          {busy && (
            <div aria-label="Assistant is responding" className={styles.typing} role="status">
              <span>Assistant is thinking</span>
              <span aria-hidden="true" className={styles.typingDots}>
                <span />
                <span />
                <span />
              </span>
            </div>
          )}
        </div>

        {error && (
          <div className={styles.error} role="alert">
            <span>{error}</span>
            <Button disabled={busy || !retryMessage} onClick={() => ask(retryMessage, { addUserMessage: false })}>
              Retry
            </Button>
          </div>
        )}

        <form className={styles.composer} onSubmit={submit}>
          <div className={styles.inputGroup}>
            <label className={styles.inputLabel} htmlFor="assistant-question">
              Your question
            </label>
            <textarea
              className={styles.input}
              id="assistant-question"
              maxLength={500}
              onChange={(event) => setQuestion(event.target.value)}
              placeholder="Ask about clinic services or appointment steps…"
              ref={inputRef}
              required
              rows={2}
              value={question}
            />
          </div>
          <Button disabled={busy || !question.trim()} type="submit" variant="primary">
            <Send aria-hidden="true" size={16} /> Send
          </Button>
        </form>

        <div className={styles.footer}>
          <span>Do not share passwords, payment details, or sensitive medical information.</span>
          <span>{question.length}/500</span>
        </div>
      </Card>
    </section>
  );
}
