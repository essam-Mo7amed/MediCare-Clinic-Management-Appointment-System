import { describe, expect, it } from 'vitest';
import { validateDocumentFile, validateNoteSections, validateSettings } from './clinical.js';

describe('clinical note section validation', () => {
  it('requires each section to contain text or a not-assessed reason', () => {
    expect(validateNoteSections({})).toHaveLength(3);
    expect(
      validateNoteSections({
        symptoms: { text: 'Intermittent headache' },
        diagnosis: { notAssessed: true, reason: 'Further review is needed.' },
        treatment: { text: 'Follow-up discussed' },
      }),
    ).toEqual([]);
  });

  it('requires a reason when a section is marked not assessed', () => {
    expect(
      validateNoteSections({
        symptoms: { text: 'Symptoms noted' },
        diagnosis: { notAssessed: true, reason: '  ' },
        treatment: { text: 'Plan discussed' },
      }),
    ).toEqual([
      {
        field: 'diagnosisReason',
        message: 'A reason is required when this section is not assessed.',
      },
    ]);
  });
});

describe('clinical document metadata validation', () => {
  it('accepts PDF, JPEG, and PNG at the inclusive 10 MiB limit', () => {
    for (const name of ['report.pdf', 'SCAN.JPEG', 'image.png']) {
      expect(validateDocumentFile({ name, size: 10 * 1024 * 1024 })).toEqual({
        valid: true,
        reason: null,
      });
    }
  });

  it('rejects missing files, unsupported extensions, and files over 10 MiB', () => {
    expect(validateDocumentFile(null).reason).toBe('file-required');
    expect(validateDocumentFile({ name: 'scan.gif', size: 10 }).reason).toBe('unsupported-type');
    expect(validateDocumentFile({ name: 'scan.pdf', size: 10 * 1024 * 1024 + 1 }).reason).toBe(
      'file-too-large',
    );
  });
});

describe('clinic settings validation', () => {
  const validSettings = {
    timeZone: 'Africa/Cairo',
    workingHours: 'Sun–Thu · 09:00–17:00',
    minimumNoticeHours: 2,
    horizonDays: 1,
    consultationDurationMinutes: 30,
    followupDurationMinutes: 15,
    currency: 'EGP',
  };

  it('accepts the current valid example settings', () => {
    expect(validateSettings(validSettings)).toEqual([]);
  });

  it('requires a horizon strictly greater than minimum notice', () => {
    expect(validateSettings({ ...validSettings, horizonDays: 2 / 24 })).toContainEqual({
      field: 'horizonDays',
      message: 'The booking horizon must be at least one day.',
    });
    expect(validateSettings({ ...validSettings, minimumNoticeHours: -1 })).toContainEqual({
      field: 'minimumNoticeHours',
      message: 'Minimum notice must be zero or more hours.',
    });
    expect(
      validateSettings({ ...validSettings, minimumNoticeHours: 24, horizonDays: 1 }),
    ).toContainEqual({
      field: 'horizonDays',
      message: 'The booking horizon must exceed minimum notice.',
    });
  });

  it('rejects blank required settings', () => {
    expect(validateSettings({ ...validSettings, timeZone: '', workingHours: '' })).toHaveLength(2);
    expect(validateSettings({ ...validSettings, minimumNoticeHours: '' })).toContainEqual({
      field: 'minimumNoticeHours',
      message: 'Minimum notice must be zero or more hours.',
    });
  });

  it('rejects invalid timezone, hours, duration, and unsupported currency', () => {
    const errors = validateSettings({
      ...validSettings,
      timeZone: 'Not/A_Timezone',
      workingHours: 'nine to five',
      consultationDurationMinutes: 0,
      followupDurationMinutes: 7,
      currency: 'unsupported',
    });
    expect(errors.map((error) => error.field)).toEqual([
      'timeZone',
      'workingHours',
      'consultationDurationMinutes',
      'followupDurationMinutes',
      'currency',
    ]);
  });

  it('rejects a horizon above 30 days and a non-increasing working-hours range', () => {
    const errors = validateSettings({
      ...validSettings,
      workingHours: '17:00–09:00',
      horizonDays: 31,
    });
    expect(errors.map((error) => error.field)).toEqual(['workingHours', 'horizonDays']);
  });
});
