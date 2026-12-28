# Edit.NET.Browser

> ⚠️ **EXPERIMENTAL.** Created from the `consolonia.browserapp` template in [Consolonia Labs](https://github.com/Consolonia/Consolonia.Labs). Consolonia.Browser is not officially supported.

This project runs your Consolonia app in a web browser: compiled to WebAssembly and drawn by [xterm.js](https://xtermjs.org/), with no server-side process.

## Finish the setup
1. **Check the app reference.** `--app Foo` references `../Foo/Foo.csproj` and starts it with `Foo.Program.BuildAvaloniaApp()`. If your app lives elsewhere, fix the `ProjectReference` in `Edit.NET.Browser.csproj` and the call in `Program.cs`. By default the project targets the framework of the SDK that builds it (net10.0 on SDK 10, net11.0 on SDK 11), which can be newer than your app's; `--framework` picks another.
2. **Keep the console out of `BuildAvaloniaApp()`.** The browser head shares your app's `BuildAvaloniaApp()`, so it must be `public` and must not pick a console. Call `UseAutoDetectedConsole()` (and desktop-only extras such as `WithDeveloperTools()`) in your console head's `Main` instead:
   ```csharp
   private static void Main(string[] args) =>
       BuildAvaloniaApp()
           .UseAutoDetectedConsole()
           .StartWithConsoleLifetime(args);
   ```
3. **Browser-only differences:** guard code that can't work in a browser tab (exiting the process, blocking waits, threads, real file access) with `OperatingSystem.IsBrowser()`.

## Run it
`dotnet run` starts the WebAssembly dev server and prints the URL to open.

**Debugging:** set this project as the startup project and press F5 in Visual Studio. `Properties/launchSettings.json` opens the browser and attaches the debugger to the app's C# code.

## Sample files
Put files in `wwwroot/samples/` to ship them with the app. They appear in the app's in-memory file system at `/samples`, so `File.OpenRead("samples/cat.png")` and the open-file dialog find them. This needs net11 or later. The file system lives in memory: changes are lost on reload, and the user's own disk isn't reachable.

## Publish
```
dotnet publish -c Release -o <folder>
```
`<folder>/wwwroot` is the site. Host it on any static web server. For GitHub Pages, drop the `*.br`/`*.gz` files (Pages compresses on its own) and add an empty `.nojekyll` file, without which Pages drops `_framework`.

## The page
`wwwroot/index.html` and `wwwroot/main.js` load xterm.js and its fit, unicode11, clipboard, image and webgl addons from jsDelivr, register the terminal as `globalThis.consolonia`, and start .NET. Change them as you like.

- **Images:** when the page registers `@xterm/addon-image`, Consolonia draws decoded images as real pixels (sixel).
- **Skia:** apps that use Skia (`UseSkia()`, `UseConsoloniaImaging()`) need a head made with `consolonia.browserapp.images`. It links Skia into the .NET runtime (`WasmBuildNative`), which needs the `wasm-tools` workload for the SDK doing the build (the build error names the one to install) and makes Debug builds slower. On net11 it also references SkiaSharp 4, because Avalonia 12's SkiaSharp 3 has no WebAssembly build for net11's Emscripten. Heads made with `consolonia.browserapp` need no workload.

## Known gaps
- **Clipboard:** copying works through OSC 52 and xterm's clipboard addon. Pasting works through the browser's own paste. The app can't read the system clipboard.
- **Keys:** xterm.js reports no key releases and no Alt on its own.
- **Files:** the app sees the browser's empty in-memory filesystem.
