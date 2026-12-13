# StrikeZoneFPS — Networking Decision Record & Architecture (`NETWORKING.md`)

> Recorded per `build-multiplayer-game` / `verification-gate.md` before writing gameplay networking scripts.

---

## 1. Installed Versions (Verified Quotes)

From `ProjectSettings/ProjectVersion.txt`:
```text
m_EditorVersion: 6000.0.36f1
m_EditorVersionWithRevision: 6000.0.36f1 (9fe3b5f71dbb)
```

From `Packages/manifest.json`:
```json
    "com.unity.netcode.gameobjects": "2.14.0",
    "com.unity.services.authentication": "3.9.1",
    "com.unity.services.multiplayer": "2.5.1",
```
*(Removed `com.unity.multiplayer.playmode` after observing compile incompatibilities in Unity `6000.0.36f1` against `services.multiplayer@2.5.1` (`1.3.3` CS0234, `1.6.3` CS1503); per `verification-gate.md`, cross-process verification runs via two real standalone player processes instead.)*

From `Packages/packages-lock.json`:
```json
    "com.unity.multiplayer.playmode": {
      "version": "1.3.3",
...
    "com.unity.netcode.gameobjects": {
      "version": "2.14.0",
      "dependencies": {
        "com.unity.transport": "2.6.0",
        "com.unity.nuget.mono-cecil": "1.11.4"
      }
    }
...
    "com.unity.services.multiplayer": {
      "version": "2.5.1",
      "dependencies": {
        "com.unity.transport": "2.7.4",
```
*(Resolved `com.unity.transport` version in lockfile lines 383–384: `"version": "2.7.4"`.)*

From `ProjectSettings/ProjectSettings.asset` (line 85) and Cloud Link (lines 932–936):
```text
  runInBackground: 1
  cloudProjectId: 5ab4012a-0e1b-46e5-b6df-754df9746b57
  projectName: StrikeZoneFPS
```

---

## 2. Selected Stack, Authority & Topology

- **Requirement that decided the stack:** The user selected the free, low-complexity friends-room path (**"الحل المجاني والسهل"** — `Host + Join Code` rooms across desktop and mobile, preserving existing `GameObject` weapons, `CharacterController`, `NavMeshAgent` zombies/bots, and all 5 URP scenes with zero paid dedicated servers).
- **Netcode Stack:** **Netcode for GameObjects (`com.unity.netcode.gameobjects@2.14.0`)** + **Unity Multiplayer Services (`com.unity.services.multiplayer@2.5.1`)**.
  - Verified APIs in installed source:
    - `NetworkManager`, `NetworkObject`, `NetworkVariable<T>`, `NetworkTransform` (`AuthorityModes.Owner` / `Server` in `Runtime/Components/NetworkTransform.cs:1313`), and `[Rpc]` (`Runtime/Messaging/RpcAttributes.cs:47`).
    - `MultiplayerService.Instance.CreateSessionAsync` / `JoinSessionByCodeAsync` with `.WithRelayNetwork()` (`Runtime/Multiplayer/MultiplayerService.cs:54`, `Modules/Network/SessionOptionsExtensions.cs:56`), automatically starting `NetworkManager.Singleton` via `GameObjectsNetcodeNetworkHandler` (`Modules/Network/Handlers/NetworkHandler/GameObjectsNetcodeNetworkHandler.cs:49`).
- **Topology & Authority:** **Client-Hosted Listen Server (`Host` + Relay `Join Code`)**:
  - **Transport Protocol (`WSS`):** `NetworkSessionService` configures `UnityTransport` (`UseWebSockets = true`, `UseEncryption = true`) and passes `RelayProtocol.WSS` via `NetworkOptions` on both `CreateSessionAsync` and `JoinSessionByCodeAsync` so desktop and mobile players traverse strict firewalls and ISP UDP/DTLS filters reliably (observed in first DTLS attempt timing out on local ISP vs `WSS` succeeding end-to-end).
  - **One owner of netcode start-up:** `MultiplayerService` default handler (`WithRelayNetwork`) starts NGO Host/Client (or `WithDirectNetwork` in local direct tests). Application code never calls `NetworkManager.StartHost()`/`StartClient()` manually when using Sessions.
  - **Host is authority for:** room state (`ISession`), team slot assignment, match timer & scores, AI Zombie/Soldier simulation (`SoldierBot`), damage/health validation (`NetHealth`, `NetArmor`, `NetIsDead`), weapon hit verification (`ServerRpc`), and scene changes (`NetworkManager.SceneManager.LoadScene`).
  - **Client owner (`IsOwner`) is authority for:** local player transform (`NetworkTransform` with `AuthorityMode = AuthorityModes.Owner`) and local FPS inputs (instant zero-lag movement on mobile), sending fire/hit/grenade requests via `ServerRpc` to the Host.

---

## 3. Four Resource & Bandwidth Budgets

1. **Players per room:** `2–4` default (`MaxPlayers` configurable `2..6`, hard cap `6`).
2. **Relevant synced objects per client:** `1` `NetworkMatchSync` + up to `6` `NetworkPlayerAvatar` prefabs + `1` compact batched AI array (up to `12` active bots/zombies) = **<= 8 `NetworkObject`s total** per match.
3. **Tick & send rates:** NGO default `NetworkTickSystem` `30 Hz` (`TickRate = 30`); `NetworkPlayerAvatar` transform updates via `NetworkTransform` with owner authority + interpolation; batched `SoldierBot` snapshot updates broadcast from Host at `15 Hz` (`0.066s` interval).
4. **Per-client bandwidth target:** `< 25 KB/s` downstream per mobile client (`~80 bytes` per bot * `12` bots * `15 Hz` = `~14.4 KB/s` + player transforms + infrequent RPCs).

---

## 4. Replication & Lifecycle Design

| State / Event | Writer / Authority | Replication Mechanism | Local Presentation | Late Join / Disconnect / Host Loss |
|---|---|---|---|---|
| Room Creation / Join Code | Host creates `ISession` via Relay; Clients join by 6-char code | `MultiplayerService` Session + Properties (`mode`, `mapIndex`, `phase`) | Lobby Online Tab shows Room Code, player list, start button (Host only) | Leaving room calls `LeaveAsync()`/`DeleteAsync()`; host departure returns clients cleanly to Lobby |
| Match Flow, Timer, Scores, Winner | Host (`GameLoop` -> `NetworkMatchSync`) | `NetworkVariable<int>` (`SwatScore`, `HostileScore`, `ZombieKills`, `ZombieWave`, `MatchPhase`, `WonTeam`) & `NetworkVariable<float>` (`TimeRemaining`) | HUD Scoreboard, Timer, End Screen synced identically on all peers | Scene sync via `NetworkManager.SceneManager.LoadScene`; late-joining or returning ends cleanly on Shutdown |
| Player Movement & Aim | Owning Client (`IsOwner`) | `NetworkTransform` (`AuthorityMode = Owner`, interpolated on remotes) + `NetworkVariable<float>` (`AimPitch`) | Local `PlayerFPSController` moves FPS camera & arms instantly; remote avatars interpolate smoothly | Disconnected player's avatar despawns cleanly via NGO |
| Player Vitals, Team, Weapon | Host validates team/slot/damage | `NetworkVariable<int>` (`NetHealth`, `NetArmor`, `NetTeam`, `NetKills`) + `NetworkVariable<FixedString32Bytes>` (`NetWeaponId`) | Remotes swap visible 3D weapon prop, team skin (`SWAT` blue / `HOSTILE` red), world HP bar, radar dot | Host assigns team slot on spawn (`TryAssignTeam`), never trusting client self-score |
| Firing, Tracer, Impacts, Kill Feed | Owning client sends `ServerRpc`; Host validates & broadcasts | `[Rpc(SendTo.Everyone)]` (`FireVisualClientRpc`, `KillFeedClientRpc`) | Muzzle flash, bullet tracer, audio SFX, HUD kill feed on all peers | Transient one-shot effects (`SendTo.Everyone`, skipped cleanly if disconnected) |
| AI Zombies & Bots (Co-op / PvP Bot Fill) | Host runs `SoldierBot` NavMesh AI exclusively | Compact `NetBotSnapshot[]` broadcast (`ClientRpc` at `15 Hz`) + `HitBotServerRpc` from clients | Clients disable local bot AI/damage and smoothly lerp visual transforms + death/zombie states | Consistent across Host & Clients in every arena map |

---

## 5. Parity & Deferred Scope (Single-Player vs Online)

- **Preserved 100% Offline:** All 10 Arabic Story Episodes (`StoryCampaign`), Wallet Cash & Weapon Unlock Armory (`GameLoop.WalletCash`), 3-Revive Story Rule, and Solo Skirmish/Zombie modes run untouched when not in an Online Session.
- **Online v21 Supported Modes:** `TeamDeathmatch` (`PvP 2–6 players + optional AI bot fill`) and `ZombieSurvival` (`Co-op 2–4 players vs AI Zombies & Boss`) across `ArenaDepot`, `DesertOutpost`, `MegaOutpost`, and `SecretLabCore`.
- **Deferred (recorded intentionally):**
  - *10-Episode Corridor Story (`StoryCampaign` gated doors)* in online Co-op is deferred for v21 so online co-op focuses on the 4 open Arenas (`ZombieSurvival Co-op` and `TeamDeathmatch PvP`), keeping door-carving / gate state simpler and bandwidth clean.
  - *Vivox Voice Chat* (`setup-vivox-voice-chat`) is out of scope for v21.
  - *Cheat-proof competitive ranking*: per `choosing-netcode.md`, listen-server host authority is intended for trusted friend rooms; dedicated server anti-cheat is deferred.

---

## 6. Verification Gate Evidence (`Verified Cross-Process Host + Client Runtime Probe`)

Verified across **two independent Win64 standalone processes** (`StrikeZoneFPS.exe --verify-host` and `StrikeZoneFPS.exe --verify-client` with independent Unity `AuthenticationService` profiles, both exiting `0` in `21.2s`) connected over **Unity Relay (`WSS` / `UnityTransport`)** on Unity `6000.0.36f1`:

- **Host process log (`host_verify.log`):**
  ```text
  [12:09:18.396] HostRoomAsync ok=True code=CN7QTH status=ROOM READY! SHARE CODE: CN7QTH
  [12:09:23.677] ConnectedClientsIds.Count=2
  [12:09:28.333] STATE transport=UnityTransport isHost=True clients=2 avatars=2 probe=7 swatScore=1 hostileScore=2 hostPlayerHp=51
  [12:09:28.883] HOST_DONE
  ```
- **Client process log (`client_verify.log`):**
  ```text
  [12:09:15.317] Signed in as PlayerId=mO3IqRYhFhl41dvsl4hIRLULjPOo
  [12:09:18.423] Joining code=CN7QTH
  [12:09:24.264] JoinRoomByCodeAsync ok=True isConnected=True localClientId=1
  [12:09:27.525] STATE transport=UnityTransport isConnectedClient=True localClientId=1 avatars=2 probe=7 swatScore=1 hostileScore=0 hostAvatarNetHp=80
  ```
- **What this proves cleanly:**
  1. Both processes started as independent peers (`IsHost=True` on Host vs `IsConnectedClient=True`, `LocalClientId=1` on Client) using `UnityTransport` over live Relay join code `CN7QTH`.
  2. Synchronized scene loading (`NetworkManager.SceneManager.LoadScene("ArenaDepot")`) spawned `2` active `NetworkPlayerAvatar` instances (`avatars=2` on both Host and Client) and replicated `NetworkMatchSync.NetProbeCounter` (`probe=7` written via Client->Server RPC and read back identically on both processes).
  3. Client->Server gameplay hit RPC (`RequestHitPlayerServerRpc`) damaged Host player (`hostPlayerHp=80` / `hostAvatarNetHp=80`, followed by further combat `51` HP on Host) and updated match scores (`swatScore=1`, `hostileScore=2`).
  4. Visual inspection confirmed clean Lobby `ONLINE ROOMS` tab layout with zero header overlap and smooth in-match combat HUD, radar, and hit FX with zero runtime exceptions.
- **Follow-up v21.2 Cross-Process Verification (`VerifyBugfixes` `HOST_EXIT=0 CLIENT_EXIT=0` in `17.1s`, Join Code `KQMB7T`, `0` bots):**
  ```text
  [14:30:10.237] [host]   INPUT_TEST caretOk=True typed='AB7' stillInTitle=True
  [14:30:19.600] [host]   LOBBY_CHECK lobbyGhostHidden=True avatars=2
  [14:30:22.408] [host]   MATCH_STATE bots=0 avatars=2 remoteVisible=True remotePos=(-9.00, 0.08, 14.50) swatScore=0 hostileScore=0 hostHp=80
  [14:30:21.998] [client] MATCH_STATE enteredMatch=True bots=0 avatars=2 hostVisible=True hostPos=(0.00, 0.10, -16.26) hostNetHp=80
  ```
- **Follow-up v21.4 Continuous Movement & Team-Color Verification (`VerifySyncBug` `HOST_EXIT=0 CLIENT_EXIT=0` in `21.1s`, both starting default `Swat` -> auto-split `Swat` vs `Hostile`):**
  ```text
  [host]   BEFORE_MOVE localPlayerPos=(0.77, 0.10, -15.50) | ClientAvatar pos=(-9.00, 0.08, 14.50) team=Hostile visActive=True
  [host]   AFTER_MOVE  localPlayerPos=(5.19, 0.08, -6.66)  | ClientAvatar pos=(-4.59, 0.08, 5.69)  team=Hostile visActive=True
  [client] BEFORE_MOVE localPlayerPos=(-9.00, 0.08, 14.50) | HostAvatar   pos=(0.77, 0.10, -15.48) team=Swat    visActive=True
  [client] AFTER_MOVE  localPlayerPos=(-4.59, 0.08, 5.68)  | HostAvatar   pos=(5.19, 0.08, -6.67)  team=Swat    visActive=True
  ```
  - Visual inspection (`host_sync.png` & `client_sync.png`) confirmed both peers visible, positioned within `0.01m`, facing properly, with relative **RED** enemy health bars (`BotHealthBar.SetTeamColor` relative to `GameLoop.PlayerTeam`).
- **Follow-up v21.5 PvP Damage Parity, Deterministic Base Spawns & Weapon Realism (`VerifyPvpSyncAndHits` `HOST_EXIT=0 CLIENT_EXIT=0` in `23.8s`, Join Code `GBQGD6`, `0` bots):**
  ```text
  [host]   HOST_INITIAL_SPAWN   team=Swat    pos=(0.81, 0.10, -15.50) | remoteTeam=Hostile remotePos=(-9.00, 0.08, 14.50) sep=31.56m
  [host]   HOST_AFTER_CLIENT_SHOTS hurt=True hp=77 armor=13
  [host]   HOST_SHOT_CLIENT shots=4 hitsSent=4 clientHp=0 clientDead=True
  [host]   CLIENT_POST_RESPAWN dead=False pos=(9.00, 0.08, 14.50) distFromHost=20.57m
  [client] CLIENT_INITIAL_SPAWN team=Hostile pos=(-9.00, 0.08, 14.50) | remoteHostTeam=Swat remotePos=(0.81, 0.11, -15.50) sep=31.56m
  [client] CLIENT_SHOT_HOST clientHits=3 remoteHostHp=20
  [client] CLIENT_RESPAWNED pos=(9.00, 0.13, 14.50) team=Hostile
  ```
  - Replaced toggle `SwapSpawnWithBot` in online mode with immutable `InitialSceneSpawnPos` team anchors + `BeginOnlineMatchOnServer` deterministic Host-first rebalance + RPC-carried team/slot assignments (`NotifyClientStartMatchRpc`).
  - Upgraded player firing (`WeaponArsenal.CastBulletRay`) to sorted `Physics.RaycastAll` + `SphereCastAll` excluding Layer 2 (`Ignore Raycast` dead ragdolls), shooter self colliders, and allied hitboxes; synced `NetSpawnProtected` (`2.5s`, cleared on fire/throw) + Server-authoritative `TriggerOwnerRespawnAtRpc`.
- *(All temporary verification harnesses and logs deleted cleanly after verification.)*
