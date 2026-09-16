import PropTypes from 'prop-types';
import React, { useCallback, useEffect, useRef, useState } from 'react';
import { useDispatch, useSelector } from 'react-redux';
import Alert from 'Components/Alert';
import Button from 'Components/Link/Button';
import EpisodeDetailsModal from 'Episode/EpisodeDetailsModal';
import { kinds } from 'Helpers/Props';
import formatNflWeek from 'Season/formatNflWeek';
import { updateItem } from 'Store/Actions/baseActions';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import AddNewSeriesModal from './AddNewSeriesModal';
import styles from './AddNewSeries.css';

function NflMetaGameSearchResult({ game, season }) {
  const existing = useSelector((state) => state.series.items.find((item) => item.tvdbId === season.tvdbId));
  const dispatch = useDispatch();
  const [adding, setAdding] = useState(false);
  const [episode, setEpisode] = useState(null);
  const [error, setError] = useState(null);
  const [loading, setLoading] = useState(false);
  const request = useRef();
  const week = Number(game.filename.match(/Season (\d+)/)[1]);
  const round = formatNflWeek(week);

  useEffect(() => {
    if (existing) {
      setAdding(false);
    }
  }, [existing]);

  useEffect(() => () => request.current?.abortRequest(), []);

  const onAdd = useCallback(() => setAdding(true), []);
  const onCloseAdd = useCallback(() => setAdding(false), []);
  const onCloseGame = useCallback(() => setEpisode(null), []);
  const onViewGame = useCallback(() => {
    setLoading(true);
    setError(null);
    request.current = createAjaxRequest({ url: '/episode', data: { seriesId: existing.id } });
    request.current.request.done((episodes) => {
      const match = episodes.find((item) => item.nflMetaGameKey === game.key);
      setLoading(false);
      if (!match) {
        setError('Game metadata is still loading. Refresh the season and try again.');
        return;
      }
      dispatch(updateItem({ section: 'episodes', ...match }));
      setEpisode(match);
    }).fail((xhr) => {
      if (!xhr.aborted) {
        setLoading(false);
        setError(getErrorMessage(xhr));
      }
    });
  }, [dispatch, existing, game.key]);

  return (
    <article className={styles.gameResult}>
      <div className={styles.gameTitle}>{game.title}</div>
      <p>{game.date} · NFL {game.year} · {round}</p>
      {existing ?
        <Button kind={kinds.PRIMARY} isDisabled={loading}
          onPress={onViewGame}
        >
          {loading ? 'Loading…' : 'View game'}
        </Button> :
        <Button kind={kinds.PRIMARY} onPress={onAdd}>Add game</Button>
      }
      {!existing && <p>Add only this game. Other games in NFL {game.year} will remain unmonitored.</p>}
      {error && <Alert kind={kinds.DANGER}>{error}</Alert>}
      <AddNewSeriesModal
        isOpen={adding && !existing}
        tvdbId={season.tvdbId}
        title={game.title}
        nflMetaGame={game}
        year={season.year}
        overview={`${game.date} · NFL ${game.year} · ${round}`}
        folder={season.folder}
        initialSeriesType={season.seriesType}
        images={season.images}
        onModalClose={onCloseAdd}
      />
      {episode && existing &&
        <EpisodeDetailsModal
          isOpen={true}
          episodeId={episode.id}
          episodeEntity="episodes"
          seriesId={existing.id}
          episodeTitle={game.title}
          onModalClose={onCloseGame}
        />
      }
    </article>
  );
}

NflMetaGameSearchResult.propTypes = {
  game: PropTypes.object.isRequired,
  season: PropTypes.object.isRequired
};

export default NflMetaGameSearchResult;
