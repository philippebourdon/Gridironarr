using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Http;

namespace NzbDrone.Core.Test.IndexerTests
{
    [TestFixture]
    public class IndexerBudgetFixture
    {
        private Mock<IConfigRepository> _config;
        private Config _history;

        [SetUp]
        public void Setup()
        {
            _config = new Mock<IConfigRepository>(MockBehavior.Strict);
            _history = null;
            Config pause = null;
            Config reserve = null;
            _config.Setup(c => c.Get("nflrecentreserveuntil")).Returns(() => reserve);
            _config.Setup(c => c.Upsert("nflrecentreserveuntil", It.IsAny<string>()))
                .Returns((string key, string value) => reserve = new Config { Key = key, Value = value });
            _config.Setup(c => c.Get("nflindexerpauseuntil")).Returns(() => pause);
            _config.Setup(c => c.Upsert("nflindexerpauseuntil", It.IsAny<string>()))
                .Returns((string key, string value) => pause = new Config { Key = key, Value = value });
            _config.Setup(c => c.Get("nflindexerrequestticks")).Returns(() => _history);
            _config.Setup(c => c.Upsert("nflindexerrequestticks", It.IsAny<string>()))
                .Returns((string key, string value) => _history = new Config { Key = key, Value = value });
        }

        [Test]
        public void protects_twenty_four_slots_when_recent_games_are_pending()
        {
            var now = DateTime.UtcNow;
            IndexerBudgetInterceptor.ProtectRecentGames(_config.Object, now);
            var interceptor = new IndexerBudgetInterceptor(_config.Object);
            for (var i = 0; i < 476; i++)
            {
                interceptor.Reserve(now);
            }

            Assert.Throws<IndexerBudgetExceededException>(() => interceptor.Reserve(now));
            interceptor.Reserve(now.AddHours(1));
        }

        [Test]
        public void recent_search_and_grabs_can_use_reserved_slots_but_never_exceed_five_hundred()
        {
            var now = DateTime.UtcNow;
            var interceptor = new IndexerBudgetInterceptor(_config.Object);
            IndexerBudgetInterceptor.ProtectRecentGames(_config.Object, now);
            for (var i = 0; i < 476; i++)
            {
                interceptor.Reserve(now);
            }

            var request = new HttpRequest("https://api.nzb.life/api") { IsRecentNflRequest = true };
            for (var i = 0; i < 23; i++)
            {
                interceptor.PreRequest(request);
            }

            Assert.Throws<IndexerBudgetExceededException>(() => IndexerBudgetInterceptor.Check(_config.Object, now, true, search: true));
            interceptor.PreRequest(request);
            Assert.Throws<IndexerBudgetExceededException>(() => interceptor.PreRequest(request));
        }

        [Test]
        public void pauses_both_hosts_across_restart_and_preserves_longer_retry()
        {
            var request = new HttpRequest("https://api.nzb.life/api");
            var subject = new IndexerBudgetInterceptor(_config.Object);
            var headers = new HttpHeader { ["Retry-After"] = "129600" };
            subject.PostResponse(new HttpResponse(request, headers, "", HttpStatusCode.TooManyRequests));
            subject.PostResponse(new HttpResponse(request, new HttpHeader(), "", HttpStatusCode.TooManyRequests));
            var restarted = new IndexerBudgetInterceptor(_config.Object);
            Assert.Throws<IndexerBudgetExceededException>(() => restarted.PreRequest(new HttpRequest("https://api.omgwtfnzbs.org/api") { IsInteractiveIndexerRequest = true }));
            Assert.Throws<IndexerBudgetExceededException>(() => restarted.Reserve(DateTime.UtcNow.AddHours(35)));
            restarted.Reserve(DateTime.UtcNow.AddHours(37));
        }

        [Test]
        public void shares_five_hundred_slots_across_hosts_and_instances()
        {
            var allowed = 0;
            Parallel.For(0, 550, i =>
            {
                var interceptor = new IndexerBudgetInterceptor(_config.Object);
                try
                {
                    interceptor.PreRequest(new HttpRequest(i % 2 == 0 ? "https://api.nzb.life/api" : "https://api.omgwtfnzbs.org/api"));
                    Interlocked.Increment(ref allowed);
                }
                catch (IndexerBudgetExceededException)
                {
                }
            });
            Assert.That(allowed, Is.EqualTo(500));
            var before = _history.Value;
            new IndexerBudgetInterceptor(_config.Object).PreRequest(new HttpRequest("https://api.nzb.life/api") { IsInteractiveIndexerRequest = true });
            Assert.That(_history.Value, Is.EqualTo(before));
            var restarted = new IndexerBudgetInterceptor(_config.Object);
            Assert.Throws<IndexerBudgetExceededException>(() => restarted.PreRequest(new HttpRequest("https://NZB.LIFE./get")));
            Assert.Throws<IndexerBudgetExceededException>(() => restarted.PreRequest(new HttpRequest("https://omgwtfnzbs.org/")));
            restarted.PreRequest(new HttpRequest("https://othernzb.life/api"));
            restarted.PreRequest(new HttpRequest("https://nzb.life.example.com/"));
        }

        [Test]
        public void releases_only_expired_slots_and_fails_closed_on_invalid_history()
        {
            var interceptor = new IndexerBudgetInterceptor(_config.Object);
            var start = DateTime.UtcNow;
            for (var i = 0; i < 500; i++)
            {
                interceptor.Reserve(start.AddMinutes(i));
            }

            Assert.Throws<IndexerBudgetExceededException>(() => interceptor.Reserve(start.AddHours(24).AddTicks(-1)));
            interceptor.Reserve(start.AddHours(24));
            Assert.Throws<IndexerBudgetExceededException>(() => interceptor.Reserve(start.AddHours(24)));
            _history.Value = "broken";
            Assert.Throws<FormatException>(() => interceptor.Reserve(start.AddDays(2)));
        }
    }
}
