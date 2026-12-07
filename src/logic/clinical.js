import { DOCUMENT_MAXIMUM_SIZE_BYTES } from './constants.js';

const noteSections = ['symptoms', 'diagnosis', 'treatment'];
const acceptedDocumentExtension = /\.(pdf|jpe?g|png)$/i;

/**
 * Validate the legacy note rule: each section needs text or a not-assessed reason.
 * @param {Record<string, {text?: string, notAssessed?: boolean, reason?: string}>} sections Note section values.
 * @returns {Array<{field: string, message: string}>} Inline validation errors.
 */
export function validateNoteSections(sections) {
  return noteSections.flatMap((section) => {
    const value = sections[section] ?? {};
    if (value.notAssessed && !value.reason?.trim()) {
      return [
        {
          field: `${section}Reason`,
          message: 'A reason is required when this section is not assessed.',
        },
      ];
    }
    if (!value.notAssessed && !value.text?.trim()) {
      return [
        { field: section, message: 'Enter this section or mark it not assessed with a reason.' },
      ];
    }
    return [];
  });
}

/**
 * Validate a local file's name extension and size without inspecting or uploading it.
 * @param {{name?: string, size?: number}|null} file Local file metadata.
 * @returns {{valid: boolean, reason: string|null}} Validation result.
 */
export function validateDocumentFile(file) {
  if (!file || typeof file.name !== 'string' || !Number.isFinite(file.size)) {
    return { valid: false, reason: 'file-required' };
  }
  if (!acceptedDocumentExtension.test(file.name))
    return { valid: false, reason: 'unsupported-type' };
  if (file.size < 0 || file.size > DOCUMENT_MAXIMUM_SIZE_BYTES) {
    return { valid: false, reason: 'file-too-large' };
  }
  return { valid: true, reason: null };
}

/**
 * Validate the existing clinic settings form without changing any settings.
 * @param {{timeZone?: string, workingHours?: string, minimumNoticeHours: number, horizonDays: number, currency?: string}} settings Example settings values.
 * @returns {Array<{field: string, message: string}>} Settings input errors.
 */
export function validateSettings(settings) {
  const errors = [];
  if (!settings.timeZone?.trim()) {
    errors.push({ field: 'timeZone', message: 'Enter a clinic time zone.' });
  } else {
    try {
      new Intl.DateTimeFormat('en', { timeZone: settings.timeZone.trim() });
    } catch {
      errors.push({ field: 'timeZone', message: 'Enter a valid IANA time zone.' });
    }
  }
  const workingHoursMatch = settings.workingHours?.match(
    /\b([01]\d|2[0-3]):([0-5]\d)\s*[–-]\s*([01]\d|2[0-3]):([0-5]\d)\b/,
  );
  if (!settings.workingHours?.trim()) {
    errors.push({ field: 'workingHours', message: 'Enter working hours.' });
  } else if (
    !workingHoursMatch ||
    Number(workingHoursMatch[1]) * 60 + Number(workingHoursMatch[2]) >=
      Number(workingHoursMatch[3]) * 60 + Number(workingHoursMatch[4])
  ) {
    errors.push({ field: 'workingHours', message: 'Enter a valid start and later end time, such as 09:00–17:00.' });
  }

  const minimumNoticeHours = toNumber(settings.minimumNoticeHours);
  const horizonDays = toNumber(settings.horizonDays);
  if (!Number.isFinite(minimumNoticeHours) || minimumNoticeHours < 0) {
    errors.push({
      field: 'minimumNoticeHours',
      message: 'Minimum notice must be zero or more hours.',
    });
  }
  if (!Number.isFinite(horizonDays) || horizonDays < 1) {
    errors.push({ field: 'horizonDays', message: 'The booking horizon must be at least one day.' });
  } else if (horizonDays > 30) {
    errors.push({ field: 'horizonDays', message: 'The booking horizon cannot exceed 30 days.' });
  } else if (Number.isFinite(minimumNoticeHours) && horizonDays * 24 <= minimumNoticeHours) {
    errors.push({
      field: 'horizonDays',
      message: 'The booking horizon must exceed minimum notice.',
    });
  }
  for (const [field, label] of [
    ['consultationDurationMinutes', 'Consultation duration'],
    ['followupDurationMinutes', 'Follow-up duration'],
  ]) {
    const duration = toNumber(settings[field]);
    if (!Number.isInteger(duration) || duration <= 0 || duration % 5 !== 0) {
      errors.push({ field, message: `${label} must be a positive multiple of the five-minute slot grid.` });
    }
  }
  if (settings.currency !== 'EGP') {
    errors.push({ field: 'currency', message: 'Only EGP is supported by this synthetic example.' });
  }
  return errors;
}

function toNumber(value) {
  if (value === null || value === undefined || value === '') return Number.NaN;
  return Number(value);
}
