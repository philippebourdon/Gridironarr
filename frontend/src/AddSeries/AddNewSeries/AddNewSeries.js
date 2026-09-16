import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Alert from 'Components/Alert';
import TextInput from 'Components/Form/TextInput';
import Icon from 'Components/Icon';
import Button from 'Components/Link/Button';
import Link from 'Components/Link/Link';
import LoadingIndicator from 'Components/Loading/LoadingIndicator';
import PageContent from 'Components/Page/PageContent';
import PageContentBody from 'Components/Page/PageContentBody';
import { icons, kinds } from 'Helpers/Props';
import createAjaxRequest from 'Utilities/createAjaxRequest';
import getErrorMessage from 'Utilities/Object/getErrorMessage';
import translate from 'Utilities/String/translate';
import NflMetaGameSearchResult from './NflMetaGameSearchResult';
import styles from './AddNewSeries.css';

class AddNewSeries extends Component {

  //
  // Lifecycle

  constructor(props, context) {
    super(props, context);

    this.state = {
      term: props.term || '',
      isFetching: false,
      providerStatus: 'Checking NFLMeta connection…',
      providerConnected: false
    };
  }

  componentDidMount() {
    this.onRefreshProviderStatus();
    const term = this.state.term;

    if (term) {
      this.props.onSeriesLookupChange(term);
    }
  }

  componentDidUpdate(prevProps) {
    const {
      term,
      isFetching
    } = this.props;

    if (term && term !== prevProps.term) {
      this.setState({
        term,
        isFetching: true
      });
      this.props.onSeriesLookupChange(term);
    } else if (isFetching !== prevProps.isFetching) {
      this.setState({
        isFetching
      });
    }
  }

  componentWillUnmount() {
    this.providerRequest.abortRequest();
  }

  //
  // Listeners

  onRefreshProviderStatus = () => {
    this.providerRequest = createAjaxRequest({ url: '/nflmeta/status' });
    this.providerRequest.request.done((status) => {
      this.setState({ providerStatus: status.message, providerConnected: status.connected });
    }).fail((xhr) => {
      if (!xhr.aborted) {
        this.setState({ providerStatus: 'Unable to check the NFLMeta connection.' });
      }
    });
  };

  onSearchInputChange = ({ value }) => {
    const hasValue = !!value.trim();

    this.setState({ term: value, isFetching: hasValue }, () => {
      if (hasValue) {
        this.props.onSeriesLookupChange(value);
      } else {
        this.props.onClearSeriesLookup();
      }
    });
  };

  onClearSeriesLookupPress = () => {
    this.setState({ term: '' });
    this.props.onClearSeriesLookup();
  };

  //
  // Render

  render() {
    const {
      error,
      items,
      hasExistingSeries
    } = this.props;

    const term = this.state.term;
    const isFetching = this.state.isFetching;
    const games = items.flatMap((season) => (season.nflMetaGames || []).map((game) => ({ game, season })));

    return (
      <PageContent title="Find NFL Games">
        <PageContentBody>
          {!term && (
            <img
              className={styles.brandBanner}
              src={`${window.Sonarr.urlBase}/Content/Images/gridironarr-banner.png`}
              alt="Gridironarr — Automate your NFL games"
            />
          )}
          <Alert kind={this.state.providerConnected ? kinds.INFO : kinds.WARNING}>{this.state.providerStatus}</Alert>
          <p><Link to="/settings/nflmeta">Configure your NFLMeta API key in Settings → NFLMeta</Link></p>
          <div className={styles.searchContainer}>
            <div className={styles.searchIconContainer}>
              <Icon
                name={icons.SEARCH}
                size={20}
              />
            </div>

            <TextInput
              className={styles.searchInput}
              name="seriesLookup"
              value={term}
              placeholder="Search games: Steelers Atlanta 2026"
              autoFocus={true}
              onChange={this.onSearchInputChange}
            />

            <Button
              className={styles.clearLookupButton}
              onPress={this.onClearSeriesLookupPress}
            >
              <Icon
                name={icons.REMOVE}
                size={20}
              />
            </Button>
          </div>

          {
            isFetching &&
              <LoadingIndicator />
          }

          {
            !isFetching && !!error ?
              <div className={styles.message}>
                <div className={styles.helpText}>
                  NFLMeta search failed.
                </div>

                <Alert kind={kinds.DANGER}>{getErrorMessage(error)}</Alert>
              </div> : null
          }

          {
            !isFetching && !error && !!items.length &&
              <div className={styles.searchResults}>
                <p>{games.length} matching {games.length === 1 ? 'game' : 'games'}{games.length > 100 ? ' — showing the first 100. Add a season or opponent to narrow the search.' : ''}</p>
                {
                  games.slice(0, 100).map(({ game, season }) => (
                    <NflMetaGameSearchResult key={game.key} game={game}
                      season={season}
                    />
                  ))
                }
              </div>
          }

          {
            !isFetching && !error && !items.length && !!term &&
              <div className={styles.message}>
                <div className={styles.noResults}>{translate('CouldNotFindResults', { term })}</div>
                <div>Try Steelers Atlanta 2026, PIT BAL 2025, or a season and team.</div>
                <div>
                  <Link to="/settings/nflmeta">
                    Manage NFLMeta access
                  </Link>
                </div>
              </div>
          }

          {
            term ?
              null :
              <div className={styles.message}>
                <div className={styles.helpText}>
                  Find individual NFL games by team, opponent, and NFL season.
                </div>
                <div>Try Steelers Atlanta 2026, PIT BAL 2025, or a season and team.</div>
              </div>
          }

          {
            !term && !hasExistingSeries ?
              <div className={styles.message}>
                <div className={styles.noSeriesText}>
                  No NFL seasons have been added.
                </div>
                <div>
                  <Button
                    to="/add/import"
                    kind={kinds.PRIMARY}
                  >
                    {translate('ImportExistingSeries')}
                  </Button>
                </div>
              </div> :
              null
          }

          <div />
        </PageContentBody>
      </PageContent>
    );
  }
}

AddNewSeries.propTypes = {
  term: PropTypes.string,
  isFetching: PropTypes.bool.isRequired,
  error: PropTypes.object,
  isAdding: PropTypes.bool.isRequired,
  addError: PropTypes.object,
  items: PropTypes.arrayOf(PropTypes.object).isRequired,
  hasExistingSeries: PropTypes.bool.isRequired,
  onSeriesLookupChange: PropTypes.func.isRequired,
  onClearSeriesLookup: PropTypes.func.isRequired
};

export default AddNewSeries;
