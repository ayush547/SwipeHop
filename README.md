<p align="center"><img src="SwipeHop.png" width="112" alt="SwipeHop logo"></p>
<h1 align="center">SwipeHop</h1>
<p align="center">Switch apps on Windows 11 with a three-finger swipe, much like full-screen apps on a Mac.</p>

<p align="center"><img src="docs/demo.webp" width="480" alt="Animation of the gestures: swipe left or right to switch apps, up to see all windows, down to show the desktop, and Shift with left or right to reorder apps."></p>

One swipe moves to the next app, with a smooth animation. There's no app list to look through and nothing to hold down.

## Gestures

| Three-finger swipe | What it does |
|---|---|
| Left or right | Switch to the next or previous app |
| Up | See all windows |
| Down | Show the desktop; swipe up to bring your windows back |
| Shift + left or right | Move the current app one place in the order |

- **The order stays put.** Your oldest window is on the left and the newest on the right, unless you move them.
- **Each display has its own apps.** Swiping left or right only affects the display your cursor is on.
- **Minimized apps are skipped.** Restore one to include it.
- **A glow at the edge** means there's nothing further that way.

## What you need

- Windows 11
- A precision touchpad, which most Windows 11 laptops have. SwipeHop checks this for you when it opens.

## Install

**[Get SwipeHop from the Microsoft Store](https://apps.microsoft.com/detail/9MT3KDXVFBZ9)**. It's free, and the Store keeps it up to date.

Open SwipeHop and follow the steps on screen. Windows uses the same swipes, so SwipeHop shows you how to turn its own off: in touchpad settings, open **Three-finger gestures** and set **Swipes** to **Nothing**.

SwipeHop then runs quietly near the clock. Click its icon to open settings.

### Without the Store

1. Download the zip from [Releases](https://github.com/ayush547/SwipeHop/releases) and extract it to a folder you'll keep.
2. Open `SwipeHop.exe`. Windows may warn you because the zip version isn't signed: choose **More info**, then **Run anyway**.

## Uninstall

- **From the Store:** right-click SwipeHop in Start and choose **Uninstall**.
- **From the zip:** in SwipeHop's settings, turn off **Start with Windows**. Right-click its icon near the clock and choose **Exit**, then delete the SwipeHop folder. To remove its log too, delete `%LOCALAPPDATA%\SwipeHop`.

Then, in Windows' touchpad settings, set the three-finger **Swipes** back to what you prefer.

## Known limits

- Swipes may not work while an app running as administrator, such as Task Manager, is in front. Click another app and they work again.
- Swiping up or down affects all displays, because those are Windows' own features.
- The app order resets when SwipeHop restarts.
- Protected video may flash black for a moment during a switch.

## Privacy

SwipeHop collects nothing and never connects to the internet. See the [privacy policy](PRIVACY.md).

## Something not working?

Open an [issue](https://github.com/ayush547/SwipeHop/issues) with your laptop model and what happened. The log often helps: right-click SwipeHop's icon and choose **Open log**. It contains no window titles, but it can name an app that SwipeHop failed to switch to, so look through it before sharing.

## Build it yourself

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```
dotnet publish -c Release -r win-x64 --self-contained -o bin/Publish
```

## License

[MIT](LICENSE)
