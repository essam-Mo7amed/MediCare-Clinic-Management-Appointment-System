/**
 * Format a report numerator/denominator pair as a one-decimal rate.
 * @param {number} numerator Count meeting the measure.
 * @param {number} denominator Count eligible for the measure.
 * @returns {string} Percentage text, or N/A for an empty/invalid denominator.
 */
export function formatReportRate(numerator, denominator) {
  if (!Number.isFinite(numerator) || !Number.isFinite(denominator) || denominator <= 0) {
    return 'N/A (zero denominator)';
  }
  return `${((numerator / denominator) * 100).toFixed(1)}%`;
}
