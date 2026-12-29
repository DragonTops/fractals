using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Fractals
{
    public sealed class ExportCommand
    {
        public readonly Bitmap Image;
        public readonly string FileName;
        public ExportCommand(Bitmap image, string path) { Image = image; FileName = path; }
    }

    public sealed class ExportHandler
    {
        public void Handle(ExportCommand request)
        {
            string path = Path.GetFullPath(request.FileName);
            string ext = Path.GetExtension(path).ToLowerInvariant();
            ImageFormat format;
            switch (ext)
            {
                case ".png": format = ImageFormat.Png; break;
                case ".bmp": format = ImageFormat.Bmp; break;
                case ".jpg":
                case ".jpeg": format = ImageFormat.Jpeg; break;
                default: throw new ArgumentException("Выберите PNG, BMP или JPEG.");
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
                request.Image.Save(stream, format);
        }
    }

    public sealed class ImageInfo
    {
        public string Name { get; set; }
        public long Bytes { get; set; }
    }

    public sealed class GalleryQuery
    {
        public ImageInfo[] List(string directory)
        {
            if (!Directory.Exists(directory)) return new ImageInfo[0];
            string[] formats = { ".png", ".bmp", ".jpg", ".jpeg" };
            return new DirectoryInfo(directory).EnumerateFiles()
                .Where(f => formats.Contains(f.Extension.ToLowerInvariant()))
                .OrderBy(f => f.Name)
                .Select(f => new ImageInfo { Name = f.Name, Bytes = f.Length }).ToArray();
        }
    }
}
