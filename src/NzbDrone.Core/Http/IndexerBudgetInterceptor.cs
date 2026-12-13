using System;
using System.Globalization;
using System.Linq;
using System.Net;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Indexers.Exceptions;

namespace NzbDrone.Core.Http
{
    public class IndexerBudgetExceededException : RequestLimitReachedException
    {
        public IndexerBudgetExceededException(string message = "Gridironarr has used its 50 requests to OMG and NZB.life in the last 24 hours.")
            : base(message)
        {
        }
    }

    public class IndexerBudgetInterceptor : IHttpRequestInterceptor
    {
        private const string Key = "nflindexerrequestticks";
        private const string PauseKey = "nflindexerpauseuntil";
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

        internal static bool Metered(string host)
        {
            host = host.TrimEnd('.');
            return Matches(host, "nzb.life") || Matches(host, "omgwtfnzbs.org");
        }

        public HttpRequest PreRequest(HttpRequest request)
        {
            if (Metered(request.Url.Host))
            {
                lock (Gate)
                {
                    Reserve(DateTime.UtcNow);
                }
            }

            return request;
        }

        internal static long[] Check(IConfigRepository config, DateTime now)
        {
            if (long.Parse(config.Get(PauseKey)?.Value ?? "0", CultureInfo.InvariantCulture) > now.Ticks)
            {
                throw new IndexerBudgetExceededException("OMG and NZB.life paused after HTTP 429.");
            }

            var cutoff = now.AddDays(-1).Ticks;
            var history = config.Get(Key);
            var recent = history == null ? Array.Empty<long>() : history.Value.Split(',')
                .Select(value => long.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture))
                .Where(ticks => ticks > cutoff).ToArray();

            if (recent.Length >= Limit)
            {
                throw new IndexerBudgetExceededException();
            }

            return recent;
        }

        internal void Reserve(DateTime now)
        {
            // Persist before dispatch, including failed attempts.
            var recent = Check(_config, now);
            _config.Upsert(Key, string.Join(",", recent.Append(now.Ticks).Select(t => t.ToString(CultureInfo.InvariantCulture))));
        }

        public HttpResponse PostResponse(HttpResponse response)
        {
            if (response.StatusCode == HttpStatusCode.TooManyRequests && Metered(response.Request.Url.Host))
            {
                lock (Gate)
                {
                    var retry = new TooManyRequestsException(response.Request, response).RetryAfter;
                    var now = DateTime.UtcNow;
                    var until = now.AddTicks(Math.Min(DateTime.MaxValue.Ticks - now.Ticks, Math.Max(TimeSpan.TicksPerDay, retry.Ticks)));
                    var previous = long.Parse(_config.Get(PauseKey)?.Value ?? "0", CultureInfo.InvariantCulture);
                    _config.Upsert(PauseKey, Math.Max(previous, until.Ticks).ToString(CultureInfo.InvariantCulture));
                }
            }

            return response;
        }
    }
}
