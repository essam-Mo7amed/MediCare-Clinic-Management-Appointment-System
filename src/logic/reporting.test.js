import { describe, expect, it } from 'vitest';
import { formatReportRate } from './reporting.js';

describe('report rate formatting', () => {
  it('formats a one-decimal percentage', () => {
    expect(formatReportRate(7, 198)).toBe('3.5%');
  });

  it('returns N/A for zero or invalid denominators', () => {
    expect(formatReportRate(0, 0)).toBe('N/A (zero denominator)');
    expect(formatReportRate(2, Number.NaN)).toBe('N/A (zero denominator)');
  });
});
