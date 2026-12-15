import { Languages } from 'lucide-react';
import { useLanguage, toggleLanguage } from '@/app/language.js';

export default function LanguageToggle() {
  const { ar } = useLanguage();
  return (
    <button
      type="button"
      className="language-toggle"
      lang={ar ? 'en' : 'ar'}
      onClick={toggleLanguage}
    >
      <Languages size={17} aria-hidden="true" />
      {ar ? 'English' : 'العربية'}
    </button>
  );
}
