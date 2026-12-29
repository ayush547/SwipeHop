# SwipeHop
Three-finger touchpad app switcher for Windows 11, aimed at non-technical users. C#, .NET 10, WinForms for the tray icon, direct Win32 calls, no packages, no admin rights. See ROADMAP.md for status and next steps.

## Principles
- Rely on Windows' own behavior (Win+Tab, Win+D) and change users' Windows setup as little as possible.
- Prefer the simple, elegant fix. Read the actual window state instead of keeping flags.
- One swipe is one step, whatever the distance. Window order is fixed, not most recently used.

## Code map
- `Touchpad`: raw input to finger positions. `SwipeDetector`: positions to one swipe.
- `WindowSwitcher`: window list, order and focus. `Transition`: slide, reveal and enter animations.
- `ShellGestures`: swipe up/down, restoring from the desktop. `EdgeGlow`: cue when there is nothing further.

## Learned the hard way
- Focus: Windows refuses `SetForegroundWindow` from the background unless the process sent the latest input, so `Activate` sends an empty mouse event first.
- Previews (DWM thumbnails) match `DWMWA_EXTENDED_FRAME_BOUNDS`, not `GetWindowRect`. Later-registered previews draw on top.
- Win+D minimizes every window. Restoring focuses the right one, then stacks others above it for a moment (seen on build 26300); `KeepFocusedOnTop` corrects this.
- Task View's foreground window class is `XamlExplorerHostIslandWindow`; the desktop's is `Progman` or `WorkerW`.
- Registry value `ThreeFingerSlideEnabled` = 0 means Windows' three-finger swipes are set to "Nothing". Undocumented; only read it.
- MSIX apps get a private copy of most HKCU writes, so a Store build can't change touchpad settings; guide the user to Settings instead.

## Checking changes
- Build with no warnings, then read `swipehop.log` beside the exe: failed switches, slow frames, errors. It restarts on every launch.
- Look and feel is checked by the user: give a short list of steps and expected results.
- Don't capture the screen or pop up test windows while the user is working. Render off-screen instead.
