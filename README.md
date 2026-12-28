# Stacklands Touchscreen Improvements

Improves UX for [Stacklands](https://store.steampowered.com/app/1948280/Stacklands/) on touch-enabled devices.

* Menu items are now clickable with touch controls
* New "Menu" button in-game, which functions as if the `Esc` button was pressed.

I'm more than open to suggestions and improvements. I like this game a lot and appreciate how easy it was to freely mod it. Feel free to fork this repo or open a PR if you want to build on top of it!

## Installing from source (Windows)

You need Stacklands on Steam and the [.NET SDK](https://dotnet.microsoft.com/download) (7.0 or newer).

1. Clone or download this repo.
2. If Stacklands isn't in Steam's default folder, change the path in `Mod.csproj.user`.
3. Run `dotnet build` in the repo folder.
4. Close the game, then create the folder `%USERPROFILE%\AppData\LocalLow\sokpop\Stacklands\Mods\stacklands_touchscreen`.
5. Copy `manifest.json` and `bin\Debug\netstandard2.1\StacklandsTouchscreen.dll` into that folder and start the game.

If you have Python, `python build.py` does steps 3 to 5 for you, apart from closing and starting the game.

## Troubleshooting

Turn on `debug_logging` in the mod's options to record touches and button taps in the game's log, `%USERPROFILE%\AppData\LocalLow\sokpop\Stacklands\Player.log`. Please include that file when you report a problem.

## Publishing to the Steam Workshop

1. Install the mod from source, with an optional `icon.png` (512x512 recommended) in the installed mod folder.
2. In the game, open the mod's options and click **Upload Mod**. The first upload creates a `workshop.txt` in the installed mod folder. Copy it into this repo, because later updates need it.
3. If the game warns about `config.json`, choose **Delete config.json & Upload** so players get the default settings.
4. On the mod's Steam page, add a description and set the visibility to **Public**.

See the [official publishing guide](https://modding.stacklands.co/en/latest/guides/publishing.html) for more.
