import { createContext, useContext, useEffect, useMemo, useState } from 'react';

const preferenceKey = 'medicare-demo-theme';
const ThemeContext = createContext(null);

function getStoredTheme() {
  try {
    const storedTheme = window.localStorage.getItem(preferenceKey);
    return storedTheme === 'light' || storedTheme === 'dark' ? storedTheme : null;
  } catch {
    return null;
  }
}

function getPreferredTheme() {
  const selectedTheme =
    getStoredTheme() ??
    (window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
  document.documentElement.dataset.bsTheme = selectedTheme;
  return selectedTheme;
}

export function ThemeProvider({ children }) {
  const [theme, setTheme] = useState(getPreferredTheme);

  useEffect(() => {
    const root = document.documentElement;
    const applyTheme = (nextTheme) => {
      root.dataset.bsTheme = nextTheme;
      root.style.colorScheme = nextTheme;
    };
    const mediaQuery = window.matchMedia('(prefers-color-scheme: dark)');
    const syncSystemTheme = (event) => {
      if (!getStoredTheme()) setTheme(event.matches ? 'dark' : 'light');
    };

    applyTheme(theme);
    mediaQuery.addEventListener('change', syncSystemTheme);
    return () => mediaQuery.removeEventListener('change', syncSystemTheme);
  }, [theme]);

  const value = useMemo(
    () => ({
      theme,
      toggleTheme() {
        const nextTheme = theme === 'dark' ? 'light' : 'dark';
        try {
          window.localStorage.setItem(preferenceKey, nextTheme);
        } catch {
          // Theme still changes for this session when browser storage is unavailable.
        }
        setTheme(nextTheme);
      },
    }),
    [theme],
  );

  return <ThemeContext.Provider value={value}>{children}</ThemeContext.Provider>;
}

export function useTheme() {
  const context = useContext(ThemeContext);
  if (!context) throw new Error('useTheme must be used within ThemeProvider.');
  return context;
}
