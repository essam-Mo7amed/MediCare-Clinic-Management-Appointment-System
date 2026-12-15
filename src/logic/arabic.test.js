import { describe, it, expect } from 'vitest';
import { roles } from '@/app/roles.js';
import messages from '@/app/ar.json';
import flows from '@/features/review/flows.json';
import arabic from '@/features/review/flows.ar.json';

describe('Arabic navigation and manual testing', () => {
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
      expect(messages[flow.group]).toBeTruthy();
      for (const key of ['title', 'steps', 'expected'])
        expect(arabic[flow.id][key]).toMatch(/[ء-ي]/);
    }
  });
});
