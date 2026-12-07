export const reportFixtures = {
  current: {
    all: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 7, denominator: 198 },
        { measure: 'Clinic cancellation', numerator: 4, denominator: 198 },
        { measure: 'No-show', numerator: 0, denominator: 0 },
      ],
      chart: [
        { label: 'Completed', count: 18, barWidth: 86 },
        { label: 'No-show', count: 2, barWidth: 18 },
        { label: 'Clinic cancelled', count: 1, barWidth: 10 },
      ],
    },
    Cardiology: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 4, denominator: 95 },
        { measure: 'Clinic cancellation', numerator: 2, denominator: 95 },
        { measure: 'No-show', numerator: 0, denominator: 0 },
      ],
      chart: [
        { label: 'Completed', count: 9, barWidth: 75 },
        { label: 'No-show', count: 1, barWidth: 12 },
        { label: 'Clinic cancelled', count: 1, barWidth: 10 },
      ],
    },
    Dermatology: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 3, denominator: 103 },
        { measure: 'Clinic cancellation', numerator: 2, denominator: 103 },
        { measure: 'No-show', numerator: 0, denominator: 0 },
      ],
      chart: [
        { label: 'Completed', count: 9, barWidth: 79 },
        { label: 'No-show', count: 1, barWidth: 12 },
        { label: 'Clinic cancelled', count: 0, barWidth: 8 },
      ],
    },
  },
  previous: {
    all: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 8, denominator: 204 },
        { measure: 'Clinic cancellation', numerator: 3, denominator: 204 },
        { measure: 'No-show', numerator: 2, denominator: 204 },
      ],
      chart: [
        { label: 'Completed', count: 17, barWidth: 81 },
        { label: 'No-show', count: 2, barWidth: 18 },
        { label: 'Clinic cancelled', count: 3, barWidth: 22 },
      ],
    },
    Cardiology: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 5, denominator: 101 },
        { measure: 'Clinic cancellation', numerator: 1, denominator: 101 },
        { measure: 'No-show', numerator: 1, denominator: 101 },
      ],
      chart: [
        { label: 'Completed', count: 8, barWidth: 70 },
        { label: 'No-show', count: 1, barWidth: 12 },
        { label: 'Clinic cancelled', count: 1, barWidth: 10 },
      ],
    },
    Dermatology: {
      rows: [
        { measure: 'Patient-requested cancellation', numerator: 3, denominator: 103 },
        { measure: 'Clinic cancellation', numerator: 2, denominator: 103 },
        { measure: 'No-show', numerator: 1, denominator: 103 },
      ],
      chart: [
        { label: 'Completed', count: 9, barWidth: 79 },
        { label: 'No-show', count: 1, barWidth: 12 },
        { label: 'Clinic cancelled', count: 2, barWidth: 18 },
      ],
    },
  },
};
