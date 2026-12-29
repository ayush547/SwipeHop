# Roadmap

## Done
1. Swipe left/right to switch windows
2. Slide, reveal and fade animations
3. Swipe up/down for Task View and desktop, and the edge glow
4. Review for leaks, performance and failure cases
5. Logo, splash, settings window with device check and gesture demo, start with Windows, capped local log
6. MIT license, chosen over GPL-3.0 and non-commercial: closed paid copies are acceptable
7. Left/right per display, and Shift + swipe to reorder; both tested by the user on two displays
8. README, with an animated demo, and privacy policy

## Now
Daily-use trial for a few days. If it doesn't feel better than the built-in swipe, stop here.

## Next
1. **Usable by anyone:** scaling checks (100% and 150%).
2. **GitHub beta:** one build workflow that produces a zip, testers with other laptops, then make the repo public. SignPath Foundation offers free signing for open source; until then the zip may show a Windows warning.
3. **Microsoft Store:** MSIX and listing. `PRIVACY.md` must be public before submitting (a policy is required for Win32 apps), and updated if the app starts using new data. Keep "macOS-style" to the description, not the title (policy 10.1.1). The account, ID check and submission are done by the owner.
   In the package, "start with Windows" must use the `StartupTask` API instead of the Run key.

## Decisions
- **Installer:** MSIX through the Store, which signs and hosts it. GitHub gets source and a zip. No separate EXE/MSI installer, as that needs our own certificate and hosting.
- **.NET is bundled**, so users have nothing else to install.
- **One window is both onboarding and settings.** It requires Windows 11 and a precision touchpad, and says so if either is missing. It guides the user to Windows' touchpad settings and never changes them: there is no supported API, and a Store app's registry writes go to a private copy.
- **Left/right stays on the cursor's display**, like separate Spaces per display on a Mac. No setting for it.
- **Shift + swipe reorders windows.** Chosen over a list in settings, which is slow to use, and the taskbar's order, which has no supported way to read it.
- **Menu is Settings, Open log, Exit**, and a click on the tray icon opens settings. No pause (Exit does the job) and no sensitivity setting unless testers need it.
- **Log is local only**, 1 MB at most, with no window titles; app names only when a switch fails.

## Known limits, accepted for now
- With focus on another display, a swipe steps from the front window on the cursor's display, so an always-on-top window there counts as the current one.
- If SwipeHop is turned off in Windows' Startup apps list, settings still shows "Start with Windows" ticked.
- Protected video may flash black for about 0.2 s when a window fades in over it.
- Swipe up/down may not work while an administrator app is in front.
- Another app may show for 10-30 ms when returning from the desktop.
- The glow may be hidden behind Task View. Not confirmed.
