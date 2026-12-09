import { createElement } from 'react';
import { renderToStaticMarkup } from 'react-dom/server';
import { describe, it, expect, vi } from 'vitest';
import { useResource } from '@/hooks/useResource.js';
import DoctorDirectory from '@/features/patient/DoctorDirectory.jsx';

vi.mock('@/hooks/useResource.js', () => ({ useResource: vi.fn() }));
describe('directory presentation', () => {
  function render(result) {
    useResource.mockImplementation((path) => (path === '/Specializations' ? { data: [] } : result));
    return renderToStaticMarkup(createElement(DoctorDirectory));
  }
  it('announces a pending request', () => {
    expect(render({ loading: true })).toContain('Loading doctors');
  });
  it('distinguishes an empty result from a failed request', () => {
    expect(render({ data: [] })).toContain('No doctors match');
    const failed = render({ error: 'Clinic unavailable' });
    expect(failed).toContain('Clinic unavailable');
    expect(failed).toContain('Retry');
    expect(failed).not.toContain('No doctors match');
  });
});
