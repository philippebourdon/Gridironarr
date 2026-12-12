using System;
using System.IO;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.NflMeta;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflMetaCatalogCacheFixture
    {
        [Test]
        public void should_bound_retries_and_only_browse_the_same_keys_recent_catalogue()
        {
            var now = DateTime.UtcNow;
            var attempts = 0;
            var saved = new NflMetaCatalog();
            var cache = new NflMetaCatalogCache(key =>
            {
                attempts++;
                throw new InvalidDataException();
            }, () => now);

            cache.Remember("a", saved);
            now = now.AddMinutes(6);
            Assert.Throws<InvalidOperationException>(() => cache.Load("a", false));
            Assert.That(cache.Load("a", true), Is.SameAs(saved));
            Assert.That(attempts, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => cache.Load("b", true));
            now = now.AddDays(1);
            Assert.Throws<InvalidOperationException>(() => cache.Load("a", true));
        }

        [Test]
        public void should_recover_after_one_minute()
        {
            var now = DateTime.UtcNow;
            var attempts = 0;
            var cache = new NflMetaCatalogCache(key => ++attempts == 1 ? throw new IOException() : new NflMetaCatalog(), () => now);
            Assert.Throws<InvalidOperationException>(() => cache.Load("a", false));
            now = now.AddMinutes(1);
            Assert.That(cache.Load("a", false), Is.Not.Null);
            Assert.That(cache.LastSuccess, Is.EqualTo(now));
        }
    }
}
