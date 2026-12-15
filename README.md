# Silksong shared-world co-op for Mac

One leader and up to three guests can play on the same private network. All Macs need the same game build and this package. Update everyone together because older LAN builds use a different packet format. Tested with the supplied GOG 1.0.28714 Mac game. The Intel launcher uses Rosetta on Apple Silicon. Steam is unnecessary.

## Start a party

Unzip SilkLAN-Mac.zip on each Mac. Keep the SilkLAN folder together and place it beside Hollow Knight Silksong.app. The launchers also check ~/Games/Hollow Knight Silksong and /Applications. Allow local network access and incoming connections when prompted.

1. **Leader** — Start Play.command, load your save and wait until you can move. Press F6 and choose Create party. F1 also creates a party. Back up important saves before playing.
2. **Each guest** — Start Join.command. Stay on the title screen without loading a save. Choose the leader under Nearby parties, or enter the leader’s IPv4 address and choose Join. On one Mac, use 127.0.0.1 if discovery is unavailable.
3. **Leader** — Check the guest’s name and address. Choosing Accept sends your current game state, including inventory and world flags. Only accept someone you trust with your save. The connection is unencrypted.
4. **Everyone** — Let the guest finish loading. The guest starts from the leader’s saved respawn point, then follows the leader to the current room. Stay unpaused during travel. F3 retries travel for the guest. F6 shows or hides the panel. Some Mac keyboards require Fn with function keys.
5. **Finish** — Give changes a few seconds to synchronize, then have the leader rest at a bench and wait for the save indicator to clear. The leader can press F2 to close the party. If the guest presses F2 or loses the connection, the guest game returns to the title screen and the remaining players stay connected. Rejoin from the list, then accept again on the leader. The guest receives the latest leader snapshot. If the network goes silent without closing the socket, detection can take up to 100 seconds.

The F6 panel shows the roster and each player’s PvP status. Remote characters are tinted gold for the leader, blue for slot 2, green for slot 3 and pink for slot 4.

## PvP

PvP starts off. Each player presses F5 or checks **Enable PvP** in the F6 panel. The overlay says **PvP active** when you and at least one other player opt in. You can only damage other opted-in players. Leaving clears your vote.

A successful hit against the other player's avatar costs one mask. Normal attacks and damaging skills use the same damage rule, regardless of base damage. The game still handles invulnerability frames, blocks and survival effects. A multi-hit move can land more than one hit when those hits are far enough apart. PvP uses the game's normal death and respawn flow, so avoid duels on a permadeath save. Items such as Fractured Mask can be consumed.

## Movement and respawn

The remote avatar interpolates between timestamped movements with a 55 ms buffer to absorb uneven packet arrival. Local movement is immediate. Room changes, large teleports and long stalls reset the buffer. The guest should respawn at a bench and follow the leader again when automatic following is enabled.

## How progression works

The leader sends a snapshot of the running game’s PlayerData and SceneData through the native save serializer. The guest loads it using the game’s normal continue routine. Join.command redirects game save files to a separate temporary directory for each launch. The guest’s personal slots are never selected. The guest cannot keep changes to the leader’s campaign after disconnecting.

During play the mod compares progress about once per second. The leader accepts guest updates when the previous value still matches. When multiple players change the same record concurrently, the leader’s value wins. Quest entries, inventory records, currency, upgrades and persistent room objects can synchronize. Health, current silk, temporary invulnerability and respawn locations stay local. Each game runs its own physics and scripted events. A door or NPC that already initialized can require re-entering the room. Disconnecting before synchronization or before the leader saves can lose changes.

## Troubleshooting

Discovery uses UDP 7778. Party connections use TCP 7777. Avoid guest Wi-Fi isolation and do not forward router ports. If the panel is missing, check SilkLAN/BepInEx/LogOutput.log for “LAN initialized successfully”. The supplied BepInEx can warn about Unity log forwarding even when the plugin loads. If the guest cannot join, ensure Join.command was used, the title screen is fully loaded and the leader is in gameplay. To play without mods, open the original game app directly.

## Enemy synchronization

The leader sends one binary movement snapshot per update, at most once every 15 ms. Older waiting snapshots can be replaced. Damage and behavior changes travel separately from movement on the same TCP connection. Clients extrapolate movement for up to 35 ms and release stale position locks after 140 ms. A busy Mac or packet loss can still delay updates. The mod is intended for a trusted LAN.

## Development

The C# source in src was recovered from the packaged DLLs. The originals are in src/base. Use a recent .NET SDK and set SILKSONG_HOME to the directory containing the game app if needed. Run `bash build.sh` to compile into .build/bin or `bash package.sh` to update this folder's two plugins and create SilkLAN-Mac.zip.

For the scripted four-instance check, run `bash tests/run.sh /absolute/path/to/test.dat` with a copy of the Bellway_08 test save at seven masks. It launches four game windows with isolated saves, connects over loopback, adds four test quest entries and triggers spell and nail hits through the game API. The leader changes rooms and the test moves everyone into the Moss Mother encounter. The test uses scripted hits and reads the resulting save back from disk. Run `python3 tests/verify.py` to check the logs and summarize the guest echo times in the boss room. These timings include game scheduling and measure round trips on one computer. They do not measure visual delay on separate Macs. Local test saves and logs stay under .build and are excluded from the ZIP.
