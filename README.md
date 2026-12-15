# Silksong shared-world co-op for Mac

One leader and one guest can play on the same private network. Both Macs need the same game build and this package. Update both together because older LAN builds use a different packet format. Tested with the supplied GOG 1.0.28714 Mac game. The Intel launcher uses Rosetta on Apple Silicon. Steam is unnecessary.

## Start a party

Unzip SilkLAN-Mac.zip on each Mac. Keep the SilkLAN folder together and place it beside Hollow Knight Silksong.app. The launchers also check ~/Games/Hollow Knight Silksong and /Applications. Allow local network access and incoming connections when prompted.

1. **Leader** — Start Play.command, load your save and wait until you can move. Press F6 and choose Create party. F1 also creates a party. Back up important saves before playing.
2. **Guest** — Start Join.command. Stay on the title screen without loading a save. Choose the leader under Nearby parties, or enter the leader’s IPv4 address and choose Join. On one Mac, use 127.0.0.1 if discovery is unavailable.
3. **Leader** — Check the guest’s name and address. Accept player sends your current game state, including inventory and world flags. Only accept someone you trust with your save. The connection is unencrypted.
4. **Both** — Let the guest finish loading. The guest starts from the leader’s saved respawn point, then follows the leader to the current room. Stay unpaused during travel. F3 retries travel for the guest. F6 shows or hides the panel. Some Mac keyboards require Fn with function keys.
5. **Finish** — Give changes a few seconds to synchronize, then have the leader rest at a bench and wait for the save indicator to clear. The leader can press F2 to close the party. If the guest presses F2 or loses the connection, the guest game returns to the title screen and the leader reopens the party. Rejoin from the list, then accept again on the leader. The guest receives the latest leader snapshot. If the network goes silent without closing the socket, detection can take up to 100 seconds.

## PvP

PvP starts off. Each player presses F5 or checks **Enable PvP** in the F6 panel. The overlay says **PvP active** when both have opted in. Either player can turn it off. Rejoining clears both votes.

A successful hit against the other player's avatar costs one mask. Normal attacks and damaging skills use the same damage rule, regardless of base damage. The game still handles invulnerability frames, blocks and survival effects. A multi-hit move can land more than one hit when those hits are far enough apart. PvP uses the game's normal death and respawn flow, so avoid duels on a permadeath save. Items such as Fractured Mask can be consumed.

## Movement and respawn

The remote avatar interpolates between timestamped movements with a 65 ms buffer to absorb uneven packet arrival. Local movement is immediate. Room changes, large teleports and long stalls reset the buffer. The guest should respawn at a bench and follow the leader again when automatic following is enabled.

## How progression works

The leader sends a snapshot of the running game’s PlayerData and SceneData through the native save serializer. The guest loads it using the game’s normal continue routine. Join.command redirects game save files to a separate temporary directory for each launch. The guest’s personal slots are never selected. The guest cannot keep changes to the leader’s campaign after disconnecting.

During play the mod compares progress about once per second. The leader accepts guest updates when the previous value still matches. When both players change the same record concurrently, the leader’s value wins. Quest entries, inventory records, currency, upgrades and persistent room objects can synchronize. Health, current silk, temporary invulnerability and respawn locations stay local. Each game runs its own physics and scripted events. A door or NPC that already initialized can require re-entering the room. Disconnecting before synchronization or before the leader saves can lose changes.

## Troubleshooting

Discovery uses UDP 7778. Party connections use TCP 7777. Avoid guest Wi-Fi isolation and do not forward router ports. If the panel is missing, check SilkLAN/BepInEx/LogOutput.log for “LAN initialized successfully”. The supplied BepInEx can warn about Unity log forwarding even when the plugin loads. If the guest cannot join, ensure Join.command was used, the title screen is fully loaded and the leader is in gameplay. To play without mods, open the original game app directly.

## Project

MacLAN contains the active code. LanCoopMod is the retired prototype. Run `bash MacLAN/build.sh` with Mono to rebuild and verify the gameplay assembly, `bash MacLAN/build.sh install` to update the original in-app leader plugin, or `bash MacLAN/package.sh` to refresh the portable folder and ZIP. Set SILKSONG_HOME to the directory containing the game app if necessary. The portable launchers use their own BepInEx installation. The build verifies the supplied archive DLL hash before adapting the gameplay code. The original archive and game assemblies stay on disk unchanged.

For motion testing, compile MacLAN/Motion.cs and MacLAN/tests/Jitter.cs together using Mono to run a deterministic arrival-jitter test. The movement test uses a minimal single-axis transform substitute.

The windowed integration lab in MacLAN/lab.sh uses a copy of slot 1 and a separate temporary root per process. Its fixed route and expected values are specific to the tested Bellway_08 save. Test actions are compiled only with LAB defined. The release build omits them.

## Gameplay checks

The windowed tests run inside the game with a copied save and isolated guest. They use game methods to enter rooms, start attacks and trigger damage. The boss test resets only the copied save’s Moss Mother encounter and arena flags. The reload test uses the leader file written by that boss run. A spell hit is injected through HitTaker with base damage 50. The tests do not exercise every skill or an entire campaign.

To reproduce with the same slot 1 fixture, run the commands below in the project, substituting the printed temporary directories. The guest must be able to bind UDP 7778 and the leader must be able to bind TCP 7777.

```sh
bash MacLAN/lab.sh boss
bash MacLAN/lab.sh reload /tmp/silkworld.BOSS
bash MacLAN/tests/session.sh /tmp/silkworld.BOSS /tmp/silkworld.RELOAD
mcs -out:MacLAN/out/Jitter.exe MacLAN/Motion.cs MacLAN/tests/Jitter.cs
mono MacLAN/out/Jitter.exe
```

The guest's death leaves the party wallet with the leader. The guest's respawned avatar resumes with the synchronized balance and no second cash payout from its cocoon. The leader's own death still uses the game's normal currency rules.
