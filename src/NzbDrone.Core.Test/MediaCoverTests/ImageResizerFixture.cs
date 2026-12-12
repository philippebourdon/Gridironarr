using System;
using System.IO;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Test.Framework;
using SkiaSharp;

namespace NzbDrone.Core.Test.MediaCoverTests
{
    [TestFixture]
    public class ImageResizerFixture : CoreTest<MediaCover.ImageResizer>
    {
        [SetUp]
        public void SetUp()
        {
            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.FileExists(It.IsAny<string>()))
                  .Returns<string>(s => File.Exists(s));

            Mocker.GetMock<IDiskProvider>()
                  .Setup(v => v.DeleteFile(It.IsAny<string>()))
                  .Callback<string>(s => File.Delete(s));
        }

        [Test]
        public void should_resize_image()
        {
            var mainFile = Path.Combine(TempFolder, "logo.png");
            var resizedFile = Path.Combine(TempFolder, "logo-170.png");

            File.Copy(GetTestPath("Files/1024.png"), mainFile);

            Subject.Resize(mainFile, resizedFile, 170);

            var fileInfo = new FileInfo(resizedFile);
            fileInfo.Exists.Should().BeTrue();
            fileInfo.Length.Should().BeInRange(1000, 30000);

            using (var image = SKBitmap.Decode(resizedFile))
            {
                image.Height.Should().Be(170);
                image.Width.Should().Be(170);
            }
        }

        [TestCase(".jpg", SKEncodedImageFormat.Jpeg)]
        [TestCase(".png", SKEncodedImageFormat.Png)]
        public void should_preserve_aspect_ratio_and_encode_the_destination_format(string extension, SKEncodedImageFormat format)
        {
            var source = Path.Combine(TempFolder, "wide.png");
            var target = Path.Combine(TempFolder, "cover" + extension);
            using var bitmap = new SKBitmap(120, 80);
            bitmap.Erase(SKColors.Transparent);
            using (var stream = File.Create(source))
            using (var data = bitmap.Encode(SKEncodedImageFormat.Png, 100))
            {
                data.SaveTo(stream);
            }

            Subject.Resize(source, target, 40);

            using var result = SKCodec.Create(target);
            result.EncodedFormat.Should().Be(format);
            result.Info.Width.Should().Be(60);
            result.Info.Height.Should().Be(40);
            if (format == SKEncodedImageFormat.Png)
            {
                using var logo = SKBitmap.Decode(target);
                logo.GetPixel(0, 0).Alpha.Should().Be(0);
            }
        }

        [Test]
        public void should_delete_file_if_failed()
        {
            var mainFile = Path.Combine(TempFolder, "junk.png");
            var resizedFile = Path.Combine(TempFolder, "junk-170.png");

            File.WriteAllText(mainFile, "Just some junk data that should make it throw an Exception.");

            Assert.Throws(Is.InstanceOf<Exception>(), () => Subject.Resize(mainFile, resizedFile, 170));

            File.Exists(resizedFile).Should().BeFalse();
        }
    }
}
