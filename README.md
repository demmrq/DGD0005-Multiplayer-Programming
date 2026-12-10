# DUO-BOT

DUO-BOT is a 2-player online co-op puzzle platformer made for the DGD0005 Multiplayer Programming course. Two robots, Bolt and Nut, escape a factory through 6 levels. Every level needs both players: one holds a button while the other crosses a bridge, one turns on a charger so the other can ride a lift, and both must stand in the exit to finish.

## Videos

- Part A, dedicated server: https://youtu.be/Hm0KhFhlkYo
- Part B, listen server: https://youtu.be/Kco9_72y7fI
- Trailer: https://youtu.be/NlqOmt9u8Do

## Two versions

The game is the same in both versions (same levels, rules and scenes). Only the network setup differs. Each branch has its own README with step-by-step instructions.

| Version | Branch | In short |
|---|---|---|
| Dedicated server | [`dedicated`](https://github.com/demmrq/DGD0005-Multiplayer-Programming/tree/dedicated) | A separate server program (`StartServer.bat`, port 7770) runs the game. Both players join it by IP and port. |
| Listen server | [`listen`](https://github.com/demmrq/DGD0005-Multiplayer-Programming/tree/listen) | One player hosts and plays at the same time. The friend joins with a Relay join code or by IP on the same network. |

## Versions used

- Unity 6000.3.2f1 (URP 2D, new Input System)
- FishNet 4.7.4
- Unity Transport through FishyUnityTransport
- Unity Multiplayer Services 2.5.0 (Relay)

## Quick start

1. Clone the repository into a short path such as `C:\DuoBot` (long Windows paths break Unity's package import).
2. Check out the branch you want: `git checkout dedicated` or `git checkout listen`.
3. Open the folder with Unity Hub and Unity 6000.3.2f1.
4. Open `Assets/Scenes/MainMenu.unity`, then follow the README of that branch.

## Team

| Name | Student number |
|---|---|
| Demir Özpak | 2400004554 |
| Osman Özay | 2400004965 |
