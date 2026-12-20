using System;
using System.Reflection;

namespace UI
{
    // App version comes from the build, never typed by hand.
    public static class AppVersion
    {
        public static string Current
        {
            get
            {
                try
                {
                    var assembly = Assembly.GetExecutingAssembly();

                    string? info = assembly
                        .GetCustomAttribute<
                            AssemblyInformationalVersionAttribute>()
                        ?.InformationalVersion;

                    if (!string.IsNullOrWhiteSpace(info))
                    {
                        int plus = info.IndexOf('+');
                        return plus > 0
                            ? info.Substring(0, plus)
                            : info;
                    }

                    return assembly.GetName().Version?
                        .ToString(3) ?? "1.0.0";
                }
                catch
                {
                    return "1.0.0";
                }
            }
        }

        public static string Display => "v" + Current;
    }
}
