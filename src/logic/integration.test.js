import { describe, it, expect, vi, afterEach } from 'vitest';
import { api, errorMessage } from './api.js';
import { identity, access, recoveryStep, registrationError } from './access.js';
import { directoryResults } from './directory.js';

afterEach(() => vi.unstubAllGlobals());
describe('clinic API', () => {
  it('preserves field and Identity errors and hides server diagnostic text', () => {
    expect(
      errorMessage(400, { errors: { Email: ['Invalid email'], Password: ['Too short'] } }),
    ).toBe('Invalid email Too short');
    expect(errorMessage(400, { errors: ['Password policy'] })).toBe('Password policy');
    expect(errorMessage(409, 'Already exists')).toBe('Already exists');
    expect(errorMessage(500, 'internal trace')).not.toContain('trace');
  });
  it('invalidates the rejected bearer only', async () => {
    const invalidate = vi.fn();
    vi.stubGlobal('fetch', vi.fn().mockResolvedValue(new Response(null, { status: 401 })));
    await expect(
      api('/Manager', { token: 'synthetic', onUnauthorized: invalidate }),
    ).rejects.toMatchObject({ status: 401 });
    expect(invalidate).toHaveBeenCalledWith('synthetic');
  });
  it('surfaces network and rate errors', async () => {
    vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError()));
    await expect(api('/Doctors')).rejects.toThrow('Cannot reach');
    expect(errorMessage(429, null)).toContain('Too many');
  });
});
it('guards role routes and expires server sessions', () => {
  const login = {
    userId: 'p',
    roles: ['Patient'],
    token: 'x.' + btoa(JSON.stringify({ exp: 100 })) + '.x',
  };
  const session = identity(login, 10);
  expect(access(session, 'manager', 20)).toBe('denied');
  expect(access(session, 'patient', 20)).toBe('allowed');
  expect(access(session, 'patient', 100000)).toBe('signin');
  expect(access(null, 'patient')).toBe('signin');
  expect(() => identity({ ...login, roles: ['Unrecognized'] }, 10)).toThrow();
});
it('checks registration confirmation and requires the verify response for reset', () => {
  expect(registrationError('12345678', 'different')).toContain('match');
  expect(registrationError('123', '123')).toContain('eight');
  expect(recoveryStep(null)).toBe('request');
  expect(recoveryStep({ requestId: 'id' })).toBe('verify');
  expect(recoveryStep({ requestId: 'id', resetProof: 'proof' })).toBe('reset');
});
it('intersects server-filtered rows by doctor ID and preserves empty/error results', async () => {
  const request = vi
    .fn()
    .mockResolvedValueOnce([{ doctorId: 1 }, { doctorId: 2 }])
    .mockResolvedValueOnce([{ doctorId: 2 }]);
  expect(await directoryResults('?name=Doc&city=Cairo', {}, request)).toEqual([{ doctorId: 2 }]);
  expect(request.mock.calls.map(([path]) => path)).toEqual([
    '/Doctors/search?name=Doc',
    '/Doctors/by-city?city=Cairo',
  ]);
  expect(await directoryResults('', {}, async () => [])).toEqual([]);
  await expect(
    directoryResults('', {}, async () => {
      throw new Error('offline');
    }),
  ).rejects.toThrow('offline');
});
