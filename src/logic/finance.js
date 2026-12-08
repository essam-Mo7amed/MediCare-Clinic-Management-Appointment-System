function asAmount(value) {
  return Number.isFinite(value) ? value : Number.NaN;
}

/**
 * Calculate non-negative net collections and outstanding balance.
 * @param {{charge: number, collection: number, refund: number}} ledger Aggregate ledger totals.
 * @returns {{netCollection: number, balance: number}} Finance summary values.
 */
export function calculateFinanceTotals({ charge, collection, refund }) {
  const validCharge = asAmount(charge);
  const validCollection = asAmount(collection);
  const validRefund = asAmount(refund);
  if ([validCharge, validCollection, validRefund].some((value) => !Number.isFinite(value))) {
    return { netCollection: 0, balance: 0 };
  }
  const netCollection = Math.max(0, validCollection - validRefund);
  return { netCollection, balance: Math.max(0, validCharge - netCollection) };
}

/**
 * Check that a manual collection is positive and does not exceed the remaining charge.
 * @param {number} amount Proposed collection amount.
 * @param {{charge: number, collection: number, refund: number}} ledger Aggregate ledger totals.
 * @returns {boolean} Whether the collection amount is permitted.
 */
export function canRecordCollection(amount, { charge, collection, refund }) {
  return Number.isFinite(amount) && amount > 0 && amount <= charge - collection + refund;
}

/**
 * Check that a refund is positive and does not exceed net collected funds.
 * @param {number} amount Proposed refund amount.
 * @param {{collection: number, refund: number}} ledger Aggregate collection totals.
 * @returns {boolean} Whether the refund amount is permitted.
 */
export function canRecordRefund(amount, { collection, refund }) {
  return Number.isFinite(amount) && amount > 0 && amount <= collection - refund;
}
