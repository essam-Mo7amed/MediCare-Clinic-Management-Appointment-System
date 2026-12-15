import { useState } from 'react';
import { Eye, EyeOff, Sparkles } from 'lucide-react';
import { Button, Form } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';
import { useToast } from '@/hooks/useToast.js';
import AuthArtPanel from './AuthArtPanel.jsx';
import ProfileCompletionDialog from './ProfileCompletionDialog.jsx';
import styles from './AuthScreen.module.css';
import { useSearchParams } from 'react-router-dom';

const modes = [
  { id: 'signin', label: 'Sign in' },
  { id: 'create', label: 'Create account' },
  { id: 'recover', label: 'Recover access' },
];

export default function AuthScreen() {
  const [searchParams] = useSearchParams();
  const [mode, setMode] = useState(searchParams.get('mode') === 'recover' ? 'recover' : 'signin');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [errors, setErrors] = useState({});
  const [profilePrompt, setProfilePrompt] = useState(false);
  const { showToast } = useToast();
  const recovering = mode === 'recover';
  const creating = mode === 'create';

  function switchMode(nextMode) {
    setMode(nextMode);
    setErrors({});
    setPassword('');
  }

  function submit(event) {
    event.preventDefault();
    const nextErrors = {};
    if (!email.trim()) nextErrors.email = 'Enter your email address.';
    else if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim()))
      nextErrors.email = 'Enter a valid email address.';
    if (!recovering && !password) nextErrors.password = 'Enter your password.';
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;

    if (recovering) {
      showToast(
        'If an account is eligible, recovery instructions would be sent. This response does not confirm whether an account exists. No message was sent.',
        'info',
      );
    } else if (creating) {
      setProfilePrompt(true);
    } else {
      showToast('Sign-in is simulated only. No account was authenticated.', 'info');
    }
  }

  function completeProfile() {
    setProfilePrompt(false);
    showToast('Profile completion is simulated only. No account or profile was saved.', 'success');
  }

  return (
    <div className={styles.screen}>
      <AuthArtPanel />
      <section aria-labelledby="auth-title" className={styles.formSide}>
        <div className={styles.formCard}>
          <span className={styles.welcome}>
            <Sparkles aria-hidden="true" size={16} /> Welcome to MediCare
          </span>
          <h1 id="auth-title">
            {recovering
              ? 'Recover access'
              : creating
                ? 'Create your account'
                : 'Good to see you again.'}
          </h1>
          <p className={styles.subtitle}>
            {recovering
              ? 'Enter your email for a generic recovery response.'
              : 'Your care details, all in one calm place.'}
          </p>
          <div aria-label="Account access options" className={styles.segmented} role="group">
            {modes.map((item) => (
              <button
                aria-pressed={mode === item.id}
                className={mode === item.id ? styles.segmentActive : ''}
                key={item.id}
                onClick={() => switchMode(item.id)}
                type="button"
              >
                {item.label}
              </button>
            ))}
          </div>
          <Form className={styles.form} noValidate onSubmit={submit}>
            <FormField error={errors.email} id="auth-email" label="Email" required>
              <Form.Control
                aria-describedby={errors.email ? 'auth-email-error' : undefined}
                aria-invalid={Boolean(errors.email)}
                autoComplete="email"
                onChange={(event) => setEmail(event.target.value)}
                placeholder="you@example.com"
                type="email"
                value={email}
              />
            </FormField>
            {!recovering && (
              <FormField error={errors.password} id="auth-password" label="Password" required>
                <div className={styles.passwordWrap}>
                  <Form.Control
                    aria-describedby={errors.password ? 'auth-password-error' : undefined}
                    aria-invalid={Boolean(errors.password)}
                    autoComplete={creating ? 'new-password' : 'current-password'}
                    onChange={(event) => setPassword(event.target.value)}
                    type={showPassword ? 'text' : 'password'}
                    value={password}
                  />
                  <button
                    aria-label={showPassword ? 'Hide password' : 'Show password'}
                    aria-pressed={showPassword}
                    className={styles.showPassword}
                    onClick={() => setShowPassword((value) => !value)}
                    type="button"
                  >
                    {showPassword ? (
                      <EyeOff aria-hidden="true" size={18} />
                    ) : (
                      <Eye aria-hidden="true" size={18} />
                    )}
                  </button>
                </div>
              </FormField>
            )}
            <Button className={styles.submit} type="submit" variant="primary">
              {recovering ? 'Continue' : creating ? 'Create account' : 'Sign in'}
            </Button>
          </Form>
          {!recovering && (
            <button
              className={styles.recoverLink}
              onClick={() => switchMode('recover')}
              type="button"
            >
              Forgot password?
            </button>
          )}
          {recovering && (
            <p className={styles.genericHelp}>
              The response is the same whether an account exists or not. No recovery message or
              token is issued.
            </p>
          )}
          <p className={styles.disclosure}>
            This access screen is simulated. No sign-in, registration, or recovery service is
            connected.
          </p>
        </div>
      </section>
      <ProfileCompletionDialog
        onHide={() => setProfilePrompt(false)}
        onSave={completeProfile}
        show={profilePrompt}
      />
    </div>
  );
}
