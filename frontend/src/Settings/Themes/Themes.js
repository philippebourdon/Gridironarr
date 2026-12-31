import React, { useCallback, useContext } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import { ThemePreview } from 'App/ApplyTheme';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { saveUISettings } from 'Store/Actions/settingsActions';
import { choices, defaults, packs } from 'Styles/Themes/packs';
import ThemeGrid from './ThemeGrid';
import styles from './Themes.css';

function Themes() {
  const dispatch = useDispatch();
  const { current, setCurrent } = useContext(ThemePreview);
  const { item, isSaving, isPopulated, saveError, error } = useSelector((state) => state.settings.ui);
  const saved = choices.findIndex(({ id }) => id === (item.theme || window.Sonarr.theme));
  const selected = current < 0 ? saved : current;
  const changed = selected !== saved;

  const preview = useCallback((index) => {
    setCurrent(index === saved ? -1 : index);
  }, [saved, setCurrent]);

  return (
    <PageContent title="Themes">
      <PageContentBody>
        <div className={styles.page}>
          <h1>Themes</h1>
          <p>Preview a theme across Gridironarr. Saving applies it to everyone using this instance.</p>
          <div className={styles.actions}>
            <span aria-live="polite">
              {changed ? 'Previewing ' : 'Saved theme · '}
              <strong>{choices[selected]?.label || choices[selected]?.name || 'Auto'}</strong>
            </span>
            {changed && <button disabled={isSaving} onClick={() => preview(saved)}>Cancel</button>}
            <button
              className={styles.save}
              disabled={!changed || isSaving || !isPopulated || Boolean(error)}
              onClick={() => dispatch(saveUISettings({ theme: choices[selected].id }))}
            >
              {isSaving ? 'Saving…' : 'Save theme'}
            </button>
          </div>
          {error && <p role="alert">Could not load settings. Reload the page to try again.</p>}
          {saveError && changed && <p role="alert">Could not save the theme. Please try again.</p>}
          <div className={styles.defaults}>
            {defaults.map(({ id, name }, index) => (
              <button
                key={id}
                aria-pressed={selected === packs.length + index}
                onClick={() => preview(packs.length + index)}
              >
                {name}
              </button>
            ))}
            <span>Auto follows your device.</span>
          </div>
          <h2>Theme packs</h2>
          <ThemeGrid current={selected} onSelect={preview} />
        </div>
      </PageContentBody>
    </PageContent>
  );
}

export default Themes;
