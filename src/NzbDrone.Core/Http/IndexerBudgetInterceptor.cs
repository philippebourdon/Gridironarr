using System;
using System.Globalization;
using System.Linq;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers.Exceptions;

namespace NzbDrone.Core.Http
{
    public class IndexerBudgetExceededException : RequestLimitReachedException
    {
        public IndexerBudgetExceededException()
            : base("Gridironarr has used its 50 requests to OMG and NZB.life in the last 24 hours.")
        {
        }
    }

    public class IndexerBudgetInterceptor : IHttpRequestInterceptor
    {
        private const string Key = "nflindexerrequestticks";
        private const int Limit = 50;
        private static readonly object Gate = new object();
        private readonly IConfigRepository _config;

        public IndexerBudgetInterceptor(IConfigRepository config)
        {
            _config = config;
        }

        private static bool Matches(string host, string domain) =>
            host.Equals(domain, StringComparison.OrdinalIgnoreCase) ||
            host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);

        public HttpRequest PreRequest(HttpRequest request)
        {
            var host = request.Url.Host.TrimEnd('.');
            if (Matches(host, "nzb.life") || Matches(host, "omgwtfnzbs.org"))
            {
                lock (Gate)
                {
                    Reserve(DateTime.UtcNow);
                }
            }

            return request;
        }

        internal void Reserve(DateTime now)
        {
            // One process owns the database. Persist before dispatch, including failed attempts.
            var cutoff = now.AddDays(-1).Ticks;
            var history = _config.Get(Key);
            var recent = history == null ? Array.Empty<long>() : history.Value.Split(',')
                .Select(value => long.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture))
                .Where(ticks => ticks > cutoff).ToArray();

            if (recent.Length >= Limit)
            {
                throw new IndexerBudgetExceededException();
            }

            _config.Upsert(Key, string.Join(",", recent.Append(now.Ticks).Select(t => t.ToString(CultureInfo.InvariantCulture))));
        }

        public HttpResponse PostResponse(HttpResponse response) => response;
    }
}
