### Automatic saving and resume

Slipwire now saves your run on this device after every coin pickup, checkpoint, collision and level clear. Closing the game also saves your position and time. Press Esc on the pause screen to resume. Green tiles still protect your coins from being lost on death. Starting a new run replaces the previous save.

Slipwire has 30 original courses, 30 electronic tracks, checkpoint saves within levels and a gold mark for every deathless clear. The game targets 120 FPS and runs a fixed 120 Hz simulation.

### Choose your build

- **Windows x64** — Run the setup executable, then open Slipwire from the Start menu. This per-user installer is unsigned. Uninstall through Installed Apps.
- **Linux x86-64 AppImage** — Make the file executable and launch it. If FUSE is unavailable, add `--appimage-extract-and-run`.
- **Debian or Ubuntu amd64** — Run `sudo apt install ./slipwire_@VERSION@_amd64.deb` and open Slipwire from the applications menu.
- **Web** — [Play in your browser](https://iamthebestcodeer.github.io/Slipwire/), or host the `-web.zip` on any static site. It is the itch.io HTML5 upload. Progress is saved in the browser.

Desktop builds use .NET 11 Native AOT and include the game assets. No .NET runtime installation is required. Linux builds require glibc 2.38 or newer, an X11 or XWayland display, and OpenGL. SHA-256 checksums are included.

### Controls

Move with WASD or the arrow keys. Collect every coin and reach the finish flag. Press R to retry, Esc to pause, M to toggle sound, or F11 for fullscreen.
