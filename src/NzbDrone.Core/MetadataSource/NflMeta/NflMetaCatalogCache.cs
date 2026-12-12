using System;
using System.IO;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    internal sealed class NflMetaCatalogCache
    {
        private readonly object _gate = new object();
        private readonly Func<DateTime> _utcNow;
        private readonly Func<string, NflMetaCatalog> _fetch;
        private NflMetaCatalog _catalog;
        private string _source;
        private DateTime? _lastSuccess;
        private DateTime _retryAfter;
        private string _failedKey;
        private bool _refreshing;
        private int _generation;

        public NflMetaCatalogCache(Func<string, NflMetaCatalog> fetch, Func<DateTime> utcNow)
        {
            _fetch = fetch;
            _utcNow = utcNow;
        }

        public DateTime? LastSuccess
        {
            get
            {
                lock (_gate)
                {
                    return _lastSuccess;
                }
            }
        }

        public void Remember(string key, NflMetaCatalog catalog)
        {
            lock (_gate)
            {
                _generation++;
                _catalog = catalog;
                _source = key;
                _lastSuccess = _utcNow();
                _failedKey = null;
            }
        }

        public NflMetaCatalog Load(string key, bool browseOnly)
        {
            int generation;
            lock (_gate)
            {
                if (_source == key && _catalog != null && _utcNow() < _lastSuccess?.AddMinutes(5))
                {
                    return _catalog;
                }

                if (_refreshing || (_failedKey == key && _utcNow() < _retryAfter))
                {
                    return CachedOrUnavailable(key, browseOnly);
                }

                generation = _generation;
                _refreshing = true;
            }

            try
            {
                var catalog = _fetch(key);
                lock (_gate)
                {
                    if (generation == _generation)
                    {
                        Remember(key, catalog);
                    }

                    return catalog;
                }
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is InvalidDataException || ex is IOException)
            {
                lock (_gate)
                {
                    if (generation == _generation)
                    {
                        _failedKey = key;
                        _retryAfter = _utcNow().AddMinutes(1);
                    }

                    return CachedOrUnavailable(key, browseOnly);
                }
            }
            finally
            {
                lock (_gate)
                {
                    _refreshing = false;
                }
            }
        }

        private NflMetaCatalog CachedOrUnavailable(string key, bool browseOnly)
        {
            if (browseOnly && _source == key && _catalog != null && _utcNow() < _lastSuccess?.AddHours(24))
            {
                return _catalog;
            }

            throw new InvalidOperationException("NFLMeta catalogue unavailable. Check the connection or retry in one minute.");
        }
    }
}
