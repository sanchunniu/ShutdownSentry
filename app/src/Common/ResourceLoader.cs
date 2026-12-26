using System;
using System.IO;
using System.Reflection;
using System.Text;

namespace ShutdownSentry
{
    internal static class ResourceLoader
    {
        internal static string LoadText(string name)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null)
            {
                throw new InvalidOperationException("缺少嵌入资源: " + name);
            }
            using (StreamReader reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                return reader.ReadToEnd();
            }
        }

        internal static byte[] LoadBytes(string name)
        {
            Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            if (stream == null)
            {
                throw new InvalidOperationException("缺少嵌入资源: " + name);
            }
            using (MemoryStream memory = new MemoryStream())
            {
                stream.CopyTo(memory);
                return memory.ToArray();
            }
        }
    }
}
