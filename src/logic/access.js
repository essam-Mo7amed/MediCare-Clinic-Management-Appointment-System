import { roles } from '../app/roles.js';

export function identity(response, now = Date.now()) {
  let expires;
  try {
    const part = response.token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/');
    expires = JSON.parse(atob(part)).exp * 1000;
  } catch {
    throw new Error('The server returned an invalid session.');
  }
  const membership = roles
    .filter((role) => response.roles?.includes(role.label))
    .map((role) => role.id);
  if (!response.userId || !membership.length || !Number.isFinite(expires) || expires <= now)
    throw new Error('The session is expired or has no supported role.');
  return {
    id: response.userId,
    name: response.fullName,
    roles: membership,
    token: response.token,
    expires,
  };
}
export function access(session, role, now = Date.now()) {
  if (!session || session.expires <= now) return 'signin';
  return session.roles.includes(role) ? 'allowed' : 'denied';
}
export function registrationError(password, confirm) {
  if (password.length < 8) return 'Use at least eight characters.';
  return password !== confirm ? 'Passwords must match.' : '';
}
export function recoveryStep(recovery) {
  return recovery?.resetProof ? 'reset' : recovery?.requestId ? 'verify' : 'request';
}
