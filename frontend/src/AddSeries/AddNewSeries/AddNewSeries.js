import PropTypes from 'prop-types';
import React, { Component } from 'react';
import Alert from 'Components/Alert';
import PasswordInput from 'Components/Form/PasswordInput';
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
import AddNewSeriesSearchResultConnector from './AddNewSeriesSearchResultConnector';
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
      providerConnected: false,
      providerUrl: '',
      isConnecting: false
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
    this.connectionRequest?.abortRequest();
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

  onProviderUrlChange = ({ value }) => {
    this.setState({ providerUrl: value });
  };

  onConnectProvider = () => {
    this.setState({ isConnecting: true });
    this.connectionRequest = createAjaxRequest({
      url: '/nflmeta/connection',
      method: 'POST',
      dataType: 'json',
      data: JSON.stringify({ providerUrl: this.state.providerUrl })
    });
    this.connectionRequest.request.done(() => {
      this.setState({ providerUrl: '', isConnecting: false });
      this.onRefreshProviderStatus();
      if (this.state.term) {
        this.props.onSeriesLookupChange(this.state.term);
      }
    }).fail((xhr) => {
      if (!xhr.aborted) {
        this.setState({ isConnecting: false, providerStatus: getErrorMessage(xhr) });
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

    return (
      <PageContent title="Add NFL Seasons">
        <PageContentBody>
          <Alert kind={this.state.providerConnected ? kinds.INFO : kinds.WARNING}>{this.state.providerStatus}</Alert>
          <details open={!this.state.providerConnected}>
            <summary>NFLMeta connection</summary>
            <p>Use your existing private provider URL from NFLMeta setup. Generating a replacement can disconnect Plex.</p>
            <label htmlFor="nflmeta-provider-url">Private NFLMeta provider URL</label>
            <div className={styles.searchContainer}>
              <PasswordInput
                id="nflmeta-provider-url"
                name="providerUrl"
                value={this.state.providerUrl}
                placeholder="Paste your existing HTTPS provider URL"
                autoComplete="off"
                onChange={this.onProviderUrlChange}
              />
              <Button
                kind={kinds.PRIMARY}
                isDisabled={this.state.isConnecting || !this.state.providerUrl.trim()}
                onPress={this.onConnectProvider}
              >
                {this.state.isConnecting ? 'Verifying…' : 'Connect NFLMeta'}
              </Button>
            </div>
          </details>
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
              placeholder="Search NFLMeta: 2025, Steelers, PIT 2025"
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
                {
                  items.map((item) => {
                    return (
                      <AddNewSeriesSearchResultConnector
                        key={item.tvdbId}
                        {...item}
                      />
                    );
                  })
                }
              </div>
          }

          {
            !isFetching && !error && !items.length && !!term &&
              <div className={styles.message}>
                <div className={styles.noResults}>{translate('CouldNotFindResults', { term })}</div>
                <div>Search by NFL season, team name, or abbreviation.</div>
                <div>
                  <Link to="https://nflmeta.org/plex/setup">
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
                  Find NFL seasons using NFLMeta. Team searches return full seasons containing that team.
                </div>
                <div>Search by NFL season, team name, or abbreviation.</div>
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
