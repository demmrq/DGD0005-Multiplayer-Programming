# DUO-BOT: Listen Server Version

DUO-BOT is a 2-player online co-op puzzle platformer made for the DGD0005 Multiplayer Programming course. Two robots, Bolt and Nut, escape a factory through 6 levels, and every level needs both players.

This branch (`listen`) is the **listen server** version: one player is the host (server and player at the same time), the other player joins as a guest.

## Versions

- Unity 6000.3.2f1 (URP 2D, new Input System)
- FishNet 4.7.4
- Unity Transport through FishyUnityTransport (embedded in `Packages/com.alven.fishnet.unitytransport`)
- Unity Multiplayer Services 2.5.0 (Relay)

## 1. Open the project

1. Install Unity Hub and Unity **6000.3.2f1**.
2. Clone this repository into a short path, for example `C:\DuoBot`. Do not use the Desktop, OneDrive or nested folders: Windows paths longer than 260 characters break Unity's package import.
3. Check out this branch: `git checkout listen`.
4. Unity Hub > **Add** > select the project folder > open it with 6000.3.2f1. The first import takes a few minutes. If Unity shows a Burst error the first time, close Unity and open the project again.
5. The first scene is `Assets/Scenes/MainMenu.unity`.

## 2. Make a build

1. **File > Build Profiles > Windows > Build**.
2. Choose the folder `Builds/Windows` inside the project, so the game is `Builds/Windows/DuoBot.exe`. The `Builds/` folder is ignored by git.
3. Copy the `Builds/Windows` folder to the second computer (or build on both computers).

## 3. Play online with a join code (Relay)

1. Host: run `DuoBot.exe`, choose **PLAY ONLINE > HOST GAME**. A join code appears.
2. Send the code to your friend.
3. Guest: run `DuoBot.exe`, choose **PLAY ONLINE**, type the code, press **JOIN**.
4. No port forwarding is needed: the connection goes through Unity Relay (bonus).

## 4. Play on the same network (LAN)

1. Host: choose **LOCAL NETWORK > HOST LOCAL**.
2. Find the host's IP address with `ipconfig` (IPv4 address) on the host computer.
3. Guest: choose **LOCAL NETWORK**, type `HOSTIP:7770` under **JOIN BY IP AND PORT** (for example `192.168.1.20:7770`) and press **Enter**.
4. When Windows asks about the firewall on the host computer, allow the game.

## 5. Lobby and levels

1. Both players meet in the lobby.
2. Only the host picks the level and presses **START**. The guest waits.
3. During a level, only the host can send both players back to the lobby from the **Esc** menu.

## 6. Controls

| Key | Action |
|---|---|
| A / D or arrows | Move |
| Space or W | Jump |
| E | Use a charger; hold to pull a crate |
| R | Respawn at the last checkpoint |
| Esc | In-game menu |
| F8 | Toggle 150 ms latency simulation |
| F9 | Test cheat: teleport 8 units forward |

The round-trip time (RTT) to the host is shown in the top-left corner.

## 7. Authority and the host advantage

- The host is the server: doors, buttons, bridges, lifts, chargers and the exit are decided on the host.
- Each player moves its own robot. The host validates the guest's movement speed: press **F9** on the guest and the teleport is refused, the robot snaps back and **CHEAT REFUSED** is shown.
- The host's own robot is **not** validated, because nobody checks the host. Press **F9** on the host and the teleport works.

## 8. Latency

1. The host has about 0 ms RTT. The guest feels the full network delay.
2. Press **F8** on the guest: its RTT goes up by about 150 ms and buttons, doors and bridges react later on the guest's screen. The guest's own robot still moves immediately.

## 9. When the host leaves

If the host closes the game or leaves, the guest is disconnected and returns to the main menu with the message **DISCONNECTED FROM HOST**.
