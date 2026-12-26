import PropTypes from 'prop-types';
import React, { useCallback } from 'react';
import { useDispatch } from 'react-redux';
import Button from 'Components/Link/Button';
import Modal from 'Components/Modal/Modal';
import ModalBody from 'Components/Modal/ModalBody';
import ModalContent from 'Components/Modal/ModalContent';
import ModalFooter from 'Components/Modal/ModalFooter';
import ModalHeader from 'Components/Modal/ModalHeader';
import { scrollDirections, sizes } from 'Helpers/Props';
import InteractiveSearch from 'InteractiveSearch/InteractiveSearch';
import { cancelFetchReleases, clearReleases } from 'Store/Actions/releaseActions';

// Interactive release search for one picked game: lists matching releases
// from the enabled indexers and lets the owner grab one.
function NflGameSearchModal({ game, onModalClose }) {
  const dispatch = useDispatch();

  const handleClose = useCallback(() => {
    dispatch(cancelFetchReleases());
    dispatch(clearReleases());
    onModalClose();
  }, [dispatch, onModalClose]);

  return (
    <Modal isOpen={Boolean(game)} size={sizes.EXTRA_EXTRA_LARGE}
      onModalClose={handleClose}
    >
      {game ? (
        <ModalContent onModalClose={handleClose}>
          <ModalHeader>Search releases: {game.title} ({game.airDate})</ModalHeader>
          <ModalBody scrollDirection={scrollDirections.BOTH}>
            <p>
              Releases must name both teams and the game date. Choose one to send it to your
              download client. This uses one request per enabled indexer.
            </p>
            <InteractiveSearch type="episode" searchPayload={{ episodeId: game.episodeId }} />
          </ModalBody>
          <ModalFooter>
            <Button onPress={handleClose}>Close</Button>
          </ModalFooter>
        </ModalContent>
      ) : null}
    </Modal>
  );
}

NflGameSearchModal.propTypes = {
  game: PropTypes.object,
  onModalClose: PropTypes.func.isRequired
};

export default NflGameSearchModal;
