# Roadmap

## Done
- Swipe left/right to switch apps on each display, with Shift to reorder them
- Swipe up/down for all windows and the desktop, and a glow when there is nothing further
- Setup and settings in one window, with a device check and an animated guide
- Start with Windows, and a small local log
- README and privacy policy

## Next
1. **Beta on GitHub:** run the automatic build and publish its zip, testing on other laptops and at 100% and 150% scaling, and signing if SignPath Foundation accepts the project.
2. **Microsoft Store:** the MSIX builds but hasn't been installed yet: check start with Windows, Open log and the icons. Put the identity from Partner Center in `package/AppxManifest.xml`. Once live, make the Store the main download in the README. `PRIVACY.md` must be public first, and updated if the app starts using new data.

## Decisions
- **Installer:** MSIX through the Store, which signs and hosts it. GitHub gets source and a zip. No separate EXE/MSI installer, as that needs a paid certificate and hosting.
- **.NET is bundled**, so users have nothing else to install.
- **One window is both onboarding and settings.** It requires Windows 11 and a precision touchpad, and says so if either is missing. It guides the user to Windows' touchpad settings and never changes them: there is no supported API, and a Store app's registry writes go to a private copy.
- **Left/right stays on the cursor's display**, like separate Spaces per display on a Mac. No setting for it.
- **Shift + swipe reorders windows.** Chosen over a list in settings, which is slow to use, and the taskbar's order, which has no supported way to read it.
- **Menu is Settings, Open log, Exit**, and a click on the tray icon opens settings. No pause (Exit does the job) and no sensitivity setting unless testers need it.
- **Log is local only**, 1 MB at most, with no window titles; app names only when a switch fails.

## Known limits
- With focus on another display, a swipe steps from the front window on the cursor's display, so an always-on-top window there counts as the current one.
- The order of windows resets when SwipeHop restarts.
- If SwipeHop is turned off in Windows' Startup apps list, the zip version's settings still show "Start with Windows" on.
- Protected video may flash black for about 0.2 s when a window fades in over it.
- Swipes may not work while an administrator app, such as Task Manager, is in front: Windows keeps input for those apps away from normal ones. Not confirmed for left/right.
- Another app may show for 10-30 ms when returning from the desktop.
- The glow may be hidden behind Task View. Not confirmed.
