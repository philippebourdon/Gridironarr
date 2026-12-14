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
        public IndexerBudgetExceededException(string message)
            : base(message)
        {
        }
    }

    public class IndexerBudgetInterceptor : IHttpRequestInterceptor
    {
        private const string Key = "nflindexerrequestticks";
        private const string PauseKey = "nflindexerpauseuntil";
        private const int Limit = 500;
        private const int RecentSlots = 24;
        private const string ReserveUntil = "nflrecentreserveuntil";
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
                    var now = DateTime.UtcNow;
                    if (request.IsInteractiveIndexerRequest)
                    {
                        CheckPause(_config, now);
                    }
                    else
                    {
                        Reserve(now, request.IsRecentNflRequest);
                    }
                }
            }

            return request;
        }

        private static void CheckPause(IConfigRepository config, DateTime now)
        {
            var until = long.Parse(config.Get(PauseKey)?.Value ?? "0", CultureInfo.InvariantCulture);
            if (until > now.Ticks)
            {
                throw new IndexerBudgetExceededException($"OMG and NZB.life are paused until {new DateTime(until, DateTimeKind.Utc):u} after HTTP 429.");
            }
        }

        // Renew only while the opted-in task sees a monitored game near kickoff or awaiting a release.
        internal static void ProtectRecentGames(IConfigRepository config, DateTime now)
        {
            config.Upsert(ReserveUntil, now.AddMinutes(45).Ticks.ToString(CultureInfo.InvariantCulture));
        }

        internal static long[] Check(IConfigRepository config, DateTime now, bool recentGame, bool search = false)
        {
            CheckPause(config, now);

            var cutoff = now.AddDays(-1).Ticks;
            var history = config.Get(Key);
            var recent = history == null ? Array.Empty<long>() : history.Value.Split(',')
                .Select(value => long.Parse(value, NumberStyles.None, CultureInfo.InvariantCulture))
                .Where(ticks => ticks > cutoff).ToArray();

            if (recent.Length >= Limit)
            {
                throw new IndexerBudgetExceededException($"Gridironarr has used its {Limit} background requests to OMG and NZB.life in the last 24 hours.");
            }

            var available = Limit - recent.Length;
            if (!recentGame && long.Parse(config.Get(ReserveUntil)?.Value ?? "0", CultureInfo.InvariantCulture) > now.Ticks)
            {
                available -= RecentSlots;
                if (available <= 0)
                {
                    throw new IndexerBudgetExceededException("Remaining background requests are reserved for recent NFL games.");
                }
            }

            if (search && available < 2)
            {
                throw new IndexerBudgetExceededException("NFL backlog waiting for enough requests to search and grab a release.");
            }

            return recent;
        }

        internal void Reserve(DateTime now, bool recentGame = false)
        {
            // Persist before dispatch, including failed attempts.
            var recent = Check(_config, now, recentGame);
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
