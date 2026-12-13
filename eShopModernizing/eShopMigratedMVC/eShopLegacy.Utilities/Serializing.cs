using System.IO;
using System.Runtime.Serialization.Formatters.Binary;

namespace eShopLegacy.Utilities
{
    // DeserializeBinary is removed: nothing called it, and BinaryFormatter must never read untrusted input
    // (quelvo ADR 0014). Serializing the app's own objects is the only use left.
    public class Serializing
    {
        public Stream SerializeBinary(object input)
        {
            var stream = new MemoryStream();
            var binaryFormatter = new BinaryFormatter();
            binaryFormatter.Serialize(stream, input);
            stream.Seek(0, SeekOrigin.Begin);
            return stream;
        }
    }
}
