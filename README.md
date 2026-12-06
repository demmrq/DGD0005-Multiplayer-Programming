# DUO-BOT: Dedicated Server Version

DUO-BOT is a 2-player online co-op puzzle platformer made for the DGD0005 Multiplayer Programming course. Two robots, Bolt and Nut, escape a factory through 6 levels, and every level needs both players.

This branch (`dedicated`) is the **dedicated server** version: a separate server program runs the game, and both players are clients. Nobody plays on the server.

## Versions

- Unity 6000.3.2f1 (URP 2D, new Input System)
- FishNet 4.7.4
- Unity Transport through FishyUnityTransport (embedded in `Packages/com.alven.fishnet.unitytransport`)
- Unity Multiplayer Services 2.5.0 (Relay)

## 1. Open the project

1. Install Unity Hub and Unity **6000.3.2f1**.
2. Clone this repository into a short path, for example `C:\DuoBot`. Do not use the Desktop, OneDrive or nested folders: Windows paths longer than 260 characters break Unity's package import.
3. Check out this branch: `git checkout dedicated`.
4. Unity Hub > **Add** > select the project folder > open it with 6000.3.2f1. The first import takes a few minutes. If Unity shows a Burst error the first time, close Unity and open the project again.
5. The first scene is `Assets/Scenes/MainMenu.unity`.

## 2. Make a build

1. **File > Build Profiles > Windows > Build**.
2. Choose the folder `Builds/Windows` inside the project, so the game is `Builds/Windows/DuoBot.exe`. The `Builds/` folder is ignored by git.
3. Copy the `Builds/Windows` folder to every computer that will play (or build on each computer).

## 3. Start the server

1. On the server computer, double-click `StartServer.bat` in the repository root.
2. It runs `Builds/Windows/DuoBot.exe -batchmode -nographics -server -port 7770 -logFile server.log` and shows only the `[Server]` log lines, for example `[Server] Dedicated server started on port 7770`.
3. To use another port, run `StartServer.bat 7780`.
4. When Windows asks about the firewall, allow the game.

## 4. Join as a player

1. Run `DuoBot.exe`.
2. Choose **LOCAL NETWORK**.
3. Under **JOIN BY IP AND PORT**, type the server address, for example `192.168.1.20:7770`, and press **Enter**.
4. Or start the game directly connected: `DuoBot.exe -connect 192.168.1.20:7770`.
5. The server loads Level 1 as soon as a player connects. A second player can join late and is spawned into the running level with its current state (open doors stay open).
6. When everyone leaves, the server returns to the lobby. When the server is closed, both players return to the main menu.
7. If the server is on a different network, forward **UDP port 7770** on the server's router to the server PC.

## 5. Controls

| Key | Action |
|---|---|
| A / D or arrows | Move |
| Space or W | Jump |
| E | Use a charger; hold to pull a crate |
| R | Respawn at the last checkpoint |
| Esc | In-game menu |
| F8 | Toggle 150 ms latency simulation |
| F9 | Test cheat: teleport 8 units forward |

The round-trip time (RTT) to the server is shown in the top-left corner.

## 6. Authority

- **Server-authoritative:** doors, buttons, bridges, lifts, chargers and the exit. A charger request from too far away is refused (range check).
- **Player movement:** each client moves its own robot, but the server validates the movement speed.
- **Cheat test:** press **F9** on a client. The server refuses the teleport, snaps the robot back, the client shows **CHEAT REFUSED**, and the server log prints a `[Server]` line about it.

## 7. Latency test

1. Press **F8** on a client. The RTT in the corner goes up by about 150 ms.
2. That client now feels the delay on shared objects (buttons, doors, bridges). Its own robot still moves immediately.
3. The server itself does not feel any delay.
