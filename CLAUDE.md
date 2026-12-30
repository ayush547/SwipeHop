# SwipeHop
Three-finger touchpad app switcher for Windows 11, aimed at non-technical users. C#, .NET 10, WinForms for the tray icon, direct Win32 calls, no packages, no admin rights. See ROADMAP.md for status and next steps.

## Principles
- Rely on Windows' own behavior (Win+Tab, Win+D) and change users' Windows setup as little as possible.
- Prefer the simple, elegant fix. Read the actual window state instead of keeping flags.
- One swipe is one step, whatever the distance. Window order is fixed, not most recently used. Minimized windows are skipped by design.
- Left/right only switches windows on the display the cursor is on, even if focus is on another. Up/down are Windows' own and affect all displays.
- Shift + left/right moves the current window one place in the order, following the fingers: swiping left moves it left. The order lasts until SwipeHop restarts.

## Code map
- `Touchpad`: raw input to finger positions. `SwipeDetector`: positions to one swipe.
- `WindowSwitcher`: window list, order and focus. `Transition`: slide, reveal and enter animations.
- `SettingsWindow`: setup (device check, turning off Windows' own swipes if they're on, gestures, start with Windows) until "Done" is clicked once (`HKCU\Software\SwipeHop`, `SetUp`), then a settings page whose switch applies at once. The check and touchpad pages take over at any time if something needs fixing. Opens when the user starts the app (again, if it is already running), from the tray, or at sign-in only if something needs fixing. `Rows`: its card-like rows. `GestureDemo` and `TouchpadSteps`: the pictures in it. `docs/demo.webp` in the README is `GestureDemo` rendered off-screen (dark, 656 x 510 centred on 720 x 560 with rounded corners, 25 fps, one 14.4 s loop, lossless WebP): render it again if the guide changes. `SwipeHop.svg` is the logo's source; `SwipeHop.ico` and `SwipeHop.png` are rendered from it. `Log`: local diagnostics, 1 MB at most.
- `Startup`: start with Windows, for the zip (Run key) and the Store package (startup task). `package/`: the Store manifest, and the script that makes its icons and MSIX. `.github/workflows/build.yml`: makes the zip and MSIX; a `v*` tag also drafts a release with the zip.
- `ShellGestures`: swipe up/down, restoring from the desktop. `EdgeGlow`: cue when there is nothing further. `OrderCue`: dots showing where Shift + swipe moved a window. `Splash`: logo when the user opens the app, not at sign-in (`--startup`). All three use `FadingOverlay`.

## Learned the hard way
- Setting `Form.TopMost` activates the window even if the value is unchanged. Only set it on a real change.
- Focus: Windows refuses `SetForegroundWindow` from the background unless the process sent the latest input, so `Activate` sends an empty mouse event first.
- Previews (DWM thumbnails) match `DWMWA_EXTENDED_FRAME_BOUNDS`, not `GetWindowRect`. Later-registered previews draw on top.
- Win+D minimizes every window that has a minimize button; others, such as dialogs, stay "open" behind the desktop.
- Win+D again restores them. Restoring focuses the right one, then stacks others above it for a moment (seen on build 26300); `KeepFocusedOnTop` corrects this.
- Task View's foreground window class is `XamlExplorerHostIslandWindow`; the desktop's is `Progman` or `WorkerW`.
- Registry value `ThreeFingerSlideEnabled` = 0 means Windows' three-finger swipes are set to "Nothing". Otherwise SwipeHop ignores all swipes, so check this first if a Windows update stops it working. Undocumented; only read it.
- MSIX apps get a private copy of most HKCU writes, so a Store build can't change touchpad settings; guide the user to Settings instead. Files they create in AppData are hidden from other apps too, so its log is in the package's `LocalState`.
- Programs started from an MSIX app can inherit its package identity, so `Startup.IsPackaged` looks for the manifest file instead.
- Store versions can't start with 0, and the fourth number must be 0.

## Checking changes
- Build with no warnings, then read `%LOCALAPPDATA%\SwipeHop\swipehop.log`: failed switches, slow frames, errors. It continues across launches. Keep window titles out of it, and app names except on failures.
- Look and feel is checked by the user: give a short list of steps and expected results.
- Don't capture the screen or pop up test windows while the user is working. Render off-screen instead. `DrawToBitmap` hides overlapping controls, so also check that sibling bounds don't intersect.
