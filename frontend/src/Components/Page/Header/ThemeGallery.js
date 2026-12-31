import React, { useCallback, useContext, useEffect, useRef } from 'react';
import { ThemePreview } from 'App/ApplyTheme';
import Link from 'Components/Link/Link';
import ThemeGrid from 'Settings/Themes/ThemeGrid';
import { choices, packs } from 'Styles/Themes/packs';
import styles from './ThemeGallery.css';

function ThemeGallery() {
  const dialog = useRef(null);
  const { current, setCurrent } = useContext(ThemePreview);

  useEffect(() => {
    if (new URLSearchParams(window.location.search).has('themes')) {
      dialog.current.showModal();
    }
  }, []);

  const preview = useCallback((index) => {
    setCurrent(index);
    dialog.current.close();
  }, [setCurrent]);

  return (
    <div className={styles.controls}>
      {current >= 0 && current < packs.length && (
        <button aria-label="Previous theme" onClick={() => preview((current + packs.length - 1) % packs.length)}>‹</button>
      )}
      <button title="Browse theme packs" onClick={() => dialog.current.showModal()}>
        {choices[current]?.label || choices[current]?.name || 'Themes'}
      </button>
      {current >= 0 && current < packs.length && (
        <button aria-label="Next theme" onClick={() => preview((current + 1) % packs.length)}>›</button>
      )}
      <dialog ref={dialog} className={styles.gallery}
        aria-labelledby="theme-title"
      >
        <div className={styles.top}>
          <h2 id="theme-title">Theme packs</h2>
          <button aria-label="Close themes" onClick={() => dialog.current.close()}>×</button>
        </div>
        <p>Choose a pack to preview it across Gridironarr. <Link to="/settings/themes" onPress={() => dialog.current.close()}>Open theme settings</Link> to save your choice.</p>
        <ThemeGrid current={current} onSelect={preview} />
        {current >= 0 && <button className={styles.reset} onClick={() => preview(-1)}>End preview</button>}
      </dialog>
    </div>
  );
}

export default ThemeGallery;
