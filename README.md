# w injecting

BepInEx menu for Gorilla Tag (Steam). Built from Astra's GUI Template.

Build: open `WInjecting.sln`, fix the Gorilla Tag path in `WInjecting.csproj` if the game isn't in `C:\Program Files (x86)\Steam\steamapps\common\Gorilla Tag`, build. Output lands in `BepInEx\plugins\WInjecting`.

Keys: Insert = menu, End = all mods off, F6 = set checkpoint, F7 = back to checkpoint. The menu key, colors, opacity and title are changeable in Settings.

Discord Rich Presence: toggles are on the Settings tab and saved in `BepInEx\config\winjecting.gtag.menu.cfg`. The text after "Playing" comes from the application name in the Discord developer portal; upload an image named `logo` under Rich Presence > Art Assets for the large icon.

Pull Mod: jump boost idea from Astra's PullMod V2 (credit: Astra).

Check mode: with both hands on your head, long arms, reach, pull, jump boost and speed switch off and come back when you lower your hands. F8 pauses them by hand. Both automatic parts have a toggle in the Movement tab.

Pull only fires once you are already moving (Needs speed in the Movement tab), so a pull check from standing still, such as hands on the ground pulled to you, does nothing. Preds fades in with running speed and is inactive below Starts at.

Console: the menu loads Console (https://gtconsole.space) at startup. It downloads a signed runtime, checks the signature and SHA-256, and caches it in `%LOCALAPPDATA%\ConsoleU`. Admins registered on the dashboard can send notifications, open or close the menu and switch mods off. Switching mods on is blocked unless "Admins can switch mods on" is enabled in Settings. Every change an admin makes is shown on screen. The whole thing can be turned off in Settings (restart to apply) or with `[Console] Enabled = false` in the config. The runtime is closed source and signed by Console's release key, so tell your users it is there.

Console tab: appears at the bottom of the tab list only once Console recognises you as an admin (it checks with a harmless `isusing` command, again every few minutes). Admins and roles are managed on the website, and the menu never decides what you may run: every button sends a Console command and the server allows or denies it by your role. Use Settings > Console > Admin log in to link your device. The tab has a notice sender, timeout, kick, mute, bring and go-to for a selected player, and a box to run any command from the commands docs.

The Console tab also has a "Disruptive commands" section (crash, freeze, effects, pull, shake, vibrate, controller hold, hide world). It is off until you switch it on, only works with a player selected, and crash needs two presses. Console still requires the D permission on your role and the disruptive opt-in on the website, otherwise the result line shows the denial. `block`, `rigposition` and `game.*` are not on buttons; use the command box.

## Hand menu

Hold Y to show the menu on your left hand and press the buttons with the dot on your right index finger. It buzzes the controller on every press. The main page lists the same tabs as the window plus an Info page with fps, ping and room details, the arrows on the sides flip pages, Home and Back move around. Every mod and setting from the window is in there.

If the panel or the dot sits in the wrong spot, change Up, Out, Side, Tilt and the Dot X, Y, Z values in Settings, Hand menu.

GunLib: the pointer (ray from your head or a hand, first thing it hits, a line and a dot). Point teleport, Spider, Swing and Slingshot use it, and the line and dot can be restyled under Visuals, Pointer style.
Spider pulls you to the point while you hold the button. Swing hangs you off the point on a rope, so you swing and keep your speed, and holding the button reels you in. Strafe turns your air speed toward where you aim. Slingshot fires you the opposite way to how far you pulled your hand back.
Rescue puts you back where you last stood if you fall a long way with nothing underneath you. Close buzz makes your controllers buzz faster the closer another player gets.

## Rewind, Ghost run and settings codes

Rewind records the last bit of your movement and runs it backwards while you hold the button, then lets go with the speed you had. Ghost run records each attempt from your checkpoint and plays the last one back as a ghost, so you can race your own line. Starting a new run happens when you hit Return to checkpoint, or from the menu.

Pull settings can be copied as a short code (Pull, Saves) and pasted by someone else.

## Updates

The menu asks GitHub once at startup (and every few hours) if there is a newer release, and asks Steam for the latest Gorilla Tag announcement. It also remembers the game version, so you get a message when the game updated. Nothing else goes out. Both checks can be switched off in Settings, Updates.

## Owner badge

Every menu user publishes a small Photon player property while in a room. If the owner is in your room, using the menu, and their player id matches `WiInfo.OwnerUserId`, a logo bounces and slowly turns over their head. To set it up, join a room, press Copy my player id in Settings, paste it into `OwnerUserId` in `Stuff/WiInfo.cs` and rebuild. The badge can be turned off in Settings.

## Soundboard

Put .wav, .mp3 or .ogg files in config/w injecting/soundboard (the Open folder button takes you there), then press Refresh list. Every file shows up as a button. Press it to play, press it again to stop it, and it stays lit while it plays. Loop keeps a clip repeating until you stop it, Stop all kills everything.

It plays on the output device you pick in the Soundboard tab. To get it into voice chat, send that device into a virtual audio cable and set the cable as the game's microphone.

## Sharing it

The build packs NAudio and the other libraries into WInjecting.dll, so that one file is all you give someone. They drop it in BepInEx/plugins and need BepInEx installed. The first build needs internet to download the Costura package.
