# Roadmap

## Done
1. Swipe left/right to switch windows
2. Slide, reveal and fade animations
3. Swipe up/down for Task View and desktop, and the edge glow
4. Review for leaks, performance and failure cases
5. MIT license, chosen over GPL-3.0 and non-commercial: closed paid copies are acceptable

## Now
Daily-use trial for a few days. If it doesn't feel better than the built-in swipe, stop here.

## Next
1. **Usable by anyone:** first-launch setup, start with Windows, pause, sensitivity, multi-monitor and scaling checks, app icon.
   Setup must detect that Windows' own three-finger swipes are still on, as left/right would fire twice.
2. **GitHub beta:** README, one build workflow, testers with other laptops. SignPath Foundation offers free signing for open source.
3. **Microsoft Store:** MSIX, privacy policy (required for Win32 apps), listing. Keep "macOS-style" to the description, not the title (policy 10.1.1). The account, ID check and submission are done by the owner.

## Decide at packaging
- Bundle .NET (large download) or require it to be installed.
- Move the log to a writable folder; beside the exe won't work for a Store install.

## Known limits, accepted for now
- Protected video may flash black for about 0.2 s when a window fades in over it.
- Swipe up/down may not work while an administrator app is in front.
- Another app may show for 10-30 ms when returning from the desktop.
- The glow may be hidden behind Task View. Not confirmed.
