using System;
using System.IO;
using NzbDrone.Common.Disk;
using SkiaSharp;

namespace NzbDrone.Core.MediaCover
{
    public interface IImageResizer
    {
        void Resize(string source, string destination, int height);
    }

    public class ImageResizer : IImageResizer
    {
        private readonly IDiskProvider _diskProvider;

        public ImageResizer(IDiskProvider diskProvider)
        {
            _diskProvider = diskProvider;
        }

        public void Resize(string source, string destination, int height)
        {
            try
            {
                using var image = SKBitmap.Decode(source) ?? throw new InvalidDataException("Cannot decode media cover.");
                var width = Math.Max(1, checked((int)Math.Round((double)image.Width * height / image.Height)));
                using var resized = image.Resize(new SKImageInfo(width, height), new SKSamplingOptions(SKFilterMode.Linear))
                    ?? throw new InvalidDataException("Cannot resize media cover.");
                var format = Path.GetExtension(destination).Equals(".png", StringComparison.OrdinalIgnoreCase)
                    ? SKEncodedImageFormat.Png
                    : SKEncodedImageFormat.Jpeg;
                using var data = resized.Encode(format, 92) ?? throw new InvalidDataException("Cannot encode media cover.");
                using var output = File.Create(destination);
                data.SaveTo(output);
            }
            catch
            {
                if (_diskProvider.FileExists(destination))
                {
                    _diskProvider.DeleteFile(destination);
                }

                throw;
            }
        }
    }
}
