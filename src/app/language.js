import { useSyncExternalStore } from 'react';
import ltrCss from 'bootstrap/dist/css/bootstrap.min.css?url';
import rtlCss from 'bootstrap/dist/css/bootstrap.rtl.min.css?url';
import messages from './ar.json';
const key = 'medicare.language';
let language = 'en';
try {
  if (localStorage.getItem(key) === 'ar') language = 'ar';
} catch {
  /* Storage can be blocked. */
}
const listeners = new Set();
function subscribe(fn) {
  listeners.add(fn);
  return () => listeners.delete(fn);
}
let bootstrap;
function applyLanguage() {
  if (typeof document === 'undefined') return;
  if (!bootstrap) {
    bootstrap = document.createElement('link');
    bootstrap.rel = 'stylesheet';
    document.head.prepend(bootstrap);
  }
  bootstrap.href = language === 'ar' ? rtlCss : ltrCss;
  document.documentElement.lang = language;
  document.documentElement.dir = language === 'ar' ? 'rtl' : 'ltr';
}
applyLanguage();
export function toggleLanguage() {
  language = language === 'ar' ? 'en' : 'ar';
  applyLanguage();
  try {
    localStorage.setItem(key, language);
  } catch {
    /* Keep the in-memory choice. */
  }
  listeners.forEach((fn) => fn());
}
export function useLanguage() {
  const ar =
    useSyncExternalStore(
      subscribe,
      () => language,
      () => 'en',
    ) === 'ar';
  return { ar, t: (label) => (ar && Object.hasOwn(messages, label) ? messages[label] : label) };
}
