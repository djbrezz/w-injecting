# w injecting

Gorilla Tag Menu. Built from Astra's GUI Template. (credits to astra)

Build: open `WInjecting.sln`, fix the Gorilla Tag path in `WInjecting.csproj` if the game isn't in `C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag`, build. Output lands in `BepInEx\plugins\WInjecting`.

Keys: Insert = menu, End = all mods off, F6 = set checkpoint, F7 = back to checkpoint. The menu key, colors, opacity and title are changeable in Settings. (checkpoint might be broken, also it was made by ai so shush)

Discord Rich Presence: toggles are on the Settings tab and saved in `BepInEx\config\winjecting.gtag.menu.cfg`. The text after "Playing" comes from the application name in the Discord developer portal; upload an image named `logo` under Rich Presence > Art Assets for the large icon.

Bypass Checks: with both hands on your head, long arms, reach, pull, jump boost and speed switch off and come back when you lower your hands. F8 pauses them by hand. Both automatic parts have a toggle in the Movement tab.

Pull only fires once you are already moving (Needs speed in the Movement tab), so a pull check from standing still, such as hands on the ground pulled to you, does nothing. Preds fades in with running speed and is inactive below Starts at.

Console: the menu loads Console (https://gtconsole.space) at startup. It downloads a signed runtime, checks the signature and SHA-256, and caches it in `%LOCALAPPDATA%\ConsoleU`. Admins registered on the dashboard can send notifications, open or close the menu and switch mods off. Switching mods on is blocked unless "Admins can switch mods on" is enabled in Settings. Every change an admin makes is shown on screen. The whole thing can be turned off in Settings (restart to apply) or with `[Console] Enabled = false` in the config. The runtime is closed source and signed by Console's release key, so tell your users it is there.

Console tab (only for console admins): appears at the bottom of the tab list only once Console recognises you as an admin (it checks with a harmless `isusing` command, again every few minutes). Admins and roles are managed on the website, and the menu never decides what you may run: every button sends a Console command and the server allows or denies it by your role. Use Settings > Console > Admin log in to link your device. The tab has a notice sender, timeout, kick, mute, bring and go-to for a selected player, and a box to run any command from the commands docs.

## Hand menu

Go to realeases if you want the hand menu or the gui only (hand menu with be named just "w injecting" while the gui only will have a different name).

If the panel or the dot sits in the wrong spot, change Up, Out, Side, Tilt and the Dot X, Y, Z values in Settings, Hand menu. (useful and not useful)

(this desc was written by ai just a lil cause i gave it the file but i also wrote this desc too)
