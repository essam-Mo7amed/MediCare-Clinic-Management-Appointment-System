import { describe, it, expect } from 'vitest';
import { roles } from '@/app/roles.js';
import messages from '@/app/ar.json';
import flows from '../../docs/manual-flows.json';
import arabic from '../../docs/manual-flows.ar.json';

describe('Arabic navigation and manual testing', () => {
  it('keeps workspace routes unique for each role', () => {
    for (const role of roles) {
      const ids = role.navigation.map((item) => item.id);
      expect(new Set(ids).size).toBe(ids.length);
    }
  });
  it('covers the menu of each role', () => {
    for (const role of roles) {
      for (const label of [
        role.label,
        role.description,
        ...role.navigation.map((item) => item.label),
      ])
        expect(messages[label], label).toMatch(/[ء-ي]/);
    }
  });
  it('keeps the same test IDs with Arabic instructions and outcomes', () => {
    expect(Object.keys(arabic).sort()).toEqual(flows.map((f) => f.id).sort());
    for (const flow of flows) {
      for (const key of ['title', 'steps', 'expected'])
        expect(arabic[flow.id][key]).toMatch(/[ء-ي]/);
    }
  });
});
