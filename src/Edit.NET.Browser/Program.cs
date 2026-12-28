using System.Runtime.Versioning;
using Avalonia;
using CommandLine;
using Consolonia;
using EditNET.DataModels;

[assembly: SupportedOSPlatform("browser")]

namespace EditNET.Browser
{
    internal static class Program
    {
        /// <summary>
        ///     Starts your app in the browser, drawn by xterm.js (see wwwroot/main.js).
        /// </summary>
        /// <remarks>
        ///     Uses your app's BuildAvaloniaApp(), which must be public and leave the console to each head:
        ///     call UseAutoDetectedConsole() (and WithDeveloperTools()) in your console head's Main, not there.
        /// </remarks>
        private static async Task Main(string[] args)
        {
            WriteSamples();
        	using var parser = new Parser(settings => settings.HelpWriter = null);            await global::EditNET.Program.BuildAvaloniaApp(parser.ParseArguments<StartupArguments>(args))
                .StartBrowserConsoleAsync(args);
        }

        // Writes the embedded samples to /samples in the browser's in-memory file system.
        private static void WriteSamples()
        {
            var assembly = typeof(Program).Assembly;
            foreach (var name in assembly.GetManifestResourceNames())
            {
                if (!name.StartsWith("samples/", StringComparison.Ordinal))
                    continue;

                // %(RecursiveDir) in the resource name uses backslashes on Windows.
                var path = "/" + name.Replace('\\', '/');
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                using var source = assembly.GetManifestResourceStream(name)!;
                using var target = File.Create(path);
                source.CopyTo(target);
            }
        }
    }
}
