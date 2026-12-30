import PropTypes from 'prop-types';
import React from 'react';
import { packs } from 'Styles/Themes/packs';
import styles from './ThemeGrid.css';

function ThemeGrid({ current, onSelect }) {
  return (
    <div className={styles.grid}>
      {packs.map(({ id, name, colors }, index) => (
        <button
          key={id}
          aria-label={name}
          aria-pressed={index === current}
          className={styles.cover}
          style={{
            backgroundColor: colors.cardBackgroundColor,
            backgroundImage: colors.packArt,
            color: colors.defaultColor,
            fontFamily: colors.packFont,
            '--paper': colors.cardBackgroundColor
          }}
          onClick={() => onSelect(index)}
        >
          <span>{name}</span>
          <div className={styles.strip}>
            {[colors.pageBackground, colors.cardBackgroundColor, colors.sonarrBlue, colors.packSecondary, colors.defaultColor].map((color) => (
              <i key={color} style={{ background: color }} />
            ))}
          </div>
        </button>
      ))}
    </div>
  );
}

ThemeGrid.propTypes = {
  current: PropTypes.number.isRequired,
  onSelect: PropTypes.func.isRequired
};

export default ThemeGrid;
