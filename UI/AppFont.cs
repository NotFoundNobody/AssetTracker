using System.Drawing;
using System.Linq;

namespace UI
{
    // IranSansX everywhere when installed, Segoe UI otherwise.
    public static class AppFont
    {
        public static readonly string Name = Resolve();

        private static string Resolve()
        {
            string[] preferred =
            {
                "IRANSansX", "IranSansX", "IRANSans",
                "Iranian Sans"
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
