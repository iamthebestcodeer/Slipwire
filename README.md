# Slipwire

Thirty precision courses built in C# with Raylib-cs and .NET 11 Native AOT.

[![Slipwire gameplay showing a coin saved on green and kept after a collision](docs/preview.gif)](https://raw.githubusercontent.com/iamthebestcodeer/Slipwire/main/docs/gameplay.mp4)

[Watch the full gameplay video with sound](https://raw.githubusercontent.com/iamthebestcodeer/Slipwire/main/docs/gameplay.mp4) · 18 seconds · 60 FPS

Use WASD or the arrow keys to dodge the blue patrols, collect every gold coin and reach the flag. Touch any green tile to save the coins you have collected, even at the start or an incomplete finish. After a death, you keep those coins and respawn at the start or the middle checkpoint if activated. Watch for spinning arms and crossing patrols. The start and finish can be on any side of the board. A gold segment under the course title marks a stage cleared without dying. The timer starts with your first move.

- R retries the stage. It clears saved coins and the checkpoint but keeps your death count.
- Esc or P pauses. Press N while paused to start a fresh run.
- M toggles sound. Pausing lowers the music and shows your time.
- F11 toggles borderless fullscreen.
- Enter starts another run after victory.

## Autosave

Each pickup, checkpoint, death and level clear is saved immediately. Closing the game also records your current position and time. Reopen the game and press Esc to resume a paused run. Coins picked up since your last green tile survive quitting, but you still lose them on death. Starting a new run replaces your previous run.

Windows stores the save in `%LOCALAPPDATA%\Slipwire\progress.json`. Linux uses `$XDG_DATA_HOME/Slipwire/progress.json`, usually `~/.local/share/Slipwire/progress.json`. The AppImage and Debian package share the same save for each user.

## Play a release

[GitHub Releases](https://github.com/iamthebestcodeer/Slipwire/releases/latest) provides self-contained x64 builds. No .NET installation is required to play.

- On Windows, run the setup executable and launch Slipwire from the Start menu. The installer is unsigned and installs for your user account.
- On Linux, make the AppImage executable and run it, or install the Debian package with `sudo apt install ./slipwire_1.0.2_amd64.deb`. Both require a graphical desktop, OpenGL and glibc 2.38 or newer. Use `--appimage-extract-and-run` if FUSE is unavailable.

## Build on Windows x64

Run `play.cmd`. It runs an adjacent packaged executable or the local Release publish. For a first build from source, install the .NET 11 SDK and Visual Studio with the Desktop development with C++ workload and Windows SDK. The launcher builds automatically if the executable is missing. Rebuild after source changes with `dotnet publish Slipwire.csproj -c Release -r win-x64`.

## Build on Linux x64

Install the .NET 11 SDK, clang and zlib development headers to build from source.

```bash
dotnet publish -c Release -r linux-x64
./play.sh
```

The launcher selects the integrated GPU at PCI 00:02.0 when available on display 0. Keep the native library and assets alongside the executable.

## Packaging

On Linux, install `squashfs-tools`, `dpkg-dev` and `curl`, then run `./packaging/linux.sh`. The script builds a fresh Native AOT executable and places both packages in `dist/`. It verifies the AppImage runtime against a pinned SHA-256. Supply that runtime via `APPIMAGE_RUNTIME` if the upstream continuous build changes.

On Windows, install NSIS, publish the Windows binary as described above, create the `dist` directory, and run `makensis packaging/windows.nsi`. The Windows workflow checks installation, simulation performance and uninstallation.

## Development

- `src/Gameplay` contains the courses, patrol paths, movement, collision rules and scoring.
- `src/Presentation` renders the game and plays music and sound cues.
- `src/Platform` handles input sampling and frame timing.
- `src/Program.cs` connects the game loop to Raylib.
- `tests` runs the simulation without a window, audio device or graphics driver.

Run `dotnet run --project tests -c Release` to verify every route, checkpoints, perfect clears and repeated late-game deaths.

Windows and Linux use the full CPU set available to the process. The renderer targets 120 FPS with fixed 120 Hz gameplay. Use `./play.sh --benchmark --1080p` or `play.cmd --benchmark --1080p` for 18,000 measured frames on the last course after 60 warmup frames. The benchmark repeatedly drives into a patrol and exits automatically. On Linux, frame statistics are printed every 1,200 frames.

Run `./play.sh --tour` or `play.cmd --tour` to cycle through all 30 courses, check track playback and return to the opening track. Each course has a dedicated stereo loop. Tracks crossfade on level changes and continue through retries.

The grid and patrol anchors live in `src/Gameplay/Levels*.cs`. The music is pre-rendered. Run `python3 tools/soundtrack.py` with NumPy, SciPy and FFmpeg installed to regenerate it from the original arrangements.

Space Grotesk is distributed under the SIL Open Font License in assets/OFL.txt.

## Publish a release

Push a semantic version tag such as `v1.0.0` on the desired commit. GitHub Actions builds on Windows and Linux, checks the installer and both Linux packages, then publishes those exact artifacts and SHA256SUMS as a GitHub release. Branch and pull request builds only run checks and upload build artifacts.
