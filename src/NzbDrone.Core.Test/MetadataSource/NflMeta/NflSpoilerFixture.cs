using System;
using System.Collections.Generic;
using System.Net.Http;
using Moq;
using Newtonsoft.Json;
using NLog;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Notifications.Plex.Server;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflSpoilerFixture
    {
        private static readonly DateTimeOffset End = new DateTimeOffset(2026, 12, 26, 4, 15, 0, TimeSpan.Zero);

        [Test]
        public void expiry_sends_one_put_to_one_episode_and_never_refreshes_a_section()
        {
            var client = new Mock<IHttpClient>();
            var config = new Mock<IConfigService>();
            config.SetupGet(c => c.PlexClientIdentifier).Returns("fixture");
            var requests = new List<HttpRequest>();
            client.Setup(c => c.Execute(It.IsAny<HttpRequest>())).Returns<HttpRequest>(r =>
            {
                requests.Add(r);
                var content = r.Method == HttpMethod.Get
                    ? "{'MediaContainer':{'Metadata':[{'type':'episode','guid':'tv.plex.agents.custom.clearoak.nflmeta://episode/game-reg-455','ratingKey':'901'}]}}"
                    : string.Empty;
                return new HttpResponse(r, new HttpHeader(), content);
            });
            var proxy = new PlexServerProxy(client.Object, config.Object, LogManager.GetCurrentClassLogger());
            var settings = new PlexServerSettings { Host = "localhost", Port = 32400, AuthToken = "fixture-token" };
            var schedule = new SpoilerSchedule { Automatic = true, Games = new List<SpoilerGame> { new SpoilerGame { Key = "game-reg-455", UnlockAt = End } } };
            var state = new SpoilerRefreshState();
            Func<string, bool> refresh = key => proxy.RefreshNflGame(settings, 56, key);
            state.Apply(7, schedule, End.AddMinutes(-1), refresh, () => { });
            Assert.That(requests, Is.Empty);
            state.Apply(7, schedule, End, refresh, () => { });
            state.Apply(7, schedule, End.AddHours(1), refresh, () => { });
            Assert.That(requests.Count, Is.EqualTo(2));
            Assert.That(requests[0].Method, Is.EqualTo(HttpMethod.Get));
            Assert.That(requests[0].Url.ToString(), Does.Contain("/library/sections/56/all?"));
            Assert.That(requests[1].Method, Is.EqualTo(HttpMethod.Put));
            Assert.That(requests[1].Url.ToString(), Does.Contain("/library/metadata/901/refresh?"));
            Assert.That(requests[1].Url.ToString(), Does.Not.Contain("fixture-token"));
        }

        [TestCase(1)]
        [TestCase(3)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(14)]
        public void refresh_each_game_once_across_restart(int days)
        {
            var state = new SpoilerRefreshState();
            var due = End.AddDays(days);
            var first = new SpoilerGame { Key = "game-reg-455", UnlockAt = due };
            var next = new SpoilerGame { Key = "game-post-10", UnlockAt = due.AddDays(1) };
            var schedule = new SpoilerSchedule { Automatic = true, Games = new List<SpoilerGame> { first, next } };
            var calls = new List<string>();
            Func<string, bool> send = game =>
            {
                calls.Add(game);
                return true;
            };
            state.Apply(4, schedule, due.AddSeconds(-1), send, () => { });
            Assert.That(calls, Is.Empty);
            state.Apply(4, schedule, due, send, () => { });
            state = JsonConvert.DeserializeObject<SpoilerRefreshState>(JsonConvert.SerializeObject(state));
            state.Apply(4, schedule, due.AddMinutes(1), send, () => { });
            Assert.That(calls, Is.EqualTo(new[] { first.Key }));
            state.Apply(4, schedule, next.UnlockAt, send, () => { });
            Assert.That(calls, Is.EqualTo(new[] { first.Key, next.Key }));
        }

        [Test]
        public void no_requests_for_disabled_or_malformed_and_bounded_failures()
        {
            var state = new SpoilerRefreshState();
            var game = new SpoilerGame { Key = "game-reg-455", UnlockAt = End };
            var schedule = new SpoilerSchedule { Games = new List<SpoilerGame> { game, new SpoilerGame { Key = "../../all", UnlockAt = End } } };
            var calls = 0;
            Func<string, bool> send = key => ++calls < 0;
            state.Apply(1, schedule, End, send, () => { });
            Assert.That(calls, Is.Zero);
            schedule.Automatic = true;
            for (var i = 0; i < 10; i++)
            {
                state.Apply(1, schedule, End.AddHours(i), send, () => { });
            }

            Assert.That(calls, Is.EqualTo(3));
        }

        [Test]
        public void only_one_exact_nflmeta_episode_matches()
        {
            const string row = "{'type':'episode','guid':'tv.plex.agents.custom.clearoak.nflmeta://episode/game-reg-455','ratingKey':'42'}";
            string Container(string rows) => "{'MediaContainer':{'Metadata':[" + rows + "]}}";
            Assert.That(PlexServerProxy.MatchGame(Container(row), "game-reg-455"), Is.EqualTo(42));
            Assert.That(PlexServerProxy.MatchGame(Container(row), "game-post-455"), Is.Null);
            Assert.That(PlexServerProxy.MatchGame(Container(row + "," + row), "game-reg-455"), Is.Null);
            Assert.That(PlexServerProxy.MatchGame(Container(row.Replace("42", "../all")), "game-reg-455"), Is.Null);
        }
    }
}
