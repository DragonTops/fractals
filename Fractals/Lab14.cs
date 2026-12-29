using System;
using System.IO;
using System.Xml;
using System.Xml.Serialization;

namespace Fractals
{
    public interface ISettingsRepository
    {
        Options Load();
        void Save(Options o);
    }

    public sealed class XmlSettingsRepository : ISettingsRepository
    {
        private readonly string file;
        private readonly XmlSerializer serializer = new XmlSerializer(typeof(Options));
        public XmlSettingsRepository(string path) { file = Path.GetFullPath(path); }

        public Options Load()
        {
            if (!File.Exists(file)) return Defaults.Instance.Create();
            var cfg = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit,
                XmlResolver = null, MaxCharactersInDocument = 65536 };
            using (var reader = XmlReader.Create(file, cfg))
            {
                var o = (Options)serializer.Deserialize(reader);
                Validation.Check(o);
                return o;
            }
        }

        public void Save(Options o)
        {
            Validation.Check(o);
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                using (var stream = File.Create(tmp)) serializer.Serialize(stream, o);
                if (File.Exists(file)) File.Replace(tmp, file, null);
                else File.Move(tmp, file);
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
    }
}
