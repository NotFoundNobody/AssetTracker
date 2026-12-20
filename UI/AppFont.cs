using System;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;

namespace UI
{
    // Embedded IranSansX, no system install needed.
    public static class AppFont
    {
        private static readonly PrivateFontCollection Collection =
            LoadEmbedded();

        public static readonly string Name =
            Collection.Families.Length > 0
                ? Collection.Families[0].Name
                : ResolveInstalled();

        private static PrivateFontCollection LoadEmbedded()
        {
            var collection = new PrivateFontCollection();

            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                foreach (string resource in assembly
                    .GetManifestResourceNames()
                    .Where(n =>
                        n.EndsWith(".ttf",
                            StringComparison.OrdinalIgnoreCase) ||
                        n.EndsWith(".otf",
                            StringComparison.OrdinalIgnoreCase)))
                {
                    using Stream? stream =
                        assembly.GetManifestResourceStream(resource);

                    if (stream == null)
                        continue;

                    byte[] data = new byte[stream.Length];
                    stream.ReadExactly(data);

                    IntPtr pointer =
                        Marshal.AllocCoTaskMem(data.Length);
                    Marshal.Copy(data, 0, pointer, data.Length);
                    collection.AddMemoryFont(pointer, data.Length);
                }
            }
            catch (Exception ex)
            {
                Program.LogException(ex, "Load embedded font");
            }

            return collection;
        }

        private static string ResolveInstalled()
        {
            string[] preferred =
            {
                "IRANSansX", "IranSansX", "IRANSans"
            };

            var installed = FontFamily.Families
                .Select(f => f.Name)
                .ToList();

            foreach (string name in preferred)
            {
                if (installed.Contains(name))
                    return name;
            }

            return "Segoe UI";
        }
    }
}
