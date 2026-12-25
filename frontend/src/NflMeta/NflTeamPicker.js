import PropTypes from 'prop-types';
import React, { useEffect, useState } from 'react';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import styles from './NflBrowse.css';

// Teams come from the selected seasons, so historical franchises appear with
// the names NFLMeta uses for those years.
function NflTeamPicker({ years, isSaving, onApply, onCancel }) {
  const [teams, setTeams] = useState([]);
  const [chosen, setChosen] = useState([]);
  const [isLoading, setIsLoading] = useState(true);

  useEffect(() => {
    const query = years.map((y) => `years=${y}`).join('&');
    const { request, abortRequest } = createAjaxRequest({
      url: `/nflmeta/browse/teams${query ? `?${query}` : ''}`,
      dataType: 'json'
    });

    request.done(setTeams).always(() => setIsLoading(false));

    return abortRequest;
  }, [years]);

  const toggle = (code) => {
    setChosen((current) => (current.includes(code) ? current.filter((c) => c !== code) : [...current, code]));
  };

  return (
    <div className={styles.panel}>
      <div className={styles.panelTitle}>
        Monitor teams in {years.length ? [...years].sort().join(', ') : 'the selected seasons'}
      </div>

      {isLoading ? <div className={styles.meta}>Loading teams…</div> : null}

      <div className={styles.chips}>
        {teams.map((team) => (
          <label key={team.code} className={chosen.includes(team.code) ? styles.chipActive : styles.chip}>
            <input
              type="checkbox"
              className={styles.check}
              checked={chosen.includes(team.code)}
              onChange={() => toggle(team.code)}
            />
            {team.name}
          </label>
        ))}
      </div>

      <div className={styles.toolbar} style={{ marginTop: 12 }}>
        <button
          type="button"
          className={styles.primary}
          disabled={!chosen.length || isSaving}
          onClick={() => onApply(chosen)}
        >
          Monitor {chosen.length || ''} {chosen.length === 1 ? 'team' : 'teams'}
        </button>
        <button type="button" className={styles.button}
          onClick={onCancel}
        >
          Cancel
        </button>
      </div>
    </div>
  );
}

NflTeamPicker.propTypes = {
  years: PropTypes.arrayOf(PropTypes.number).isRequired,
  isSaving: PropTypes.bool.isRequired,
  onApply: PropTypes.func.isRequired,
  onCancel: PropTypes.func.isRequired
};

export default NflTeamPicker;
