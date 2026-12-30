import React, { createContext, ReactNode, useEffect, useState } from 'react';
import { useSelector } from 'react-redux';
import themes from 'Styles/Themes';
import { choices, packs } from 'Styles/Themes/packs';
import AppState from './State/AppState';

export const ThemePreview = createContext<{
  current: number;
  setCurrent: (index: number) => void;
}>({ current: -1, setCurrent: () => undefined });

function ApplyTheme({ children }: { children: ReactNode }) {
  const saved = useSelector(
    (state: AppState) => state.settings.ui.item.theme || window.Sonarr.theme
  );
  const [current, setCurrent] = useState(-1);
  const theme = choices[current]?.id || saved;

  useEffect(() => setCurrent(-1), [saved]);

  useEffect(() => {
    const root = document.documentElement;
    const pack = packs.find(({ id }) => id === theme);
    const colors = Object.prototype.hasOwnProperty.call(themes, theme)
      ? themes[theme]
      : themes.auto;

    Object.entries(colors).forEach(([key, value]) => {
      root.style.setProperty(`--${key}`, String(value));
    });

    if (pack) {
      root.dataset.pack = pack.id;
      root.style.colorScheme = pack.light ? 'light' : 'dark';
    }

    return () => {
      delete root.dataset.pack;
      root.style.removeProperty('color-scheme');
      Object.keys(colors).forEach((key) =>
        root.style.removeProperty(`--${key}`)
      );
    };
  }, [theme]);

  return (
    <ThemePreview.Provider value={{ current, setCurrent }}>
      {children}
    </ThemePreview.Provider>
  );
}

export default ApplyTheme;
