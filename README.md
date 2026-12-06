# DUO-BOT

DUO-BOT is a 2-player online co-op puzzle platformer. Two small robots, Bolt and Nut, have to escape a factory together. The game has 6 levels, and every level needs both players: one robot holds a button while the other crosses a bridge, both ride a lift, both stand in the exit at the same time. Nobody can finish a level alone.

## Versions

| Part | Version |
|---|---|
| Unity | 6000.3.2f1 (Universal Render Pipeline, 2D) |
| Networking | FishNet 4.7.4 |
| Transport | Unity Transport 2.7.4 with FishyUnityTransport 2.0.0-pre.2 (embedded in `Packages/com.alven.fishnet.unitytransport`) |
| Online join codes | Unity Relay through Multiplayer Services 2.5.0 |
| Input | Unity Input System |

## Repository layout

| Branch | What it is |
|---|---|
| `listen` | Listen server version: one player hosts the game and plays at the same time. |
| `dedicated` | Dedicated server version: a separate server program runs the game and nobody plays on it. |

Both branches contain the same game, the same rules and the same scenes. Only the network setup differs.

## Important: use a short folder path

Clone or unzip the project to a short path such as `C:\DuoBot`. Do not use the Desktop, OneDrive or nested folders. Windows paths longer than 260 characters break Unity's package import and the project will show compile errors.

## How to open the project

1. Install Unity Hub and Unity **6000.3.2f1**.
2. Unity Hub > **Add** > select the project folder > open it with 6000.3.2f1. The first import takes a few minutes.
3. If Unity reports a Burst error the first time, close Unity and open the project again.
4. Open `Assets/Scenes/MainMenu.unity` and press **Play**.
5. To play on two computers, make a build: **File > Build Profiles > Windows > Build**. Choose the folder `Builds/Windows` inside the project (this folder is ignored by git).

## Listen server version (branch `listen`)

1. `git checkout listen`
2. **Player 1 (host):**
   - Same network: **LOCAL NETWORK > HOST LOCAL**.
   - Over the internet: **PLAY ONLINE > HOST GAME**. A 6-character join code appears. Send it to player 2.
3. **Player 2 (guest), on another computer:**
   - Same network: **LOCAL NETWORK**, type the host's IP address in **JOIN BY IP AND PORT** (run `ipconfig` on the host and use its IPv4 address), then **JOIN**.
   - Over the internet: **PLAY ONLINE**, type the join code, then **JOIN**.
4. Both players are now in the lobby. Only the host can pick a level and press **START**.
5. The local network game uses **UDP port 7770**. If player 2 cannot connect, allow Unity or the game in the Windows firewall on the host computer. The online join code does not need any port or firewall setup.

## Dedicated server version (branch `dedicated`)

1. `git checkout dedicated`
2. Make a normal Windows build to `Builds/Windows` inside the project (**File > Build Profiles > Windows > Build**). The executable must be `Builds/Windows/DuoBot.exe`.
3. On the server computer, double-click `StartServer.bat` in the project root. It starts the same build without a window (`-batchmode -nographics -server`) on **port 7770** and prints the server log. To use another port, run `StartServer.bat 7780`.
   - Optional: with **Windows Dedicated Server Build Support** installed in Unity Hub, you can also build with **File > Build Profiles > Windows Server** and run that executable with `-port 7770`.
4. The server window shows lines such as `[Server] Dedicated server started on port 7770` and `[Server] Client 1 connected from ...`.
5. Each player starts the normal game build, chooses **LOCAL NETWORK**, types the server address in **JOIN BY IP AND PORT** (for example `192.168.1.20:7770`) and presses **JOIN**.
6. The server loads Level 1 a few seconds after the first player joins. When every player has left, it goes back to the lobby. A player who joins while a level is running is spawned in that level and sees its current state.
7. Allow UDP port 7770 in the Windows firewall of the server computer.

## Controls

| Key | Action |
|---|---|
| A / D or Left / Right arrow | Move |
| Space, W or Up arrow | Jump |
| E (hold) or Left Shift | Pull a crate |
| E | Use a charger (keeps its door, bridge or lift on for 10 seconds) |
| R | Respawn at the last checkpoint |
| Esc | In-game menu: resume, back to lobby, main menu, music and sound volume |
| M | Mute or unmute the music |
| F8 | Turn a simulated 150 ms network delay on or off (the RTT is shown in the top-left corner) |
| F9 | Test cheat: teleports your robot forward; the server refuses it and shows "CHEAT REFUSED" |

## Who decides what (authority)

| What | Who decides |
|---|---|
| Your own robot's movement | Your client moves it; the server checks the speed, refuses teleports and pulls the robot back. |
| Buttons, doors, bridges, lifts, chargers | Server (the host in the listen version). A charger request from too far away is refused. |
| Saws, spikes and level fail | The level fails for both players; the server reloads the level. |
| Level complete and level loading | Server. |
| Crates | The player who pushes a crate gets ownership of it. |
