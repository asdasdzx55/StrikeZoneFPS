using System;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace StrikeZone
{
    public enum BombSiteState
    {
        Idle = 0,
        Planted = 1,
        Defused = 2,
        Detonated = 3
    }

    /// <summary>
    /// Center-arena Search &amp; Destroy / Bomb Defusal objective controller.
    /// Hostile players &amp; AI carrier bots plant C4 inside the center zone;
    /// SWAT players &amp; SWAT AI bots rush to defuse before the 40s fuse detonates.
    /// </summary>
    public class BombObjectiveController : MonoBehaviour
    {
        public static BombObjectiveController Instance { get; private set; }

        public const float PlantRadius = 4.5f;
        public const float PlayerPlantDuration = 3.0f;
        public const float PlayerDefuseDuration = 3.5f;
        public const float BotPlantDuration = 3.4f;
        public const float BotDefuseDuration = 4.6f;
        public const float FuseDuration = 25f;

        public BombSiteState State { get; private set; } = BombSiteState.Idle;
        public Vector3 SitePosition { get; private set; } = Vector3.zero;
        public float FuseRemaining { get; private set; } = FuseDuration;
        public float ActionProgress { get; private set; } // 0..1
        public bool IsPlanting { get; private set; }
        public bool IsDefusing { get; private set; }
        public bool IsDetonationSequencePlaying { get; private set; }
        public string ActiveOperatorLabel { get; private set; } = "";
        public string LocalPromptLabel { get; private set; } = "";
        public bool CanLocalPlayerInteract { get; private set; }
        public bool IsLocalPlayerInSite { get; private set; }

        private GameObject _siteVisualRoot;
        private MeshRenderer _ringRenderer;
        private MeshRenderer _beaconRenderer;
        private GameObject _c4PackObj;
        private Light _c4PulseLight;
        private Material _ringMat;
        private Material _beaconMat;
        private float _nextBeepTime;
        private float _lastPlantAlertTime = -10f;
        private float _lastDefuseAlertTime = -10f;
        private SoldierBot _assignedBotPlanter;
        private SoldierBot _assignedBotDefuser;
        private SoldierBot _activeChannelingBot;
        private bool _botDefusingThisFrame;
        private bool _botPlantingThisFrame;
        private Coroutine _detonationCoroutine;

        // CS-style single C4 Bomb carrier & dropped-bomb pickup state
        public bool PlayerCarriesBomb { get; private set; }
        public bool IsBombDropped { get; private set; }
        public Vector3 DroppedBombPosition { get; private set; }
        public SoldierBot CarrierBot => _assignedBotPlanter;
        private GameObject _droppedBombObj;
        private float _bombPickupReadyAt;

        public static BombObjectiveController EnsureInScene()
        {
            if (Instance != null) return Instance;
            GameObject go = new GameObject("BombObjectiveController");
            return go.AddComponent<BombObjectiveController>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ResetForMatch()
        {
            if (_detonationCoroutine != null)
            {
                StopCoroutine(_detonationCoroutine);
                _detonationCoroutine = null;
            }
            State = BombSiteState.Idle;
            FuseRemaining = FuseDuration;
            ActionProgress = 0f;
            IsPlanting = false;
            IsDefusing = false;
            IsDetonationSequencePlaying = false;
            ActiveOperatorLabel = "";
            LocalPromptLabel = "";
            CanLocalPlayerInteract = false;
            _assignedBotPlanter = null;
            _assignedBotDefuser = null;
            _activeChannelingBot = null;
            PlayerCarriesBomb = false;
            IsBombDropped = false;
            DroppedBombPosition = Vector3.zero;
            if (_droppedBombObj != null) { Destroy(_droppedBombObj); _droppedBombObj = null; }

            ResolveSitePosition();
            BuildSiteVisuals();
            UpdateVisualColors();
            AssignInitialBombCarrier();
        }

        private void AssignInitialBombCarrier()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.SelectedMode != GameModeType.BombDefusal) return;
            if (GameLoop.Instance.PlayerTeam == TeamSide.Hostile)
            {
                PlayerCarriesBomb = true;
                _assignedBotPlanter = null;
            }
            else
            {
                PlayerCarriesBomb = false;
                _assignedBotPlanter = FindClosestLivingBot(TeamSide.Hostile);
            }
        }

        public void OnCarrierKilled(SoldierBot bot, Vector3 dropPos)
        {
            if (State != BombSiteState.Idle || bot == null || bot != _assignedBotPlanter) return;
            _assignedBotPlanter = null;
            DropBombAt(dropPos);
        }

        public void OnPlayerCarrierKilled(Vector3 dropPos)
        {
            if (State != BombSiteState.Idle || !PlayerCarriesBomb) return;
            PlayerCarriesBomb = false;
            DropBombAt(dropPos);
        }

        private void DropBombAt(Vector3 pos)
        {
            Vector3 snap = pos;
            if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 5f, NavMesh.AllAreas))
                snap = hit.position;
            if (Physics.Raycast(snap + Vector3.up * 0.8f, Vector3.down, out RaycastHit rh, 2.5f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                snap.y = rh.point.y + 0.06f;

            IsBombDropped = true;
            DroppedBombPosition = snap;
            _bombPickupReadyAt = Time.time + 0.85f;
            BuildDroppedBombVisual(snap);
            GameLoop.Instance?.NotifyPickup("C4 BOMB DROPPED! PICK IT UP!", Palette.Accent);
        }

        private void BuildDroppedBombVisual(Vector3 pos)
        {
            if (_droppedBombObj != null) Destroy(_droppedBombObj);
            _droppedBombObj = new GameObject("DroppedC4Pickup");
            _droppedBombObj.transform.position = pos;

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material glowMat = new Material(sh);
            glowMat.color = Palette.Accent;
            if (glowMat.HasProperty("_BaseColor")) glowMat.SetColor("_BaseColor", Palette.Accent);
            glowMat.EnableKeyword("_EMISSION");
            if (glowMat.HasProperty("_EmissionColor")) glowMat.SetColor("_EmissionColor", Palette.Accent * 3.0f);

            // C4 pack box
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(box.GetComponent<Collider>());
            box.transform.SetParent(_droppedBombObj.transform, false);
            box.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            box.transform.localScale = new Vector3(0.46f, 0.22f, 0.34f);
            box.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

            // Vertical glowing beacon beam so both players & teammates spot dropped C4 across the map!
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(beam.GetComponent<Collider>());
            beam.transform.SetParent(_droppedBombObj.transform, false);
            beam.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            beam.transform.localScale = new Vector3(0.10f, 3.2f, 0.10f);
            beam.GetComponent<MeshRenderer>().sharedMaterial = glowMat;

            Light l = _droppedBombObj.AddComponent<Light>();
            l.color = Palette.Accent;
            l.range = 6f;
            l.intensity = 2.8f;
            l.transform.localPosition = new Vector3(0f, 0.5f, 0f);
        }

        private void CheckDroppedBombPickups()
        {
            if (!IsBombDropped || State != BombSiteState.Idle) return;

            if (_droppedBombObj != null)
            {
                _droppedBombObj.transform.position = DroppedBombPosition + new Vector3(0f, Mathf.Sin(Time.time * 4f) * 0.08f, 0f);
            }
            if (Time.time < _bombPickupReadyAt) return;

            // 1. Living Hostile Player walks over dropped C4 -> picks it up!
            PlayerFPSController p = GameLoop.Instance?.Player;
            if (p != null && !p.IsDead && p.Team == TeamSide.Hostile)
            {
                float d = Vector3.Distance(new Vector3(p.transform.position.x, 0f, p.transform.position.z),
                                           new Vector3(DroppedBombPosition.x, 0f, DroppedBombPosition.z));
                if (d <= 2.9f)
                {
                    PlayerCarriesBomb = true;
                    _assignedBotPlanter = null;
                    IsBombDropped = false;
                    if (_droppedBombObj != null) { Destroy(_droppedBombObj); _droppedBombObj = null; }
                    AudioManager.Instance?.PlayBuyConfirm();
                    GameLoop.Instance?.NotifyPickup("YOU PICKED UP THE C4! PLANT AT CENTER!", Palette.Accent);
                    return;
                }
            }

            // 2. Any living Hostile Bot walks over dropped C4 -> becomes the new carrier!
            var bots = SoldierBot.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || b.IsZombie || b.Team != TeamSide.Hostile || !b.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(new Vector3(b.transform.position.x, 0f, b.transform.position.z),
                                           new Vector3(DroppedBombPosition.x, 0f, DroppedBombPosition.z));
                if (d <= 2.9f)
                {
                    _assignedBotPlanter = b;
                    PlayerCarriesBomb = false;
                    IsBombDropped = false;
                    if (_droppedBombObj != null) { Destroy(_droppedBombObj); _droppedBombObj = null; }
                    AudioManager.Instance?.PlayBuyConfirm();
                    GameLoop.Instance?.NotifyPickup($"{b.BotName} PICKED UP THE C4!", Palette.Accent);
                    return;
                }
            }
        }

        private void ResolveSitePosition()
        {
            Vector3 probe = Vector3.zero;
            if (NavMesh.SamplePosition(Vector3.zero, out NavMeshHit hit, 10f, NavMesh.AllAreas))
                probe = new Vector3(hit.position.x, hit.position.y + 0.04f, hit.position.z);
            else
                probe = new Vector3(0f, 0.08f, 0f);

            // Short floor-snap ray from waist height so overhead bridges/pipes never pull the bomb site upward
            if (Physics.Raycast(probe + Vector3.up * 0.65f, Vector3.down, out RaycastHit rh, 1.6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                probe.y = rh.point.y + 0.04f;

            SitePosition = probe;
        }

        private void BuildSiteVisuals()
        {
            if (_siteVisualRoot != null) Destroy(_siteVisualRoot);

            _siteVisualRoot = new GameObject("BombSiteVisuals");
            _siteVisualRoot.transform.position = SitePosition;

            Shader urp = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Glowing tactical perimeter ring on the floor (multi-segment torus)
            GameObject ringObj = new GameObject("BombZoneRing");
            ringObj.transform.SetParent(_siteVisualRoot.transform, false);
            MeshFilter mf = ringObj.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildZoneRingMesh(PlantRadius - 0.12f, PlantRadius + 0.14f, 40);
            _ringRenderer = ringObj.AddComponent<MeshRenderer>();
            _ringMat = new Material(urp);
            _ringMat.EnableKeyword("_EMISSION");
            _ringRenderer.sharedMaterial = _ringMat;

            // Subtle vertical tactical beacon pillar in exact center (no collider)
            GameObject beacon = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beacon.name = "BombSiteBeacon";
            Destroy(beacon.GetComponent<Collider>());
            beacon.transform.SetParent(_siteVisualRoot.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 4.0f, 0f);
            beacon.transform.localScale = new Vector3(0.28f, 4.0f, 0.28f);
            _beaconRenderer = beacon.GetComponent<MeshRenderer>();
            _beaconMat = new Material(Shader.Find("Sprites/Default") ?? urp);
            _beaconRenderer.sharedMaterial = _beaconMat;

            // Heavy steel tactical bomb crate pad at exact center
            GameObject crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "BombPadPedestal";
            Destroy(crate.GetComponent<Collider>());
            crate.transform.SetParent(_siteVisualRoot.transform, false);
            crate.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            crate.transform.localScale = new Vector3(1.1f, 0.24f, 1.1f);
            Material padMat = new Material(urp);
            Color padC = new Color(0.18f, 0.21f, 0.26f);
            padMat.color = padC;
            if (padMat.HasProperty("_BaseColor")) padMat.SetColor("_BaseColor", padC);
            crate.GetComponent<Renderer>().sharedMaterial = padMat;

            // 3D C4 Explosive Pack (hidden until planted)
            _c4PackObj = new GameObject("PlantedC4Pack");
            _c4PackObj.transform.SetParent(_siteVisualRoot.transform, false);
            _c4PackObj.transform.localPosition = new Vector3(0f, 0.34f, 0f);

            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(_c4PackObj.transform, false);
            body.transform.localScale = new Vector3(0.46f, 0.14f, 0.32f);
            Material c4Mat = new Material(urp);
            c4Mat.color = new Color(0.22f, 0.26f, 0.20f);
            if (c4Mat.HasProperty("_BaseColor")) c4Mat.SetColor("_BaseColor", new Color(0.22f, 0.26f, 0.20f));
            body.GetComponent<Renderer>().sharedMaterial = c4Mat;

            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(screen.GetComponent<Collider>());
            screen.transform.SetParent(_c4PackObj.transform, false);
            screen.transform.localPosition = new Vector3(0f, 0.08f, 0.04f);
            screen.transform.localScale = new Vector3(0.22f, 0.03f, 0.14f);
            Material scrMat = new Material(urp);
            scrMat.color = Palette.DangerRed;
            scrMat.EnableKeyword("_EMISSION");
            if (scrMat.HasProperty("_EmissionColor")) scrMat.SetColor("_EmissionColor", Palette.DangerRed * 3.0f);
            screen.GetComponent<Renderer>().sharedMaterial = scrMat;

            GameObject ledObj = new GameObject("C4PulseLight");
            ledObj.transform.SetParent(_c4PackObj.transform, false);
            ledObj.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            _c4PulseLight = ledObj.AddComponent<Light>();
            _c4PulseLight.type = LightType.Point;
            _c4PulseLight.color = Palette.DangerRed;
            _c4PulseLight.range = 8f;
            _c4PulseLight.intensity = 2.5f;

            _c4PackObj.SetActive(false);
        }

        private static Mesh BuildZoneRingMesh(float rIn, float rOut, int segs)
        {
            Mesh m = new Mesh { name = "BombSiteRingMesh" };
            var verts = new Vector3[segs * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i < segs; i++)
            {
                float a = (i / (float)segs) * Mathf.PI * 2f;
                float c = Mathf.Cos(a);
                float s = Mathf.Sin(a);
                verts[i * 2] = new Vector3(c * rIn, 0.02f, s * rIn);
                verts[i * 2 + 1] = new Vector3(c * rOut, 0.02f, s * rOut);

                int next = (i + 1) % segs;
                int b0 = i * 2;
                int b1 = i * 2 + 1;
                int n0 = next * 2;
                int n1 = next * 2 + 1;

                int ti = i * 6;
                tris[ti + 0] = b0; tris[ti + 1] = n0; tris[ti + 2] = b1;
                tris[ti + 3] = b1; tris[ti + 4] = n0; tris[ti + 5] = n1;
            }
            m.vertices = verts;
            m.triangles = tris;
            m.RecalculateNormals();
            return m;
        }

        public bool IsPlayerAssignedObjectiveCarrier(SoldierBot bot)
        {
            if (bot == null || bot.IsDead || bot.IsZombie || State != BombSiteState.Idle) return false;
            if (bot.Team != TeamSide.Hostile) return false;
            // CS-style: NEVER auto-teleport C4 onto another bot while dropped or held by player!
            if (PlayerCarriesBomb || IsBombDropped) return false;
            if (_assignedBotPlanter == null || _assignedBotPlanter.IsDead || !_assignedBotPlanter.gameObject.activeInHierarchy)
            {
                // If somehow unassigned without being dropped (e.g. respawned late), assign once safely
                if (GameLoop.Instance != null && GameLoop.Instance.PlayerTeam != TeamSide.Hostile)
                    _assignedBotPlanter = FindClosestLivingBot(TeamSide.Hostile);
            }
            return _assignedBotPlanter == bot;
        }

        public bool IsBotAssignedDefuser(SoldierBot bot)
        {
            if (bot == null || bot.IsDead || bot.IsZombie || State != BombSiteState.Planted) return false;
            if (bot.Team != TeamSide.Swat) return false;
            if (_assignedBotDefuser == null || _assignedBotDefuser.IsDead || !_assignedBotDefuser.gameObject.activeInHierarchy)
            {
                _assignedBotDefuser = FindClosestLivingBot(TeamSide.Swat);
            }
            return _assignedBotDefuser == bot;
        }

        private SoldierBot FindClosestLivingBot(TeamSide side)
        {
            SoldierBot best = null;
            float bestD = float.MaxValue;
            var bots = SoldierBot.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || b.HoldInStandby || b.IsZombie || b.Team != side || !b.gameObject.activeInHierarchy)
                    continue;
                float d = (b.transform.position - SitePosition).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = b;
                }
            }
            return best;
        }

        public void ReportBotChanneling(SoldierBot bot, bool isDefuse)
        {
            if (bot == null || bot.IsDead) return;
            _activeChannelingBot = bot;
            if (isDefuse) _botDefusingThisFrame = true;
            else _botPlantingThisFrame = true;
        }

        private void Update()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.SelectedMode != GameModeType.BombDefusal)
            {
                if (_siteVisualRoot != null && _siteVisualRoot.activeSelf)
                    _siteVisualRoot.SetActive(false);
                return;
            }

            if (_siteVisualRoot != null && !_siteVisualRoot.activeSelf)
                _siteVisualRoot.SetActive(true);

            if (GameLoop.Instance.State != GameState.Playing)
            {
                IsPlanting = false;
                IsDefusing = false;
                ActiveOperatorLabel = "";
                return;
            }

            UpdateLocalPrompt();

            if (NetworkSessionService.IsPureClient)
            {
                PullRemoteClientState();
                TickPlantedAudioVisuals();
                return;
            }

            if (State == BombSiteState.Idle)
            {
                CheckDroppedBombPickups();
                ProcessIdleState();
            }
            else if (State == BombSiteState.Planted)
            {
                ProcessPlantedState();
            }

            PushServerNetworkState();
            _botDefusingThisFrame = false;
            _botPlantingThisFrame = false;
        }

        private void UpdateLocalPrompt()
        {
            PlayerFPSController p = GameLoop.Instance.Player;
            if (p == null || p.IsDead)
            {
                IsLocalPlayerInSite = false;
                CanLocalPlayerInteract = false;
                LocalPromptLabel = "";
                return;
            }

            float d = Vector3.Distance(new Vector3(p.transform.position.x, 0f, p.transform.position.z),
                                       new Vector3(SitePosition.x, 0f, SitePosition.z));
            IsLocalPlayerInSite = d <= PlantRadius;

            bool wantsPlant = State == BombSiteState.Idle && p.Team == TeamSide.Hostile && PlayerCarriesBomb && IsLocalPlayerInSite;
            bool wantsDefuse = State == BombSiteState.Planted && p.Team == TeamSide.Swat && IsLocalPlayerInSite;
            CanLocalPlayerInteract = wantsPlant || wantsDefuse;

            if (wantsPlant)
                LocalPromptLabel = "[HOLD E / PLANT] PLANT C4 BOMB IN SITE";
            else if (wantsDefuse)
                LocalPromptLabel = "[HOLD E / DEFUSE] DEFUSE PLANTED C4";
            else if (State == BombSiteState.Idle)
            {
                if (p.Team == TeamSide.Hostile)
                {
                    if (PlayerCarriesBomb)
                        LocalPromptLabel = $"[YOU HAVE C4] PLANT AT CENTER ({d:F0}m)";
                    else if (IsBombDropped)
                    {
                        float dDrop = Vector3.Distance(new Vector3(p.transform.position.x, 0f, p.transform.position.z),
                                                       new Vector3(DroppedBombPosition.x, 0f, DroppedBombPosition.z));
                        LocalPromptLabel = $"C4 DROPPED ({dDrop:F0}m) — WALK OVER TO PICK UP!";
                    }
                    else
                        LocalPromptLabel = $"COVER C4 CARRIER ({d:F0}m TO SITE)";
                }
                else
                {
                    LocalPromptLabel = IsBombDropped
                        ? "ENEMY C4 DROPPED — GUARD IT!"
                        : $"DEFEND CENTER BOMB ZONE ({d:F0}m)";
                }
            }
            else if (State == BombSiteState.Planted)
                LocalPromptLabel = p.Team == TeamSide.Swat
                    ? $"RUSH CENTER ({d:F0}m) TO DEFUSE C4 — {FuseRemaining:F1}s!"
                    : $"GUARD PLANTED C4 ({d:F0}m) — {FuseRemaining:F1}s!";
            else if (State == BombSiteState.Detonated)
                LocalPromptLabel = "C4 DETONATED — EXPLOSION!";
            else
                LocalPromptLabel = "";
        }

        private bool IsLocalPlayerHoldingInteract()
        {
            if (!CanLocalPlayerInteract) return false;
            Keyboard kb = Keyboard.current;
            bool keyHeld = kb != null && kb.eKey.isPressed;
            bool touchHeld = MobileTouchInput.Instance != null && MobileTouchInput.Instance.BombActionHeld;
            return keyHeld || touchHeld;
        }

        private void ProcessIdleState()
        {
            bool playerPlanting = State == BombSiteState.Idle && GameLoop.Instance.Player != null
                && !GameLoop.Instance.Player.IsDead && GameLoop.Instance.Player.Team == TeamSide.Hostile
                && PlayerCarriesBomb && IsLocalPlayerInSite && IsLocalPlayerHoldingInteract();

            bool onlineHostileClientPlanting = false;
            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
                onlineHostileClientPlanting = NetworkMatchSync.Instance.HasActiveOnlinePlanterInRange(SitePosition, PlantRadius);

            bool anyPlanting = playerPlanting || onlineHostileClientPlanting || _botPlantingThisFrame;
            IsPlanting = anyPlanting;
            IsDefusing = false;

            if (anyPlanting)
            {
                float dur = (playerPlanting || onlineHostileClientPlanting) ? PlayerPlantDuration : BotPlantDuration;
                ActionProgress = Mathf.Clamp01(ActionProgress + Time.deltaTime / dur);
                ActiveOperatorLabel = playerPlanting ? "YOU PLANTING C4..." : (_botPlantingThisFrame && _activeChannelingBot != null ? $"{_activeChannelingBot.BotName} PLANTING C4..." : "PLANTING C4...");

                if (!playerPlanting && Time.time - _lastPlantAlertTime > 4.5f)
                {
                    _lastPlantAlertTime = Time.time;
                    string msg = GameLoop.Instance.PlayerTeam == TeamSide.Swat
                        ? "ALERT: HOSTILE BOT PLANTING BOMB IN CENTER!"
                        : "ALLY BOT PLANTING C4 — COVER THE ZONE!";
                    GameLoop.Instance?.NotifyPickup(msg, Palette.Accent);
                }

                if (ActionProgress >= 1f)
                    CompletePlant();
            }
            else
            {
                if (ActionProgress > 0f)
                    ActionProgress = Mathf.Max(0f, ActionProgress - Time.deltaTime * 1.5f);
                ActiveOperatorLabel = "";
            }
        }

        private void CompletePlant()
        {
            State = BombSiteState.Planted;
            FuseRemaining = FuseDuration;
            ActionProgress = 0f;
            IsPlanting = false;
            IsDefusing = false;
            ActiveOperatorLabel = "";
            _nextBeepTime = Time.time;
            PlayerCarriesBomb = false;
            _assignedBotPlanter = null;
            IsBombDropped = false;
            if (_droppedBombObj != null) { Destroy(_droppedBombObj); _droppedBombObj = null; }

            if (_c4PackObj != null) _c4PackObj.SetActive(true);
            UpdateVisualColors();
            AudioManager.Instance?.PlayBombTick(SitePosition, true);
            GameLoop.Instance?.NotifyPickup($"BOMB HAS BEEN PLANTED! ({Mathf.RoundToInt(FuseDuration)}s TO DETONATION)", Palette.DangerRed);
            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.NotifyBombEventOnServer(1);
        }

        private void ProcessPlantedState()
        {
            FuseRemaining -= Time.deltaTime;
            TickPlantedAudioVisuals();

            bool playerDefusing = GameLoop.Instance.Player != null && !GameLoop.Instance.Player.IsDead
                && GameLoop.Instance.Player.Team == TeamSide.Swat && IsLocalPlayerInSite && IsLocalPlayerHoldingInteract();

            bool onlineSwatClientDefusing = false;
            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
                onlineSwatClientDefusing = NetworkMatchSync.Instance.HasActiveOnlineDefuserInRange(SitePosition, PlantRadius);

            bool anyDefusing = playerDefusing || onlineSwatClientDefusing || _botDefusingThisFrame;
            IsDefusing = anyDefusing;
            IsPlanting = false;

            if (anyDefusing)
            {
                float dur = (playerDefusing || onlineSwatClientDefusing) ? PlayerDefuseDuration : BotDefuseDuration;
                ActionProgress = Mathf.Clamp01(ActionProgress + Time.deltaTime / dur);
                ActiveOperatorLabel = playerDefusing ? "DEFUSING C4..." : (_botDefusingThisFrame && _activeChannelingBot != null ? $"{_activeChannelingBot.BotName} DEFUSING C4!" : "SWAT DEFUSING C4!");

                if (!playerDefusing && Time.time - _lastDefuseAlertTime > 4.0f)
                {
                    _lastDefuseAlertTime = Time.time;
                    string msg = GameLoop.Instance.PlayerTeam == TeamSide.Hostile
                        ? "WARNING: POLICE BOT DEFUSING BOMB! STOP HIM!"
                        : "ALLY BOT DEFUSING C4 — COVER CENTER ZONE!";
                    GameLoop.Instance?.NotifyPickup(msg, GameLoop.Instance.PlayerTeam == TeamSide.Hostile ? Palette.DangerRed : Palette.HealthGreen);
                }

                if (ActionProgress >= 1f)
                {
                    CompleteDefuse();
                    return;
                }
            }
            else
            {
                if (ActionProgress > 0f)
                    ActionProgress = Mathf.Max(0f, ActionProgress - Time.deltaTime * 1.5f);
                ActiveOperatorLabel = "";
            }

            if (FuseRemaining <= 0f)
                CompleteDetonation();
        }

        private void CompleteDefuse()
        {
            State = BombSiteState.Defused;
            ActionProgress = 1f;
            IsDefusing = false;
            IsPlanting = false;
            ActiveOperatorLabel = "";
            if (_c4PulseLight != null) _c4PulseLight.color = Palette.HealthGreen;
            UpdateVisualColors();
            AudioManager.Instance?.PlayBuyConfirm();
            GameLoop.Instance?.NotifyPickup("BOMB DEFUSED! SWAT VICTORY!", Palette.HealthGreen);
            if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
                NetworkMatchSync.Instance.EndMatchOnServer(0);
            GameLoop.Instance?.EndMatch(GameLoop.Instance.PlayerTeam == TeamSide.Swat);
        }

        private void CompleteDetonation()
        {
            if (State == BombSiteState.Detonated) return;
            State = BombSiteState.Detonated;
            FuseRemaining = 0f;
            IsDefusing = false;
            IsPlanting = false;
            IsDetonationSequencePlaying = true;
            ActionProgress = 1f;
            ActiveOperatorLabel = "";
            if (_c4PackObj != null) _c4PackObj.SetActive(false);
            UpdateVisualColors();

            TriggerDetonationFeedback();
            ApplyBlastDamageToSiteArea();
            GameLoop.Instance?.NotifyPickup("C4 DETONATED! KABOOM — HOSTILE VICTORY!", Palette.DangerRed);

            if (_detonationCoroutine != null) StopCoroutine(_detonationCoroutine);
            _detonationCoroutine = StartCoroutine(DetonationFinaleRoutine());
        }

        private System.Collections.IEnumerator DetonationFinaleRoutine()
        {
            yield return new WaitForSeconds(0.28f);
            AudioManager.Instance?.PlayExplosion(SitePosition + Vector3.up * 2f);
            yield return new WaitForSeconds(2.05f);
            IsDetonationSequencePlaying = false;
            _detonationCoroutine = null;
            if (GameLoop.Instance != null && GameLoop.Instance.State == GameState.Playing)
            {
                if (NetworkSessionService.IsHostOrServer && NetworkMatchSync.Instance != null)
                    NetworkMatchSync.Instance.EndMatchOnServer(1);
                GameLoop.Instance.EndMatch(GameLoop.Instance.PlayerTeam == TeamSide.Hostile);
            }
        }

        private void ApplyBlastDamageToSiteArea()
        {
            const float blastRadius = 15.0f;
            Vector3 blastCenter = SitePosition + Vector3.up * 0.5f;

            PlayerFPSController p = GameLoop.Instance?.Player;
            if (p != null && !p.IsDead)
            {
                float d = Vector3.Distance(p.transform.position, blastCenter);
                if (d <= blastRadius)
                {
                    int dmg = Mathf.RoundToInt(Mathf.Lerp(175f, 45f, d / blastRadius));
                    p.TakeDamage(dmg, false, "C4 EXPLOSION", TeamSide.Hostile, p.transform.position + Vector3.up, blastCenter);
                }
            }

            var bots = SoldierBot.ActiveBots;
            for (int i = 0; i < bots.Count; i++)
            {
                SoldierBot b = bots[i];
                if (b == null || b.IsDead || b.HoldInStandby || !b.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(b.transform.position, blastCenter);
                if (d <= blastRadius)
                {
                    int dmg = Mathf.RoundToInt(Mathf.Lerp(220f, 55f, d / blastRadius));
                    Vector3 pushDir = (b.transform.position - blastCenter).normalized;
                    b.TakeDamage(dmg, false, "C4 EXPLOSION", TeamSide.Hostile, b.transform.position + Vector3.up, Vector3.up, pushDir, false);
                }
            }
        }

        private void TriggerDetonationFeedback()
        {
            if (VfxPool.Instance != null)
                VfxPool.Instance.SpawnBombDetonationBlast(SitePosition);
            AudioManager.Instance?.PlayExplosion(SitePosition);
            GameLoop.Instance?.Player?.ApplyExplosionShake(1.0f);
        }

        private void TickPlantedAudioVisuals()
        {
            if (State != BombSiteState.Planted) return;
            float interval = FuseRemaining < 8f ? 0.25f : (FuseRemaining < 18f ? 0.55f : 1.0f);
            if (Time.time >= _nextBeepTime)
            {
                _nextBeepTime = Time.time + interval;
                AudioManager.Instance?.PlayBombTick(SitePosition, FuseRemaining < 10f);
            }
            if (_c4PulseLight != null)
            {
                float flash = Mathf.PingPong(Time.time * (FuseRemaining < 10f ? 8f : 3f), 1f);
                _c4PulseLight.intensity = 1.2f + flash * 4.5f;
            }
            UpdateVisualColors();
        }

        private void UpdateVisualColors()
        {
            Color col = State switch
            {
                BombSiteState.Planted => Palette.DangerRed,
                BombSiteState.Defused => Palette.HealthGreen,
                BombSiteState.Detonated => Palette.Shadow,
                _ => Palette.Accent
            };

            if (_ringMat != null)
            {
                _ringMat.color = col;
                if (_ringMat.HasProperty("_BaseColor")) _ringMat.SetColor("_BaseColor", col);
                if (_ringMat.HasProperty("_EmissionColor")) _ringMat.SetColor("_EmissionColor", col * 1.9f);
            }
            if (_beaconMat != null)
            {
                Color bCol = new Color(col.r, col.g, col.b, State == BombSiteState.Planted ? 0.26f : 0.14f);
                _beaconMat.color = bCol;
                if (_beaconMat.HasProperty("_BaseColor")) _beaconMat.SetColor("_BaseColor", bCol);
            }
        }

        private void PushServerNetworkState()
        {
            if (!NetworkSessionService.IsHostOrServer || NetworkMatchSync.Instance == null || !NetworkMatchSync.Instance.IsSpawned)
                return;
            NetworkMatchSync.Instance.NetBombState.Value = (int)State;
            NetworkMatchSync.Instance.NetBombTimer.Value = FuseRemaining;
            NetworkMatchSync.Instance.NetBombProgress.Value = ActionProgress;
            NetworkMatchSync.Instance.NetBombActionType.Value = IsDefusing ? 2 : (IsPlanting ? 1 : 0);
        }

        private void PullRemoteClientState()
        {
            if (NetworkMatchSync.Instance == null || !NetworkMatchSync.Instance.IsSpawned) return;
            BombSiteState netState = (BombSiteState)NetworkMatchSync.Instance.NetBombState.Value;
            if (netState != State)
            {
                State = netState;
                if (_c4PackObj != null) _c4PackObj.SetActive(State == BombSiteState.Planted);
                if (State == BombSiteState.Detonated)
                    TriggerDetonationFeedback();
                UpdateVisualColors();
            }
            FuseRemaining = NetworkMatchSync.Instance.NetBombTimer.Value;
            ActionProgress = NetworkMatchSync.Instance.NetBombProgress.Value;
            int act = NetworkMatchSync.Instance.NetBombActionType.Value;
            IsPlanting = act == 1;
            IsDefusing = act == 2;
            ActiveOperatorLabel = IsDefusing ? "DEFUSING C4..." : (IsPlanting ? "PLANTING C4..." : "");
        }
    }
}
