import { useLanguage } from '@/app/language.js';
import LanguageToggle from '@/components/layout/LanguageToggle.jsx';
import { useState } from 'react';
import { Link, Navigate, useLocation } from 'react-router-dom';
import { Button, Form } from 'react-bootstrap';
import FormField from '@/components/ui/FormField.jsx';
import { useAuth } from '@/app/AuthProvider.jsx';
import { findRole } from '@/app/roles.js';
import { api } from '@/logic/api.js';
import { recoveryStep, registrationError } from '@/logic/access.js';
import { useResource } from '@/hooks/useResource.js';
import AuthArtPanel from './AuthArtPanel.jsx';
import styles from './AuthScreen.module.css';

const modes = { signin: 'Sign in', create: 'Create account', recover: 'Recover access' };
export default function AuthScreen() {
  const { t } = useLanguage();
  const { state } = useLocation();
  const { session, expired, login } = useAuth();
  const [mode, setMode] = useState('signin');
  const [kind, setKind] = useState('Patient');
  const [email, setEmail] = useState('');
  const [recovery, setRecovery] = useState(null);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const creating = mode === 'create',
    recovering = mode === 'recover',
    doctor = creating && kind === 'Doctor';
  const step = recoveryStep(recovery);
  const specialties = useResource(doctor ? '/Specializations' : null);
  if (session) {
    const role = findRole(
      session.roles.includes(state?.reviewRole) ? state.reviewRole : session.roles[0],
    );
    const page =
      role.id === state?.reviewRole && role.navigation.some((item) => item.id === state.reviewPage)
        ? state.reviewPage
        : role.firstPage;
    return <Navigate replace to={'/workspace/' + role.id + '/' + page} />;
  }
  function switchMode(next) {
    setMode(next);
    setRecovery(null);
    setMessage('');
    setError('');
  }
  const post = (action, body) => api('/Auth/' + action, { method: 'POST', body });
  async function submit(event) {
    event.preventDefault();
    if (busy) return;
    const data = Object.fromEntries(new FormData(event.currentTarget));
    setError('');
    setMessage('');
    setBusy(true);
    try {
      if (creating || (recovering && step === 'reset')) {
        const invalid = registrationError(data.password, data.confirmPassword);
        if (invalid) throw new Error(invalid);
      }
      if (mode === 'signin') await login(email.trim(), data.password);
      else if (creating) {
        const body = { ...data, email: email.trim() };
        if (doctor) body.specializationId = Number(body.specializationId);
        const result = await post(doctor ? 'apply-doctor' : 'register-patient', body);
        switchMode('signin');
        setMessage(result.message + ' Sign in when your account is ready.');
      } else if (step === 'request') {
        const result = await post('forgot-password', { email: email.trim() });
        setRecovery({ requestId: result.requestId });
        setMessage(result.message);
      } else if (step === 'verify') {
        const result = await post('verify-otp', { requestId: recovery.requestId, otp: data.otp });
        setRecovery({ requestId: result.requestId, resetProof: result.resetProof });
      } else {
        const result = await post('reset-password', {
          ...recovery,
          newPassword: data.password,
          confirmPassword: data.confirmPassword,
        });
        switchMode('signin');
        setMessage(result.message + ' Sign in with your new password.');
      }
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }
  async function resend() {
    setBusy(true);
    setError('');
    setMessage('');
    try {
      setMessage((await post('resend-otp', { requestId: recovery.requestId })).message);
    } catch (cause) {
      setError(cause.message);
    } finally {
      setBusy(false);
    }
  }
  function field(name, label, type = 'text', attrs = {}) {
    return (
      <FormField id={'auth-' + name} label={t(label)} required={attrs.required ?? true}>
        <Form.Control name={name} type={type} required {...attrs} />
      </FormField>
    );
  }
  return (
    <div className={styles.screen}>
      <AuthArtPanel />
      <section className={styles.formSide}>
        <div className={styles.formCard}>
          <div className="d-flex align-items-center justify-content-between gap-2">
            <Link to="/review">{t('Test guide')}</Link>
            <LanguageToggle />
          </div>
          <h1>{t(mode === 'signin' ? 'Good to see you again.' : modes[mode])}</h1>
          <div className={styles.segmented} aria-label="Account access options" role="group">
            {Object.entries(modes).map(([id, label]) => (
              <button
                key={id}
                type="button"
                disabled={busy}
                aria-pressed={mode === id}
                className={mode === id ? styles.segmentActive : ''}
                onClick={() => switchMode(id)}
              >
                {t(label)}
              </button>
            ))}
          </div>
          {expired && mode === 'signin' && (
            <p role="status">{t('Your session ended. Sign in again.')}</p>
          )}
          {message && <p role="status">{message}</p>}
          {error && <p role="alert">{error}</p>}
          <Form key={mode + step + kind} className={styles.form} onSubmit={submit}>
            {creating && (
              <FormField label={t('Account type')} id="auth-kind">
                <Form.Select value={kind} disabled={busy} onChange={(e) => setKind(e.target.value)}>
                  <option value="Patient">{t('Patient')}</option>
                  <option value="Doctor">{t('Doctor')}</option>
                </Form.Select>
              </FormField>
            )}
            {(!recovering || step === 'request') &&
              field('email', 'Email', 'email', {
                value: email,
                onChange: (e) => setEmail(e.target.value),
                autoComplete: 'email',
              })}
            {creating && (
              <>
                {field(doctor ? 'displayName' : 'fullName', doctor ? 'Display name' : 'Full name')}
                {field('phoneNumber', 'Phone number', 'tel')}
              </>
            )}
            {doctor && (
              <>
                {field('city', 'City (optional)', 'text', { required: false, maxLength: 100 })}
                <FormField label={t('Specialization')} id="auth-specialty" required>
                  <Form.Select required name="specializationId" defaultValue="">
                    <option value="">
                      {t(specialties.loading ? 'Loading…' : 'Choose a specialization')}
                    </option>
                    {specialties.data?.map((s) => (
                      <option key={s.specializationId} value={s.specializationId}>
                        {s.name}
                      </option>
                    ))}
                  </Form.Select>
                </FormField>
                {specialties.error && <p role="alert">{specialties.error}</p>}
              </>
            )}
            {(!recovering || step === 'reset') &&
              field('password', step === 'reset' ? 'New password' : 'Password', 'password', {
                autoComplete: mode === 'signin' ? 'current-password' : 'new-password',
              })}
            {(creating || step === 'reset') &&
              field('confirmPassword', 'Confirm password', 'password', {
                autoComplete: 'new-password',
              })}
            {recovering &&
              step === 'verify' &&
              field('otp', 'Verification code', 'text', {
                pattern: '[0-9]{6}',
                inputMode: 'numeric',
                autoComplete: 'one-time-code',
              })}
            <Button
              type="submit"
              className={styles.submit}
              disabled={busy || (doctor && !specialties.data?.length)}
            >
              {t(
                busy
                  ? 'Please wait…'
                  : recovering
                    ? { request: 'Request code', verify: 'Verify code', reset: 'Reset password' }[
                        step
                      ]
                    : creating
                      ? doctor
                        ? 'Submit application'
                        : 'Register patient'
                      : 'Sign in',
              )}
            </Button>
          </Form>
          {recovering && step === 'verify' && (
            <button className={styles.recoverLink} disabled={busy} onClick={resend}>
              {t('Resend code')}
            </button>
          )}
          {recovering && step !== 'request' && (
            <button
              className={styles.recoverLink}
              disabled={busy}
              onClick={() => switchMode('recover')}
            >
              {t('Start recovery again')}
            </button>
          )}
        </div>
      </section>
    </div>
  );
}
