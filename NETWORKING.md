# How online play works

- Unity 6000.7.1f1, Netcode for GameObjects 3.3.1, Unity Transport 6.7.0 Multiplayer Services 2.6.0 (see `Packages/packages-lock.json`). Up to 8 players (`Online.MaxPlayers`), 30 updates a second (`GymBuilder.Network`).
- **One player hosts.** Fine for friends. Ranked play would need paid servers, because a host can cheat.
- **Why this package:** each player moves only themselves, so nothing needs the rewinding that Netcode for Entities offers. Its auto-start is off in `Assets/NetcodeConfig.asset`.

| What | Who decides | Where |
|---|---|---|
| Head and hands | each player | `NetworkTransform` on the `Net Player` prefab |
| Riding the lift | everyone, from the shared clock | `Hunt.MoveLift`; riders' positions are sent relative to the deck |
| Which monster, slam ready, surface | each player | `NetPlayer.monster`, `ready`, `surface` |
| Start place and colour, catch count | host | `NetPlayer.slot`, `catches` |
| Was it a catch | monster asks, host checks | `NetPlayer.CatchRpc` |
| Broken walls | host | `NetMatch.brokenWalls` |
| Hunt round: phase, clock, cores, who is monster | host | `NetMatch.hunt` (`HuntState`) |
| Survivor, monster, caught or Scrap | host | `NetPlayer.role` |
| Picking up, dropping, tagging | player asks, host decides | `GrabCoreRpc`, `DropCoreRpc`, `TagRpc` |
| Slam, sounds, caught | one-off messages | `SlamRpc`, `HeardRpc`, `CaughtRpc` |

**Rooms:** `Online` opens a private room (not listed anywhere) and gets a six-character code; friends type it on the `OnlineBoard`. Traffic goes through Unity's relay, so players don't see each other's internet address. Sign-in is anonymous: no name, email or password. The project is linked to the Unity Cloud project "VRGame", marked as aimed at under-13s.

Not online yet: practice workers (switched off, real players replace them).

**Voice (2026-12-28):** `Voice` uses Vivox (Unity's voice service, not the relay and not the host). The channel is `room-` plus the session id, which only people in the room know. `NetPlayer.voiceId` (the anonymous sign-in id) says which body a voice belongs to. Voices play from Vivox participant taps through Unity audio, so distance, walls and monster pitch are ours. Microphone off means muted and transmission mode None. To test without a microphone: pick the "No Device" input and use `StartAudioInjection` with a 48 kHz mono WAV.

Testing: scenario `Assets/Settings/PlayMode/TwoPlayers.asset` starts a second copy of the game. `CloneSetup` keeps that copy off the headset.

**Quest build:** `Builds/VRGame.apk` (not in git), app id `com.vrgame.prototype`, made with the Android build target. Eye tracking and Unity diagnostics collection are switched off on purpose (under-13s); keep them off. Everyone in a room needs the same build.

Checked on 2026-12-27 with two copies on one PC, both directly and through the relay with a code: both see the same positions, monsters, walls and catches; slams throw the other player; walls block catches; late joining, leaving and the host leaving work; smooth at 207 ms ping with 3% loss.

**Hunt (2026-12-28):** `Hunt.Run` is the rules and runs only on the host, or on your own PC when alone. Everyone else reads `HuntState` and `role`. Checked with two copies through the relay, plus a stand-in third player for Scraps. Not checked with three or more real copies.
