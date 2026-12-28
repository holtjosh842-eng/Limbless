# How online play works

- Unity 6000.7.1f1, Netcode for GameObjects 3.3.1, Unity Transport 6.7.0 (see `Packages/packages-lock.json`). Up to 8 players (`Online.MaxPlayers`), 30 updates a second (`GymBuilder.Network`).
- **One player hosts.** Fine for friends. Ranked play would need paid servers, because a host can cheat.
- **Why this package:** each player moves only themselves, so nothing needs the rewinding that Netcode for Entities offers. Its auto-start is off in `Assets/NetcodeConfig.asset`.

| What | Who decides | Where |
|---|---|---|
| Head and hands | each player | `NetworkTransform` on the `Net Player` prefab |
| Which monster, slam ready, surface | each player | `NetPlayer.monster`, `ready`, `surface` |
| Start place and colour, catch count | host | `NetPlayer.slot`, `catches` |
| Was it a catch | monster asks, host checks | `NetPlayer.CatchRpc` |
| Broken walls | host | `NetMatch.brokenWalls` |
| Slam, sounds, caught | one-off messages | `SlamRpc`, `HeardRpc`, `CaughtRpc` |

Not online yet: practice workers (switched off, real players replace them), join codes, voice, a way to host or join from inside the headset.

Testing: scenario `Assets/Settings/PlayMode/TwoPlayers.asset` starts a second copy of the game. `CloneSetup` keeps that copy off the headset. H hosts, J joins, L leaves.

Checked on 2026-12-27 with two copies on one PC: both see the same positions, monsters, walls and catches; slams throw the other player; walls block catches; late joining, leaving and the host leaving work; smooth at 207 ms ping with 3% loss.
