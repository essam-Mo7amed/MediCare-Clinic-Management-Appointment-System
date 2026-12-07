import { describe, expect, it } from 'vitest';
import { calculateFinanceTotals, canRecordCollection, canRecordRefund } from './finance.js';

describe('manual finance arithmetic', () => {
  it('calculates 500 charge, 300 collection, and 100 refund as 200 net and 300 outstanding', () => {
    expect(calculateFinanceTotals({ charge: 500, collection: 300, refund: 100 })).toEqual({
      netCollection: 200,
      balance: 300,
    });
  });

  it('rejects invalid or excessive collections', () => {
    const ledger = { charge: 500, collection: 300, refund: 100 };
    expect(canRecordCollection(300, ledger)).toBe(true);
    expect(canRecordCollection(300.01, ledger)).toBe(false);
    expect(canRecordCollection(0, ledger)).toBe(false);
    expect(canRecordCollection(-1, ledger)).toBe(false);
  });

  it('rejects invalid refunds and refunds above net collected', () => {
    const ledger = { collection: 300, refund: 100 };
    expect(canRecordRefund(200, ledger)).toBe(true);
    expect(canRecordRefund(200.01, ledger)).toBe(false);
    expect(canRecordRefund(0, ledger)).toBe(false);
  });
});
