import PropTypes from 'prop-types';
import React from 'react';
import { groups, packs } from 'Styles/Themes/packs';
import styles from './ThemeGrid.css';

function Cover({ pack, index, current, onSelect }) {
  const { id, name, label, colors } = pack;
  const code = id.startsWith('team-') ? id.slice(5).toUpperCase() : null;

  return (
    <button
      aria-label={label}
      aria-pressed={index === current}
      className={styles.cover}
      data-theme={id}
      style={{
        backgroundColor: colors.cardBackgroundColor,
        backgroundImage: colors.packArt,
        color: colors.defaultColor,
        fontFamily: colors.packFont,
        '--paper': colors.cardBackgroundColor
      }}
      onClick={() => onSelect(index)}
    >
      <span>
        {name}
        {code && <small>{code}</small>}
      </span>
      <div className={styles.strip}>
        {[colors.pageBackground, colors.cardBackgroundColor, colors.sonarrBlue, colors.packSecondary, colors.defaultColor].map((color, i) => (
          <i key={i} style={{ background: color }} />
        ))}
      </div>
    </button>
  );
}

Cover.propTypes = {
  pack: PropTypes.object.isRequired,
  index: PropTypes.number.isRequired,
  current: PropTypes.number.isRequired,
  onSelect: PropTypes.func.isRequired
};

function ThemeGrid({ current, onSelect }) {
  return groups.map((group, groupIndex) => (
    <section key={group} className={styles.section}>
      {groupIndex === 1 && (
        <div className={styles.intro}>
          <h3>Team colors</h3>
          <p>Inspired by each team&apos;s colors, grouped by division.</p>
        </div>
      )}
      {groupIndex > 0 && <h4>{group}</h4>}
      <div className={styles.grid}>
        {packs.map((pack, index) => pack.group === group && (
          <Cover
            key={pack.id}
            pack={pack}
            index={index}
            current={current}
            onSelect={onSelect}
          />
        ))}
      </div>
    </section>
  ));
}

ThemeGrid.propTypes = {
  current: PropTypes.number.isRequired,
  onSelect: PropTypes.func.isRequired
};

export default ThemeGrid;
