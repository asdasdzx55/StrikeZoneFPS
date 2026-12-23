using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace StrikeZone
{
    /// <summary>
    /// Tactical NavMesh AI combatant for both Hostile (Terrorist) and Allied (SWAT) squads.
    /// Uses Humanoid BlendTree while alive, physics ragdoll death animation on elimination,
    /// world-space health bar, and self-ignoring RaycastAll firing.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class SoldierBot : MonoBehaviour
    {
        [Header("Identity & Team")]
        [SerializeField] private TeamSide team = TeamSide.Hostile;
        [SerializeField] private string botName = "HOSTILE-01";
        [SerializeField] private int maxHealth = 100;

        [Header("Combat")]
        [SerializeField] private float detectRange = 38f;
        [SerializeField] private float engageRange = 24f;
        [SerializeField] private float fireInterval = 0.25f;
        [SerializeField] private int botDamage = 15;
        [SerializeField] private float aimSpread = 0.045f;
        [SerializeField] private LayerMask sightMask = ~0;

        [Header("Setup")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform[] patrolWaypoints;

        public TeamSide Team => team;
        public TeamSide OriginalTeam { get; private set; }
        public Vector3 InitialSceneSpawnPos { get; private set; }
        public Quaternion InitialSceneSpawnRot { get; private set; }
        public bool IsZombie => _isZombie;
        public bool IsBossZombie => _isBossZombie;
        public bool IsExplosiveZombie => _isExplosiveZombie;
        private bool _isExplosiveZombie;
        private bool _explosiveMatApplied;
        public bool IsHorrorTitan => _isHorrorTitan;
        public bool IsTitanEnraged => _titanEnraged;
        public Vector3 SpawnPos => _spawnPos;
        public Quaternion SpawnRot => _spawnRot;
        public string BotName => botName;
        public bool IsDead { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth => maxHealth;
        public bool DisableRespawn { get; set; }
        public bool IsTutorialGuard { get; set; }
        public bool HoldInStandby { get; set; }
        public int NetworkIndex { get; set; } = -1;

        private Vector3 _remoteTargetPos;
        private float _remoteTargetYaw;
        private bool _hasRemoteSnapshot;
        private bool _appliedRemoteRole;

        private NavMeshAgent _agent;
        private Animator _animator;
        private RagdollHelper _ragdoll;
        private BotHealthBar _healthBar;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private int _waypointIndex;
        private float _nextFireTime;
        private float _reactionWaitUntil;
        private Transform _lastSeenTarget;
        private float _strafeTimer;
        private float _strafeDir = 1f;
        private float _respawnTimer;
        private Transform _currentTarget;
        private Collider[] _hitboxColliders;
        private bool _isZombie;
        private bool _isBossZombie;
        private bool _isHorrorTitan;
        private bool _isEmerging;
        private bool _horrorGearBuilt;
        private bool _titanEnraged;
        private string _originalName;
        private float _baseSpeed = 3.8f;
        private GameObject _zombieWalkerObj;
        private GameObject _zombieBossObj;
        private GameObject _zombieMutantObj;
        private GameObject _activeZombieRoot;
        private Animator _activeZombieAnim;
        private Coroutine _emergeRoutine;
        private Transform _botRifleMount;
        private SoldierWeaponIK _weaponIk;
        private float _nextZombieGroanTime;
        private Vector3 _rallyDestination;
        private float _rallyUntil;
        private float _takingCoverUntil;
        private float _coverEvaluateCd;
        private float _underFireUntil;
        private Vector3 _coverSpot;
        private Vector3 _lastThreatPos;
        private float _visualCrouchBlend;
        private float _origVisualY;
        private bool _hasOrigVisualY;
        private UnityEngine.AI.NavMeshPath _coverPath;

        public bool IsTakingCover => Time.time < _takingCoverUntil;
        public bool IsCrouchingInCover => IsTakingCover && Vector3.Distance(transform.position, _coverSpot) < 1.85f;
        private static readonly int AttackParam = Animator.StringToHash("Attack");
        private static readonly int DeadParam = Animator.StringToHash("Dead");
        private readonly Dictionary<Renderer, Material[]> _origMats = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, Material[]> _zombieMats = new Dictionary<Renderer, Material[]>();

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly List<SoldierBot> AllBots = new List<SoldierBot>();

        public static IReadOnlyList<SoldierBot> ActiveBots => AllBots;

        public static SoldierBot GetActiveBoss()
        {
            for (int i = 0; i < AllBots.Count; i++)
            {
                SoldierBot b = AllBots[i];
                if (b != null && !b.IsDead && b.gameObject.activeInHierarchy && !b.HoldInStandby && (b._isBossZombie || b._isHorrorTitan))
                    return b;
            }
            return null;
        }

        public void Configure(TeamSide assignedTeam, string assignedName, Transform[] waypoints, GameObject rifleAsset)
        {
            team = assignedTeam;
            botName = assignedName;
            patrolWaypoints = waypoints;
            AttachRifleProp(rifleAsset);
        }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            if (_agent != null) _baseSpeed = _agent.speed;
            _animator = GetComponentInChildren<Animator>(true);
            OriginalTeam = team;
            _originalName = botName;
            InitialSceneSpawnPos = transform.position;
            InitialSceneSpawnRot = transform.rotation;
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            Health = maxHealth;

            // Collect only Hitbox colliders (Body & Head)
            var hbs = GetComponentsInChildren<Hitbox>(true);
            _hitboxColliders = new Collider[hbs.Length];
            for (int i = 0; i < hbs.Length; i++)
                _hitboxColliders[i] = hbs[i].GetComponent<Collider>();

            // Keep kinematic Rigidbody on root so trigger/physics queries remain valid while NavMeshAgent steers.
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;

            if (visualRoot != null)
            {
                _ragdoll = visualRoot.GetComponent<RagdollHelper>();
                if (_ragdoll == null) _ragdoll = visualRoot.AddComponent<RagdollHelper>();
                _ragdoll.Initialize(_animator);

                _botRifleMount = visualRoot.transform.Find("BotRifleMount");
                if (_botRifleMount != null && _animator != null && _animator.isHuman)
                {
                    _weaponIk = _animator.gameObject.GetComponent<SoldierWeaponIK>();
                    if (_weaponIk == null) _weaponIk = _animator.gameObject.AddComponent<SoldierWeaponIK>();
                    _weaponIk.Initialize(_animator, this, _botRifleMount, muzzlePoint);
                }
            }

            _healthBar = gameObject.GetComponent<BotHealthBar>();
            if (_healthBar == null) _healthBar = gameObject.AddComponent<BotHealthBar>();
            _healthBar.Initialize(team);
            _healthBar.SetHealthRatio(1f, true);

            EnsureSkinnedMeshesAlwaysVisible();
        }

        private void EnsureSkinnedMeshesAlwaysVisible()
        {
            foreach (SkinnedMeshRenderer smr in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr != null) smr.updateWhenOffscreen = true;
            }
        }

        private void EnsureTeamHumanVisual(TeamSide targetTeam)
        {
            if (visualRoot == null) return;
            bool isSwatTarget = targetTeam == TeamSide.Swat;
            bool currentlySwat = false;
            bool currentlyNewHostile = false;
            foreach (Transform t in visualRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                if (t.name == "ArmorBlack_HelmetShell") { currentlySwat = true; break; }
                if (t.name == "UrbanInsurgent_ArtStore3D") { currentlyNewHostile = true; break; }
            }
            if (isSwatTarget ? currentlySwat : currentlyNewHostile) return;

            string resPath = isSwatTarget ? "Characters/SwatVisual" : "Characters/HostileVisual";
            GameObject prefab = Resources.Load<GameObject>(resPath);
            if (prefab == null) return;

            Vector3 oldLocalPos = visualRoot.transform.localPosition;
            Quaternion oldLocalRot = visualRoot.transform.localRotation;
            Vector3 oldLocalScale = visualRoot.transform.localScale;
            Transform savedRifle = _botRifleMount != null ? _botRifleMount : visualRoot.transform.Find("BotRifleMount");
            if (savedRifle != null) savedRifle.SetParent(transform, true);
            Transform savedMuzzle = muzzlePoint;
            if (savedMuzzle != null && savedMuzzle.IsChildOf(visualRoot.transform)) savedMuzzle.SetParent(transform, true);

            GameObject oldVis = visualRoot;
            GameObject newVis = Instantiate(prefab, transform);
            newVis.name = "VisualRoot";
            newVis.transform.localPosition = oldLocalPos;
            newVis.transform.localRotation = oldLocalRot;
            newVis.transform.localScale = oldLocalScale;

            // Remove any extra BotRifleMount bundled inside the template prefab and keep our bot's own mount
            Transform extraRifle = newVis.transform.Find("BotRifleMount");
            if (extraRifle != null) Destroy(extraRifle.gameObject);

            if (savedRifle != null)
            {
                savedRifle.SetParent(newVis.transform, false);
                savedRifle.localPosition = new Vector3(0.14f, 1.25f, 0.25f);
                savedRifle.localRotation = Quaternion.identity;
                _botRifleMount = savedRifle;
            }
            if (savedMuzzle != null && savedMuzzle.parent == transform)
                savedMuzzle.SetParent(newVis.transform, true);

            oldVis.SetActive(false);
            Destroy(oldVis);
            visualRoot = newVis;
            _origMats.Clear();
            _zombieMats.Clear();
            _animator = visualRoot.GetComponentInChildren<Animator>(true);
            if (_animator != null)
            {
                _animator.applyRootMotion = false;
                _animator.Rebind();
            }
            _ragdoll = visualRoot.GetComponent<RagdollHelper>();
            if (_ragdoll == null) _ragdoll = visualRoot.AddComponent<RagdollHelper>();
            _ragdoll.Initialize(_animator);

            if (_botRifleMount != null && _animator != null && _animator.isHuman)
            {
                _weaponIk = _animator.gameObject.GetComponent<SoldierWeaponIK>();
                if (_weaponIk == null) _weaponIk = _animator.gameObject.AddComponent<SoldierWeaponIK>();
                _weaponIk.Initialize(_animator, this, _botRifleMount, muzzlePoint);
            }
            _origVisualY = visualRoot.transform.localPosition.y;
            _hasOrigVisualY = true;
            EnsureSkinnedMeshesAlwaysVisible();
        }

        private void OnEnable()
        {
            if (!AllBots.Contains(this)) AllBots.Add(this);
        }

        private void OnDisable()
        {
            AllBots.Remove(this);
        }

        public void ScaleBotStatsForTutorial(int exactMaxHp, int exactDamage, float exactSpeed)
        {
            if (exactMaxHp > 0)
            {
                maxHealth = exactMaxHp;
                Health = maxHealth;
            }
            if (exactDamage > 0) botDamage = exactDamage;
            if (exactSpeed > 0f && _agent != null) _agent.speed = exactSpeed;
        }

        public void SetSpawnPoint(Vector3 pos, Quaternion rot)
        {
            _spawnPos = pos;
            _spawnRot = rot;
            if (_agent != null && _agent.isOnNavMesh)
                _agent.Warp(pos);
            else
                transform.position = pos;
            transform.rotation = rot;
        }

        public static bool AreAllied(TeamSide a, TeamSide b)
        {
            if (a == b) return true;
            if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.StoryCampaign)
                return a != TeamSide.Swat && b != TeamSide.Swat;
            return false;
        }

        public void ApplyMatchRole(TeamSide assignedTeam, bool zombie, int wave, bool isBoss = false, bool isHorrorTitan = false, bool isExplosive = false)
        {
            team = assignedTeam;
            _rallyUntil = 0f;
            _takingCoverUntil = 0f;
            _underFireUntil = 0f;
            _visualCrouchBlend = 0f;
            if (visualRoot != null && _hasOrigVisualY)
            {
                Vector3 lp = visualRoot.transform.localPosition;
                lp.y = _origVisualY;
                visualRoot.transform.localPosition = lp;
            }
            EnsureSkinnedMeshesAlwaysVisible();
            _isZombie = zombie;
            _isBossZombie = zombie && (isBoss || isHorrorTitan);
            _isHorrorTitan = zombie && isHorrorTitan;
            _isExplosiveZombie = zombie && !_isBossZombie && isExplosive;
            IsTutorialGuard = false;

            bool hasCustomZombieMesh = zombie && EnsureZombieVisual(_isBossZombie, _isHorrorTitan, _isExplosiveZombie);
            if (!zombie)
            {
                if (_zombieWalkerObj != null) _zombieWalkerObj.SetActive(false);
                if (_zombieBossObj != null) _zombieBossObj.SetActive(false);
                if (_zombieMutantObj != null) _zombieMutantObj.SetActive(false);
                _activeZombieRoot = null;
                _activeZombieAnim = null;
                EnsureTeamHumanVisual(assignedTeam);
            }
            transform.localScale = _isHorrorTitan ? Vector3.one * 1.85f : (_isBossZombie ? Vector3.one * 1.48f : (_isExplosiveZombie ? Vector3.one * 1.22f : Vector3.one));

            if (visualRoot != null)
            {
                Transform rifle = _botRifleMount != null ? _botRifleMount : visualRoot.transform.Find("BotRifleMount");
                if (rifle != null) rifle.gameObject.SetActive(!zombie);

                foreach (Renderer r in visualRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null) continue;
                    r.enabled = !hasCustomZombieMesh;
                    if (hasCustomZombieMesh) continue;

                    if (!_origMats.ContainsKey(r))
                        _origMats[r] = r.sharedMaterials;

                    if (zombie)
                    {
                        if (!_zombieMats.TryGetValue(r, out Material[] zMats))
                        {
                            Material[] src = _origMats[r];
                            zMats = new Material[src.Length];
                            Color col = _isBossZombie ? Palette.BossCrimson : Palette.ZombieBrightSkin;
                            Color em = _isBossZombie ? Palette.BossEmission : Palette.ZombieEmission;
                            for (int m = 0; m < src.Length; m++)
                            {
                                Material mat = src[m] != null ? new Material(src[m]) : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                                if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
                                mat.EnableKeyword("_EMISSION");
                                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", em);
                                zMats[m] = mat;
                            }
                            _zombieMats[r] = zMats;
                        }
                        r.sharedMaterials = zMats;
                    }
                    else if (_origMats.TryGetValue(r, out Material[] orig))
                    {
                        r.sharedMaterials = orig;
                    }
                }
            }

            bool isEnemy = GameLoop.Instance == null || assignedTeam != GameLoop.Instance.PlayerTeam;
            float hpMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultyHealthMult : 1f;
            float dmgMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultyDamageMult : 1f;
            float spdMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultySpeedMult : 1f;
            float rateMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultyFireIntervalMult : 1f;
            float sprMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultySpreadMult : 1f;
            float detMult = isEnemy && GameLoop.Instance != null ? GameLoop.Instance.DifficultyDetectMult : 1f;

            if (zombie)
            {
                if (_isHorrorTitan)
                {
                    _titanEnraged = false;
                    botName = "OMEGA HAMMER TITAN";
                    maxHealth = Mathf.RoundToInt((2600 + (wave - 1) * 450) * hpMult);
                    Health = maxHealth;
                    detectRange = 140f * detMult;
                    engageRange = 3.6f;
                    fireInterval = 0.85f * rateMult;
                    botDamage = Mathf.Max(22, Mathf.RoundToInt(55 * dmgMult));
                    if (_agent != null)
                    {
                        _agent.speed = (5.5f + (wave - 1) * 0.2f) * spdMult;
                        _agent.stoppingDistance = 2.35f;
                    }
                }
                else if (_isExplosiveZombie)
                {
                    botName = "EXPLOSIVE BOOMER";
                    maxHealth = Mathf.RoundToInt((145 + (wave - 1) * 30) * hpMult);
                    Health = maxHealth;
                    detectRange = 115f * detMult;
                    engageRange = 2.4f;
                    fireInterval = 1.0f * rateMult;
                    botDamage = Mathf.Max(10, Mathf.RoundToInt(20 * dmgMult));
                    if (_agent != null)
                    {
                        _agent.speed = (4.6f + (wave - 1) * 0.16f) * spdMult;
                        _agent.stoppingDistance = 1.9f;
                    }
                    if (_activeZombieRoot != null && !_explosiveMatApplied)
                    {
                        _explosiveMatApplied = true;
                        Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                        foreach (Renderer r in _activeZombieRoot.GetComponentsInChildren<Renderer>(true))
                        {
                            if (r == null) continue;
                            Material m = r.sharedMaterial != null ? new Material(r.sharedMaterial) : new Material(lit);
                            Color glow = new Color(1.0f, 0.44f, 0.08f, 1f);
                            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", glow);
                            if (m.HasProperty("_Color")) m.SetColor("_Color", glow);
                            m.EnableKeyword("_EMISSION");
                            if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(1.0f, 0.36f, 0.04f) * 1.55f);
                            r.sharedMaterial = m;
                        }
                    }
                }
                else if (_isBossZombie)
                {
                    botName = "GIANT BOSS MUTANT";
                    maxHealth = Mathf.RoundToInt((400 + (wave - 1) * 130) * hpMult);
                    Health = maxHealth;
                    detectRange = 110f * detMult;
                    engageRange = 2.65f;
                    fireInterval = 1.05f * rateMult;
                    botDamage = Mathf.Max(8, Mathf.RoundToInt(32 * dmgMult));
                    if (_agent != null)
                    {
                        _agent.speed = (4.6f + (wave - 1) * 0.18f) * spdMult;
                        _agent.stoppingDistance = 1.95f;
                    }
                }
                else
                {
                    botName = $"ZOMBIE-{Mathf.Abs(GetInstanceID() % 89) + 10}";
                    maxHealth = Mathf.RoundToInt((100 + (wave - 1) * 25) * hpMult);
                    Health = maxHealth;
                    detectRange = 110f * detMult;
                    engageRange = 2.15f;
                    fireInterval = 0.85f * rateMult;
                    botDamage = Mathf.Max(5, Mathf.RoundToInt(18 * dmgMult));
                    if (_agent != null)
                    {
                        _agent.speed = (5.2f + (wave - 1) * 0.25f) * spdMult;
                        _agent.stoppingDistance = 1.45f;
                    }
                }
                if (_activeZombieAnim != null)
                {
                    _activeZombieAnim.SetBool(DeadParam, false);
                    _activeZombieAnim.SetFloat(SpeedParam, 0f);
                }
                if (!HoldInStandby)
                    TriggerEmergeFromGround();
            }
            else
            {
                botName = ResolveTeamCallsign(assignedTeam);
                maxHealth = Mathf.RoundToInt(100 * hpMult);
                Health = maxHealth;
                detectRange = 45f * detMult;
                engageRange = 24f;
                fireInterval = 0.25f * rateMult;
                botDamage = Mathf.Max(4, Mathf.RoundToInt(15 * dmgMult));
                aimSpread = 0.045f * sprMult;
                if (_agent != null)
                {
                    _agent.speed = _baseSpeed * (isEnemy ? spdMult : 1f);
                    _agent.stoppingDistance = 1.15f;
                }
            }

            _healthBar?.SetTeamColor(team, _isBossZombie);
            _healthBar?.SetHealthRatio(1f, !HoldInStandby);
        }

        private string ResolveTeamCallsign(TeamSide assignedTeam)
        {
            string raw = _originalName ?? "";
            if (assignedTeam == TeamSide.Swat)
            {
                if (raw.StartsWith("SWAT", StringComparison.OrdinalIgnoreCase))
                    return raw;
                string[] swatPool = { "SWAT-RECON", "SWAT-DELTA", "SWAT-ECHO", "SWAT-FALCON", "SWAT-SHIELD" };
                return swatPool[Mathf.Abs(GetInstanceID()) % swatPool.Length];
            }
            if (raw.StartsWith("HOSTILE", StringComparison.OrdinalIgnoreCase))
                return raw;
            string[] hostPool = { "HOSTILE-ALPHA", "HOSTILE-VIPER", "HOSTILE-RAIDER", "HOSTILE-COBRA", "HOSTILE-GHOST" };
            return hostPool[Mathf.Abs(GetInstanceID()) % hostPool.Length];
        }

        private bool EnsureZombieVisual(bool boss, bool horrorTitan, bool explosive = false)
        {
            if (_zombieWalkerObj != null) _zombieWalkerObj.SetActive(false);
            if (_zombieBossObj != null) _zombieBossObj.SetActive(false);
            if (_zombieMutantObj != null) _zombieMutantObj.SetActive(false);
            _activeZombieAnim = null;
            _activeZombieRoot = null;

            bool useMutant = boss && !horrorTitan && !explosive;
            bool useBoss = horrorTitan || explosive;

            GameObject targetObj = useMutant ? _zombieMutantObj : (useBoss ? _zombieBossObj : _zombieWalkerObj);
            if (targetObj == null)
            {
                string resPath = useMutant ? "Zombies/Mutant1Zombie" : (useBoss ? "Zombies/ZombieBoss" : "Zombies/ZombieWalker");
                GameObject prefab = Resources.Load<GameObject>(resPath);
                if (prefab == null && useMutant)
                {
                    useMutant = false;
                    useBoss = true;
                    prefab = Resources.Load<GameObject>("Zombies/ZombieBoss");
                }
                if (prefab == null) return false;
                targetObj = Instantiate(prefab, transform);
                targetObj.transform.localPosition = Vector3.zero;
                targetObj.transform.localRotation = Quaternion.identity;
                foreach (Collider c in targetObj.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                if (useMutant) _zombieMutantObj = targetObj;
                else if (useBoss) _zombieBossObj = targetObj;
                else _zombieWalkerObj = targetObj;
            }

            targetObj.SetActive(true);
            _activeZombieRoot = targetObj;
            _activeZombieAnim = targetObj.GetComponentInChildren<Animator>(true);
            if (horrorTitan && !_horrorGearBuilt && _activeZombieAnim != null)
                BuildHorrorTitanGear(targetObj, _activeZombieAnim);
            return true;
        }

        private void BuildHorrorTitanGear(GameObject bossRoot, Animator anim)
        {
            _horrorGearBuilt = true;
            Shader lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Keep gritty dark horror skin texture intact while darkening to menacing burnt blood-charcoal
            foreach (Renderer r in bossRoot.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                Material m = r.sharedMaterial != null ? new Material(r.sharedMaterial) : new Material(lit);
                Color flesh = new Color(0.46f, 0.16f, 0.16f, 1f);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", flesh);
                if (m.HasProperty("_Color")) m.SetColor("_Color", flesh);
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", new Color(0.14f, 0.015f, 0.015f));
                r.sharedMaterial = m;
            }

            Material obsidianMat = MakeHorrorPartMat(lit, new Color(0.10f, 0.11f, 0.13f), 0.85f, 0.60f, Color.black);
            Material bloodSteelMat = MakeHorrorPartMat(lit, new Color(0.38f, 0.04f, 0.04f), 0.80f, 0.55f, new Color(0.55f, 0.03f, 0.02f));
            Material boneMat = MakeHorrorPartMat(lit, new Color(0.18f, 0.08f, 0.07f), 0.25f, 0.45f, Color.black);
            Material crimsonEyeMat = MakeHorrorPartMat(lit, Palette.DangerRed, 0.2f, 0.9f, new Color(2.4f, 0.12f, 0.08f));

            // 1. Giant Spiked War Hammer in Right Hand (lossyScale-normalized so size is exact in meters!)
            Transform rHand = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.RightHand) : null;
            if (rHand != null)
            {
                float hNorm = 1.65f / Mathf.Max(0.02f, rHand.lossyScale.x);
                GameObject hammer = new GameObject("TitanWarHammer");
                hammer.transform.SetParent(rHand, false);
                hammer.transform.localPosition = new Vector3(0.02f * hNorm, 0.04f * hNorm, 0.02f * hNorm);
                hammer.transform.localRotation = Quaternion.Euler(78f, 0f, -12f);
                hammer.transform.localScale = Vector3.one * hNorm;

                MakeHorrorMesh(hammer.transform, "Shaft", PrimitiveType.Cylinder, new Vector3(0f, 0.38f, 0f), new Vector3(0.042f, 0.58f, 0.042f), Vector3.zero, obsidianMat);
                MakeHorrorMesh(hammer.transform, "HeadCore", PrimitiveType.Cube, new Vector3(0f, 0.94f, 0f), new Vector3(0.24f, 0.24f, 0.44f), Vector3.zero, obsidianMat);
                MakeHorrorMesh(hammer.transform, "MoltenBand", PrimitiveType.Cube, new Vector3(0f, 0.94f, 0f), new Vector3(0.255f, 0.07f, 0.36f), Vector3.zero, bloodSteelMat);
                MakeHorrorMesh(hammer.transform, "FrontSpike", PrimitiveType.Cylinder, new Vector3(0f, 0.94f, 0.25f), new Vector3(0.065f, 0.09f, 0.065f), new Vector3(90f, 0f, 0f), bloodSteelMat);
                MakeHorrorMesh(hammer.transform, "BackSpike", PrimitiveType.Cylinder, new Vector3(0f, 0.94f, -0.25f), new Vector3(0.065f, 0.09f, 0.065f), new Vector3(90f, 0f, 0f), bloodSteelMat);
                MakeHorrorMesh(hammer.transform, "TopSpike", PrimitiveType.Cylinder, new Vector3(0f, 1.12f, 0f), new Vector3(0.045f, 0.10f, 0.045f), Vector3.zero, bloodSteelMat);
            }

            // 2. Demon Horns + Glowing Blazing Eyes on Head
            Transform head = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.Head) : null;
            if (head != null)
            {
                float headNorm = 1.65f / Mathf.Max(0.02f, head.lossyScale.x);
                GameObject headGear = new GameObject("TitanHeadGear");
                headGear.transform.SetParent(head, false);
                headGear.transform.localScale = Vector3.one * headNorm;

                MakeHorrorMesh(headGear.transform, "HornL", PrimitiveType.Cylinder, new Vector3(-0.09f, 0.18f, 0.02f), new Vector3(0.036f, 0.14f, 0.036f), new Vector3(14f, 0f, 34f), boneMat);
                MakeHorrorMesh(headGear.transform, "HornR", PrimitiveType.Cylinder, new Vector3(0.09f, 0.18f, 0.02f), new Vector3(0.036f, 0.14f, 0.036f), new Vector3(14f, 0f, -34f), boneMat);
                MakeHorrorMesh(headGear.transform, "EyeL", PrimitiveType.Sphere, new Vector3(-0.045f, 0.06f, 0.105f), new Vector3(0.028f, 0.020f, 0.020f), Vector3.zero, crimsonEyeMat);
                MakeHorrorMesh(headGear.transform, "EyeR", PrimitiveType.Sphere, new Vector3(0.045f, 0.06f, 0.105f), new Vector3(0.028f, 0.020f, 0.020f), Vector3.zero, crimsonEyeMat);
            }

            // 3. Spinal & Shoulder Horror Spikes
            Transform chest = anim.isHuman ? anim.GetBoneTransform(HumanBodyBones.UpperChest) ?? anim.GetBoneTransform(HumanBodyBones.Chest) : null;
            if (chest != null)
            {
                float chNorm = 1.65f / Mathf.Max(0.02f, chest.lossyScale.x);
                GameObject chestGear = new GameObject("TitanChestSpikes");
                chestGear.transform.SetParent(chest, false);
                chestGear.transform.localScale = Vector3.one * chNorm;

                MakeHorrorMesh(chestGear.transform, "ShoulderSpikeL", PrimitiveType.Cylinder, new Vector3(-0.26f, 0.14f, 0f), new Vector3(0.048f, 0.13f, 0.048f), new Vector3(0f, 0f, 45f), bloodSteelMat);
                MakeHorrorMesh(chestGear.transform, "ShoulderSpikeR", PrimitiveType.Cylinder, new Vector3(0.26f, 0.14f, 0f), new Vector3(0.048f, 0.13f, 0.048f), new Vector3(0f, 0f, -45f), bloodSteelMat);
                for (int s = 0; s < 3; s++)
                    MakeHorrorMesh(chestGear.transform, $"SpineSpike_{s}", PrimitiveType.Cylinder, new Vector3(0f, 0.12f - s * 0.10f, -0.18f), new Vector3(0.035f, 0.09f, 0.035f), new Vector3(-65f, 0f, 0f), boneMat);
            }
        }

        private static Material MakeHorrorPartMat(Shader lit, Color baseCol, float metallic, float smooth, Color emission)
        {
            Material m = new Material(lit);
            m.color = baseCol;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", baseCol);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (emission.maxColorComponent > 0.01f)
            {
                m.EnableKeyword("_EMISSION");
                if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", emission);
            }
            return m;
        }

        private static void MakeHorrorMesh(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Vector3 euler, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        public void TriggerEmergeFromGround()
        {
            if (!_isZombie || _activeZombieRoot == null || !gameObject.activeInHierarchy) return;
            if (_emergeRoutine != null) StopCoroutine(_emergeRoutine);
            _emergeRoutine = StartCoroutine(EmergeFromGroundRoutine());
        }

        private IEnumerator EmergeFromGroundRoutine()
        {
            _isEmerging = true;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
            }
            VfxPool.Instance?.SpawnImpact(transform.position + Vector3.up * 0.12f, Vector3.up, false);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                _activeZombieAnim.SetTrigger(AttackParam);

            float elapsed = 0f;
            float dur = _isBossZombie ? 1.45f : 1.15f;
            while (elapsed < dur && !IsDead && _activeZombieRoot != null)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = 1f - Mathf.Pow(1f - t, 2.2f);
                _activeZombieRoot.transform.localPosition = new Vector3(0f, Mathf.Lerp(-1.95f, 0f, ease), 0f);
                float rock = (1f - t) * Mathf.Sin(elapsed * 14f) * 9f;
                _activeZombieRoot.transform.localRotation = Quaternion.Euler(Mathf.Lerp(18f, 0f, t), 0f, rock);
                if (Mathf.FloorToInt(elapsed * 4f) != Mathf.FloorToInt((elapsed - Time.deltaTime) * 4f))
                    VfxPool.Instance?.SpawnImpact(transform.position + Vector3.up * 0.08f, Vector3.up, false);
                yield return null;
            }
            if (_activeZombieRoot != null)
            {
                _activeZombieRoot.transform.localPosition = Vector3.zero;
                _activeZombieRoot.transform.localRotation = Quaternion.identity;
            }
            _isEmerging = false;
            if (_agent != null && _agent.isOnNavMesh && !IsDead)
                _agent.isStopped = false;
        }

        private void Start()
        {
            _waypointIndex = UnityEngine.Random.Range(0, patrolWaypoints != null ? Mathf.Max(1, patrolWaypoints.Length) : 1);
            MoveToNextWaypoint();
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            if (GameLoop.Instance.State == GameState.Title)
            {
                if (_animator != null && _animator.enabled) _animator.SetFloat(SpeedParam, 0f);
                return;
            }

            if (GameLoop.Instance.State != GameState.Playing || HoldInStandby || _isEmerging)
            {
                if (_agent.isOnNavMesh && !_agent.isStopped) _agent.isStopped = true;
                if (HoldInStandby && _healthBar != null) _healthBar.SetHealthRatio((float)Health / Mathf.Max(1, maxHealth), false);
                return;
            }

            if (NetworkSessionService.IsPureClient)
            {
                if (_agent != null && _agent.enabled) _agent.enabled = false;
                if (_hasRemoteSnapshot && !IsDead)
                {
                    Vector3 prev = transform.position;
                    transform.position = Vector3.Lerp(transform.position, _remoteTargetPos, Mathf.Min(1f, Time.deltaTime * 12f));
                    float nextY = Mathf.LerpAngle(transform.eulerAngles.y, _remoteTargetYaw, Mathf.Min(1f, Time.deltaTime * 12f));
                    transform.rotation = Quaternion.Euler(0f, nextY, 0f);
                    float spd = (transform.position - prev).magnitude / Mathf.Max(0.001f, Time.deltaTime);
                    if (_animator != null && _animator.enabled) _animator.SetFloat(SpeedParam, Mathf.Clamp(spd, 0f, 6f), 0.12f, Time.deltaTime);
                    if (_activeZombieAnim != null && _activeZombieAnim.enabled) _activeZombieAnim.SetFloat(SpeedParam, Mathf.Clamp(spd, 0f, 6f), 0.10f, Time.deltaTime);
                }
                return;
            }

            if (IsDead)
            {
                if (DisableRespawn) return;
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    Respawn();
                return;
            }

            if (_agent.isOnNavMesh && _agent.isStopped)
                _agent.isStopped = false;

            // 3-second safe grace window at match/wave start: zombies groan/emerge without sprinting at or attacking the player!
            if (_isZombie && GameLoop.Instance != null && GameLoop.Instance.IsZombieGraceActive)
            {
                if (_agent.isOnNavMesh) _agent.isStopped = true;
                if (Time.time >= _nextZombieGroanTime)
                {
                    _nextZombieGroanTime = Time.time + 2.8f;
                    AudioManager.Instance?.PlayZombieGroan(transform.position, _isBossZombie);
                }
                if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                    _activeZombieAnim.SetFloat(SpeedParam, 0f, 0.12f, Time.deltaTime);
                return;
            }

            _currentTarget = FindNearestVisibleEnemy();
            if (_currentTarget != _lastSeenTarget)
            {
                _lastSeenTarget = _currentTarget;
                if (_currentTarget != null && !_isZombie)
                    _reactionWaitUntil = Time.time + (GameLoop.Instance != null ? GameLoop.Instance.DifficultyReactionDelay : 0.2f);
            }
            _weaponIk?.SetAimTarget(_currentTarget);

            if (_isZombie && Time.time >= _nextZombieGroanTime)
            {
                _nextZombieGroanTime = Time.time + UnityEngine.Random.Range(_isBossZombie ? 3.5f : 3.0f, 6.8f);
                AudioManager.Instance?.PlayZombieGroan(transform.position, _isBossZombie);
            }

            if (HandleBombAndRallyMovement())
            {
                UpdateCoverVisualCrouch(false);
                if (_animator != null && _animator.enabled && _agent.isOnNavMesh)
                    _animator.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.12f, Time.deltaTime);
                return;
            }

            if (!_isZombie && HandleTacticalCoverBehavior())
            {
                if (_animator != null && _animator.enabled && _agent.isOnNavMesh)
                    _animator.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.12f, Time.deltaTime);
                return;
            }
            UpdateCoverVisualCrouch(false);

            if (_currentTarget != null)
            {
                if (!_isZombie && Time.time < _underFireUntil && Time.time >= _coverEvaluateCd && Health < maxHealth * 0.85f)
                    TrySeekCoverFrom(_currentTarget.position, false);
                Vector3 toTarget = _currentTarget.position - transform.position;
                float dist = toTarget.magnitude;
                Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
                if (flatDir.sqrMagnitude > 0.01f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(flatDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 9f);
                }

                if (dist <= engageRange)
                {
                    if (_isZombie)
                    {
                        if (_agent.isOnNavMesh) _agent.SetDestination(_currentTarget.position);
                        if (Time.time >= _nextFireTime) ZombieMeleeAttack(_currentTarget);
                    }
                    else
                    {
                        _strafeTimer -= Time.deltaTime;
                        if (_strafeTimer <= 0f)
                        {
                            _strafeDir = UnityEngine.Random.value > 0.5f ? 1f : -1f;
                            _strafeTimer = UnityEngine.Random.Range(1.0f, 2.0f);
                            if (_agent.isOnNavMesh)
                            {
                                Vector3 strafeTarget = transform.position + transform.right * (_strafeDir * 2.6f);
                                if (NavMesh.SamplePosition(strafeTarget, out NavMeshHit nh, 2.5f, NavMesh.AllAreas))
                                    _agent.SetDestination(nh.position);
                            }
                        }

                        if (Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil)
                            FireBurst(_currentTarget);
                    }
                }
                else if (_agent.isOnNavMesh)
                {
                    _agent.SetDestination(_currentTarget.position);
                }
            }
            else if (_agent.isOnNavMesh)
            {
                // Keep bots actively patrolling & advancing across ALL modes (never freeze waiting for player!)
                if ((!_agent.pathPending && (!_agent.hasPath || _agent.remainingDistance < 1.8f)))
                    MoveToNextWaypoint();
            }

            if (_animator != null && _animator.enabled && _agent.isOnNavMesh)
                _animator.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.12f, Time.deltaTime);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled && _agent.isOnNavMesh)
                _activeZombieAnim.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.10f, Time.deltaTime);
        }

        public void ReceiveAllySupportCall(Vector3 rallyPos, int allySlotIndex)
        {
            if (IsDead || _isZombie || HoldInStandby) return;
            float angle = (allySlotIndex * 110f + 25f) * Mathf.Deg2Rad;
            float radius = 2.9f + (allySlotIndex % 3) * 0.9f;
            Vector3 desired = rallyPos + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            if (NavMesh.SamplePosition(desired, out NavMeshHit hit, 6f, NavMesh.AllAreas))
                _rallyDestination = hit.position;
            else if (NavMesh.SamplePosition(rallyPos, out NavMeshHit fb, 6f, NavMesh.AllAreas))
                _rallyDestination = fb.position;
            else
                _rallyDestination = rallyPos;

            _rallyUntil = Time.time + 12f;
        }

        private bool HandleBombAndRallyMovement()
        {
            if (_isZombie || _agent == null || !_agent.isOnNavMesh) return false;

            // 1. Bomb Defusal Priority AI (Planting / Defusing / Center Defense)
            if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.BombDefusal && BombObjectiveController.Instance != null)
            {
                BombObjectiveController bomb = BombObjectiveController.Instance;
                // CS-style: If C4 is dropped, Hostile bots actively rush to pick it up!
                if (bomb.IsBombDropped && bomb.State == BombSiteState.Idle && team == TeamSide.Hostile)
                {
                    _agent.speed = _baseSpeed * 1.18f;
                    if (NavMesh.SamplePosition(bomb.DroppedBombPosition, out NavMeshHit dh, 4f, NavMesh.AllAreas))
                        _agent.SetDestination(dh.position);
                    else
                        _agent.SetDestination(bomb.DroppedBombPosition);
                    if (_currentTarget != null && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil && Vector3.Distance(transform.position, _currentTarget.position) <= engageRange)
                        FireBurst(_currentTarget);
                    return true;
                }
                bool defuser = bomb.IsBotAssignedDefuser(this);
                bool carrier = bomb.IsPlayerAssignedObjectiveCarrier(this);
                if (defuser || carrier)
                {
                    Vector3 site = bomb.SitePosition;
                    float distSite = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(site.x, 0f, site.z));
                    if (distSite <= 3.1f)
                    {
                        _agent.ResetPath();
                        _agent.isStopped = true;
                        Vector3 look = site - transform.position;
                        look.y = 0f;
                        if (look.sqrMagnitude > 0.05f)
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 8f);

                        // Report bomb plant or defuse channel to BombObjectiveController!
                        bomb.ReportBotChanneling(this, isDefuse: defuser);
                        // Defending self only if enemy is right in melee range (< 6.5m)
                        if (_currentTarget != null && Vector3.Distance(transform.position, _currentTarget.position) < 6.5f && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil)
                            FireBurst(_currentTarget);
                        return true;
                    }

                    _agent.speed = _baseSpeed * (defuser ? 1.18f : 1.08f);
                    if (NavMesh.SamplePosition(site, out NavMeshHit nh, 4f, NavMesh.AllAreas))
                        _agent.SetDestination(nh.position);
                    else
                        _agent.SetDestination(site);

                    if (_currentTarget != null && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil && Vector3.Distance(transform.position, _currentTarget.position) <= engageRange)
                        FireBurst(_currentTarget);
                    return true;
                }
            }

            // 2. Allied Support Rally Call ("Follow / Help Me" button)
            if (Time.time < _rallyUntil)
            {
                float distToRally = Vector3.Distance(transform.position, _rallyDestination);
                if (distToRally > 3.0f)
                {
                    _agent.speed = _baseSpeed * 1.18f;
                    _agent.SetDestination(_rallyDestination);
                    if (_currentTarget != null && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil && Vector3.Distance(transform.position, _currentTarget.position) <= engageRange)
                    {
                        Vector3 flatDir = _currentTarget.position - transform.position;
                        flatDir.y = 0f;
                        if (flatDir.sqrMagnitude > 0.01f)
                            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatDir), Time.deltaTime * 8f);
                        FireBurst(_currentTarget);
                    }
                    return true;
                }
            }
            return false;
        }

        private void UpdateCoverVisualCrouch(bool crouched)
        {
            _visualCrouchBlend = Mathf.MoveTowards(_visualCrouchBlend, crouched ? 1f : 0f, Time.deltaTime * 5.5f);
            if (visualRoot == null || _isZombie) return;
            if (!_hasOrigVisualY)
            {
                _origVisualY = visualRoot.transform.localPosition.y;
                _hasOrigVisualY = true;
            }
            Vector3 lp = visualRoot.transform.localPosition;
            lp.y = _origVisualY - 0.36f * _visualCrouchBlend;
            visualRoot.transform.localPosition = lp;
        }

        private bool HandleTacticalCoverBehavior()
        {
            if (Time.time >= _takingCoverUntil || _agent == null || !_agent.isOnNavMesh)
                return false;

            float dCover = Vector3.Distance(transform.position, _coverSpot);
            float coverTimeLeft = _takingCoverUntil - Time.time;
            bool arrived = dCover <= 1.25f;

            if (!arrived)
            {
                UpdateCoverVisualCrouch(false);
                _agent.speed = _baseSpeed * 1.18f;
                _agent.SetDestination(_coverSpot);
                // Return suppressive fire while bounding into cover if enemy is close
                if (_currentTarget != null && Vector3.Distance(transform.position, _currentTarget.position) < 12f
                    && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil)
                {
                    Vector3 flat = _currentTarget.position - transform.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.01f)
                        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat), Time.deltaTime * 8f);
                    FireBurst(_currentTarget);
                }
                return true;
            }

            // At cover: crouch down briefly, then peek out in final 0.65s or counter-fire if flanked close
            bool closeFlank = _currentTarget != null && Vector3.Distance(transform.position, _currentTarget.position) < 7.5f;
            bool peekWindow = coverTimeLeft < 0.65f || closeFlank;
            UpdateCoverVisualCrouch(!peekWindow);
            if (_agent.hasPath) _agent.ResetPath();

            Vector3 facePoint = _currentTarget != null ? _currentTarget.position : _lastThreatPos;
            Vector3 lookFlat = facePoint - transform.position;
            lookFlat.y = 0f;
            if (lookFlat.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookFlat), Time.deltaTime * 9f);

            if (peekWindow && _currentTarget != null && Time.time >= _nextFireTime && Time.time >= _reactionWaitUntil)
                FireBurst(_currentTarget);

            return true;
        }

        public bool TrySeekCoverFrom(Vector3 threatPos, bool forceImmediate)
        {
            if (_isZombie || IsDead || HoldInStandby || _agent == null || !_agent.isOnNavMesh)
                return false;
            if (!forceImmediate && Time.time < _coverEvaluateCd)
                return false;

            _coverEvaluateCd = Time.time + 2.0f;
            _lastThreatPos = threatPos;
            Vector3 away = transform.position - threatPos;
            away.y = 0f;
            if (away.sqrMagnitude < 0.04f) away = -transform.forward;
            away.Normalize();

            if (_coverPath == null) _coverPath = new NavMeshPath();
            int mask = sightMask & ~(1 << 2);
            Vector3 bestSpot = Vector3.zero;
            float bestScore = float.MinValue;
            Vector3 threatEye = threatPos + Vector3.up * 1.25f;

            for (int i = 0; i < 10; i++)
            {
                float angleDeg = (i % 2 == 0 ? 1f : -1f) * (25f + (i / 2) * 32f);
                float radius = (i < 6) ? 5.0f : 8.5f;
                Vector3 dir = Quaternion.Euler(0f, angleDeg, 0f) * away;
                Vector3 probe = transform.position + dir * radius;

                if (!NavMesh.SamplePosition(probe, out NavMeshHit nh, 3.2f, NavMesh.AllAreas))
                    continue;
                if (Vector3.Distance(nh.position, transform.position) < 1.6f)
                    continue;

                // Must physically block line-of-sight to attacker (wall, doorframe, pillar, furniture, Jeep!)
                Vector3 coverCrouchEye = nh.position + Vector3.up * 0.95f;
                if (!Physics.Linecast(coverCrouchEye, threatEye, out RaycastHit hit, mask, QueryTriggerInteraction.Ignore))
                    continue;
                if (hit.collider.GetComponent<Hitbox>() != null || hit.transform.IsChildOf(transform))
                    continue;

                if (!NavMesh.CalculatePath(transform.position, nh.position, NavMesh.AllAreas, _coverPath)
                    || _coverPath.status != NavMeshPathStatus.PathComplete)
                    continue;

                float dMove = Vector3.Distance(transform.position, nh.position);
                float dThreat = Vector3.Distance(nh.position, threatPos);
                float score = dThreat * 0.35f - dMove * 0.9f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestSpot = nh.position;
                }
            }

            if (bestScore > float.MinValue)
            {
                _coverSpot = bestSpot;
                _takingCoverUntil = Time.time + UnityEngine.Random.Range(1.8f, 2.7f);
                return true;
            }
            return false;
        }

        private void MoveToNextWaypoint()
        {
            if (GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.BombDefusal && BombObjectiveController.Instance != null && _agent.isOnNavMesh)
            {
                Vector3 center = BombObjectiveController.Instance.SitePosition;
                Vector2 ring = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(4.5f, 12.5f);
                Vector3 tacticalPos = center + new Vector3(ring.x, 0f, ring.y);
                if (NavMesh.SamplePosition(tacticalPos, out NavMeshHit nh, 6f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(nh.position);
                    return;
                }
            }
            // 1. Dynamically fall back to scene "Waypoints" if serialized patrolWaypoints was cleared/null!
            if ((patrolWaypoints == null || patrolWaypoints.Length == 0) && !_isZombie)
            {
                GameObject wpRoot = GameObject.Find("Waypoints");
                if (wpRoot != null && wpRoot.transform.childCount > 0)
                {
                    patrolWaypoints = new Transform[wpRoot.transform.childCount];
                    for (int i = 0; i < wpRoot.transform.childCount; i++)
                        patrolWaypoints[i] = wpRoot.transform.GetChild(i);
                    _waypointIndex = UnityEngine.Random.Range(0, patrolWaypoints.Length);
                }
            }
            // 2. Active Hunter AI in TeamDeathmatch: advance toward a living enemy so fights happen actively (no freezing!)
            if (!_isZombie && _agent.isOnNavMesh && (GameLoop.Instance == null || GameLoop.Instance.SelectedMode == GameModeType.TeamDeathmatch) && UnityEngine.Random.value < 0.72f)
            {
                Vector3 targetPos = Vector3.zero;
                float bestD = float.MaxValue;
                bool found = false;
                if (GameLoop.Instance?.Player != null && !GameLoop.Instance.Player.IsDead && !AreAllied(team, GameLoop.Instance.Player.Team))
                {
                    targetPos = GameLoop.Instance.Player.transform.position;
                    bestD = Vector3.Distance(transform.position, targetPos);
                    found = true;
                }
                for (int i = 0; i < ActiveBots.Count; i++)
                {
                    SoldierBot other = ActiveBots[i];
                    if (other == null || other == this || other.IsDead || other.HoldInStandby || AreAllied(team, other.team)) continue;
                    float d = Vector3.Distance(transform.position, other.transform.position);
                    if (d < bestD) { bestD = d; targetPos = other.transform.position; found = true; }
                }
                if (found)
                {
                    Vector2 jitter = UnityEngine.Random.insideUnitCircle * 5.5f;
                    Vector3 goal = targetPos + new Vector3(jitter.x, 0f, jitter.y);
                    if (NavMesh.SamplePosition(goal, out NavMeshHit eh, 8f, NavMesh.AllAreas))
                    {
                        _agent.SetDestination(eh.position);
                        return;
                    }
                }
            }
            if (patrolWaypoints == null || patrolWaypoints.Length == 0 || !_agent.isOnNavMesh) return;
            for (int tries = 0; tries < patrolWaypoints.Length; tries++)
            {
                Transform wp = patrolWaypoints[_waypointIndex % patrolWaypoints.Length];
                _waypointIndex = (_waypointIndex + 1) % patrolWaypoints.Length;
                if (wp != null && NavMesh.SamplePosition(wp.position, out NavMeshHit wh, 6f, NavMesh.AllAreas))
                {
                    _agent.SetDestination(wh.position);
                    return;
                }
            }
        }

        private Transform FindNearestVisibleEnemy()
        {
            Transform best = null;
            float bestDist = detectRange;
            Vector3 eyePos = transform.position + Vector3.up * 1.50f;

            if (GameLoop.Instance.Player != null && !GameLoop.Instance.Player.IsDead && !AreAllied(team, GameLoop.Instance.Player.Team))
            {
                Transform pTr = GameLoop.Instance.Player.transform;
                float d = Vector3.Distance(transform.position, pTr.position);
                if (d < bestDist && (_isZombie || HasLineOfSight(eyePos, pTr.position + Vector3.up * 1.35f, pTr)))
                {
                    bestDist = d;
                    best = pTr;
                }
            }

            if (NetworkSessionService.IsHostOrServer)
            {
                var avatars = NetworkPlayerAvatar.ActiveAvatars;
                for (int i = 0; i < avatars.Count; i++)
                {
                    NetworkPlayerAvatar av = avatars[i];
                    if (av == null || av.IsOwner || av.NetIsDead.Value || AreAllied(team, (TeamSide)av.NetTeam.Value)) continue;
                    Transform aTr = av.transform;
                    float d = Vector3.Distance(transform.position, aTr.position);
                    if (d < bestDist && (_isZombie || HasLineOfSight(eyePos, aTr.position + Vector3.up * 1.35f, aTr)))
                    {
                        bestDist = d;
                        best = aTr;
                    }
                }
            }

            for (int i = 0; i < AllBots.Count; i++)
            {
                SoldierBot other = AllBots[i];
                if (other == null || other == this || other.IsDead || AreAllied(team, other.team)) continue;
                float d = Vector3.Distance(transform.position, other.transform.position);
                if (d < bestDist && (_isZombie || HasLineOfSight(eyePos, other.transform.position + Vector3.up * 1.35f, other.transform)))
                {
                    bestDist = d;
                    best = other.transform;
                }
            }
            return best;
        }

        private void ZombieMeleeAttack(Transform target)
        {
            _nextFireTime = Time.time + fireInterval;
            AudioManager.Instance?.PlayZombieAttack(transform.position, _isBossZombie);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                _activeZombieAnim.SetTrigger(AttackParam);
            Vector3 dir = (target.position - transform.position).normalized;

            PlayerFPSController player = target.GetComponent<PlayerFPSController>();
            if (player != null)
            {
                if (_isExplosiveZombie)
                {
                    Die("BOOMER BLAST", TeamSide.Zombie, false, dir, false, "BOOMER");
                    return;
                }
                player.TakeDamage(botDamage, false, botName, team, player.transform.position + Vector3.up, transform.position);
                if (_isHorrorTitan) player.ApplyExplosionShake(0.45f);
                VfxPool.Instance?.SpawnImpact(player.transform.position + Vector3.up * 1.2f, -dir, true);
                return;
            }

            NetworkPlayerAvatar netAvatar = target.GetComponent<NetworkPlayerAvatar>();
            if (netAvatar != null && NetworkSessionService.IsHostOrServer)
            {
                netAvatar.ApplyExternalDamageOnServer(botDamage, botName, team, netAvatar.transform.position + Vector3.up * 1.2f, -dir, transform.position, _isZombie ? "CLAWS" : "RIFLE");
                VfxPool.Instance?.SpawnImpact(netAvatar.transform.position + Vector3.up * 1.2f, -dir, true);
                return;
            }

            SoldierBot otherBot = target.GetComponent<SoldierBot>();
            if (otherBot != null)
            {
                otherBot.TakeDamage(botDamage, false, botName, team, otherBot.transform.position + Vector3.up, -dir, dir, false);
                VfxPool.Instance?.SpawnImpact(otherBot.transform.position + Vector3.up * 1.2f, -dir, true);
            }
        }

        public void SetStandby(bool standby)
        {
            HoldInStandby = standby;
            if (_hitboxColliders != null)
            {
                for (int i = 0; i < _hitboxColliders.Length; i++)
                    if (_hitboxColliders[i] != null) _hitboxColliders[i].enabled = !standby && !IsDead;
            }
            if (_healthBar != null)
                _healthBar.SetHealthRatio((float)Health / Mathf.Max(1, maxHealth), !standby && !IsDead && Health > 0);
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to, Transform targetRoot)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.6f) return true;
            Vector3 rayDir = dir / len;
            int mask = sightMask & ~(1 << 2);
            RaycastHit[] hits = Physics.RaycastAll(from + rayDir * 0.10f, rayDir, len - 0.10f, mask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                Transform ht = hits[i].transform;
                if (ht.IsChildOf(transform)) continue;
                return ht == targetRoot || ht.IsChildOf(targetRoot);
            }
            return true;
        }

        private void FireBurst(Transform target)
        {
            _nextFireTime = Time.time + (IsTutorialGuard ? 2.65f : fireInterval + UnityEngine.Random.Range(0.05f, 0.22f));

            Vector3 chest = transform.position + Vector3.up * 1.32f;
            Vector3 origin = muzzlePoint != null ? muzzlePoint.position : (transform.position + Vector3.up * 1.40f + transform.forward * 0.7f);
            int wallMask = sightMask & ~(1 << 2);
            if (Physics.Linecast(chest, origin, out RaycastHit muzzleBlock, wallMask, QueryTriggerInteraction.Ignore)
                && !muzzleBlock.transform.IsChildOf(transform)
                && muzzleBlock.collider.GetComponent<Hitbox>() == null)
            {
                origin = Vector3.Lerp(chest, muzzleBlock.point, 0.65f);
            }
            Vector3 aimPoint = target.position + Vector3.up * 1.25f;
            Vector3 dir = (aimPoint - origin).normalized;
            float useSpread = IsTutorialGuard ? 0.28f : aimSpread;
            Vector2 spread = UnityEngine.Random.insideUnitCircle * useSpread;
            dir = (dir + transform.right * spread.x + Vector3.up * spread.y).normalized;

            Vector3 endPos = origin + dir * 45f;
            AudioManager.Instance?.PlayWeaponFire(WeaponKind.Rifle, origin, false);
            VfxPool.Instance?.SpawnMuzzleBurst(origin, dir);
            _weaponIk?.RecordShotRecoil();

            int mask = sightMask & ~(1 << 2);
            RaycastHit[] hits = Physics.RaycastAll(origin, dir, 45f, mask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.transform.IsChildOf(transform)) continue;

                endPos = hit.point;
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null)
                {
                    if ((hb.ownerBot != null && AreAllied(team, hb.ownerBot.team)) ||
                        (hb.ownerPlayer != null && AreAllied(team, hb.ownerPlayer.Team)) ||
                        (hb.ownerAvatar != null && (hb.ownerAvatar.NetIsDead.Value || AreAllied(team, (TeamSide)hb.ownerAvatar.NetTeam.Value))))
                        continue;

                    int dmgOut = IsTutorialGuard ? 4 : botDamage;
                    hb.ApplyHit(dmgOut, IsTutorialGuard ? 1.0f : 1.5f, botName, team, hit.point, hit.normal, dir, false, null, transform.position);
                    VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, true);
                }
                else
                {
                    VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, false);
                }
                break;
            }

            VfxPool.Instance?.SpawnTracer(origin, endPos, false);
        }

        public void ApplyRemoteSnapshot(Vector3 pos, float yaw, int hp, int maxHp, bool dead, bool zombie, bool boss, bool titan, bool active, bool hostileTeam)
        {
            if (gameObject.activeSelf != active) gameObject.SetActive(active);
            if (!active) return;

            if (!_appliedRemoteRole || _isZombie != zombie || _isBossZombie != boss || _isHorrorTitan != titan || (!zombie && (Team == TeamSide.Hostile) != hostileTeam))
            {
                _appliedRemoteRole = true;
                ApplyMatchRole(zombie ? TeamSide.Zombie : (hostileTeam ? TeamSide.Hostile : TeamSide.Swat), zombie, 1, boss, titan);
                _healthBar?.Initialize(team);
                if (_agent != null && _agent.enabled) _agent.enabled = false;
            }

            if (!_hasRemoteSnapshot)
            {
                transform.position = pos;
                transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                _hasRemoteSnapshot = true;
            }
            _remoteTargetPos = pos;
            _remoteTargetYaw = yaw;
            maxHealth = Mathf.Max(1, maxHp);
            Health = hp;
            _healthBar?.SetHealthRatio((float)Health / maxHealth, Health > 0 && !dead);

            if (dead && !IsDead)
            {
                IsDead = true;
                if (_hitboxColliders != null)
                    for (int i = 0; i < _hitboxColliders.Length; i++)
                        if (_hitboxColliders[i] != null) _hitboxColliders[i].enabled = false;
                if (_activeZombieAnim != null && _activeZombieAnim.enabled) _activeZombieAnim.SetBool(DeadParam, true);
                else if (_ragdoll != null) _ragdoll.TriggerRagdoll(transform.forward, false);
            }
            else if (!dead && IsDead)
            {
                IsDead = false;
                if (_activeZombieAnim != null && _activeZombieAnim.enabled) _activeZombieAnim.SetBool(DeadParam, false);
                if (_ragdoll != null) _ragdoll.ResetRagdoll();
                if (_hitboxColliders != null)
                    for (int i = 0; i < _hitboxColliders.Length; i++)
                        if (_hitboxColliders[i] != null) _hitboxColliders[i].enabled = true;
            }
        }

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDirection, bool attackerIsPlayer, string weaponOverride = null, ulong killerClientId = ulong.MaxValue)
        {
            if (NetworkSessionService.IsPureClient) return !IsDead && !AreAllied(attackerTeam, team);
            if (IsDead || AreAllied(attackerTeam, team)) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            Health = Mathf.Max(0, Health - amount);
            _healthBar?.SetHealthRatio((float)Health / maxHealth, Health > 0);

            if (_isHorrorTitan && !_titanEnraged && Health > 0 && Health <= maxHealth * 0.5f)
            {
                _titanEnraged = true;
                fireInterval *= 0.72f;
                botDamage = Mathf.RoundToInt(botDamage * 1.25f);
                if (_agent != null) _agent.speed *= 1.25f;
                GameLoop.Instance?.NotifyPickup("OMEGA TITAN ENRAGED!", Palette.BossCrimson);
                AudioManager.Instance?.PlayZombieAttack(transform.position, true);
            }

            if (Health <= 0)
            {
                Die(attackerName, attackerTeam, headshot, hitDirection, attackerIsPlayer, weaponOverride, killerClientId);
            }
            else if (!_isZombie)
            {
                Vector3 threatPos = hitPoint - hitDirection * 12f;
                if (attackerIsPlayer && GameLoop.Instance != null && GameLoop.Instance.Player != null)
                    threatPos = GameLoop.Instance.Player.transform.position;
                _underFireUntil = Time.time + 3.6f;
                TrySeekCoverFrom(threatPos, Health < maxHealth * 0.78f);
            }
            return true;
        }

        private void Die(string killerName, TeamSide killerTeam, bool headshot, Vector3 hitDirection, bool killerIsPlayer, string weaponOverride = null, ulong killerClientId = ulong.MaxValue)
        {
            IsDead = true;
            _respawnTimer = 4.2f;
            if (_agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
            }
            if (_hitboxColliders != null)
            {
                for (int i = 0; i < _hitboxColliders.Length; i++)
                    if (_hitboxColliders[i] != null) _hitboxColliders[i].enabled = false;
            }

            _healthBar?.SetHealthRatio(0f, false);

            // Play Zombie Death animation when using 3D zombie prefab, or real human death sound + ragdoll soldier collapse!
            if (_isZombie)
                AudioManager.Instance?.PlayZombieDeath(transform.position, _isBossZombie);
            else
                AudioManager.Instance?.PlaySoldierDeath(transform.position);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                _activeZombieAnim.SetBool(DeadParam, true);
            else if (_ragdoll != null)
                _ragdoll.TriggerRagdoll(hitDirection, headshot);

            // Drop C4 Bomb if this fallen bot was the Bomb Defusal carrier (CS-style!)
            if (! _isZombie)
                BombObjectiveController.Instance?.OnCarrierKilled(this, transform.position);

            // Explosive Fat Zombie (BOOMER) detonates on death -> damages player if close & blasts nearby horde!
            if (_isExplosiveZombie)
                TriggerBoomerExplosion(killerName, killerTeam);

            // Drop tactical Ammo or Medkit pack at fallen location
            if (team == TeamSide.Hostile || team == TeamSide.Zombie)
            {
                PickupType dropType = UnityEngine.Random.value > 0.42f ? PickupType.Ammo : PickupType.Medkit;
                PickupItem.SpawnRuntimeDrop(dropType, transform.position);
            }

            string weap = !string.IsNullOrEmpty(weaponOverride)
                ? weaponOverride
                : (killerTeam == TeamSide.Zombie
                    ? "CLAWS"
                    : (killerIsPlayer ? (GameLoop.Instance.Player?.Arsenal?.ActiveWeapon?.displayName ?? "HK416") : "HK416"));
            GameLoop.Instance?.RegisterKill(killerTeam, killerName, botName, weap, headshot, killerIsPlayer, false, killerClientId);
        }

        private void TriggerBoomerExplosion(string killerName, TeamSide killerTeam)
        {
            Vector3 center = transform.position + Vector3.up * 0.9f;
            VfxPool.Instance?.SpawnExplosion(center);
            AudioManager.Instance?.PlayExplosion(center);

            // Proximity bio-blast hurts player if close (encourages shooting Boomer from safe distance!)
            PlayerFPSController p = GameLoop.Instance?.Player;
            if (p != null && !p.IsDead)
            {
                float d = Vector3.Distance(p.transform.position, transform.position);
                const float blastR = 6.5f;
                if (d <= blastR)
                {
                    int dmg = Mathf.RoundToInt(Mathf.Lerp(54f, 18f, d / blastR));
                    p.TakeDamage(dmg, false, "EXPLOSIVE BOOMER", TeamSide.Zombie, p.transform.position + Vector3.up, transform.position);
                    p.ApplyExplosionShake(Mathf.Lerp(0.75f, 0.2f, d / blastR));
                    GameLoop.Instance?.NotifyPickup("BOOMER EXPLOSION! WATCH YOUR DISTANCE!", Palette.BossCrimson);
                }
            }
            // Splash damage also rewards players who blow up Boomers inside a zombie crowd!
            for (int i = 0; i < ActiveBots.Count; i++)
            {
                SoldierBot other = ActiveBots[i];
                if (other == null || other == this || other.IsDead || !other.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(other.transform.position, transform.position);
                if (d <= 6.5f)
                {
                    Vector3 pushDir = (other.transform.position - transform.position).normalized;
                    other.TakeDamage(other._isZombie ? 115 : 42, false, killerName ?? "BOOMER", killerTeam, other.transform.position + Vector3.up, Vector3.up, pushDir, false, "BOOMER BLAST");
                }
            }
        }

        public void Respawn()
        {
            IsDead = false;
            _titanEnraged = false;
            _rallyUntil = 0f;
            _takingCoverUntil = 0f;
            _underFireUntil = 0f;
            _visualCrouchBlend = 0f;
            UpdateCoverVisualCrouch(false);
            if (_isZombie && GameLoop.Instance != null)
            {
                int w = GameLoop.Instance.ZombieWave;
                maxHealth = Mathf.RoundToInt((_isHorrorTitan ? (2600 + (w - 1) * 450) : (_isBossZombie ? (420 + (w - 1) * 140) : (100 + (w - 1) * 25))) * GameLoop.Instance.DifficultyHealthMult);
                if (_agent != null) _agent.speed = ((_isHorrorTitan ? 5.5f : (_isBossZombie ? 4.6f : 5.2f)) + (w - 1) * 0.22f) * GameLoop.Instance.DifficultySpeedMult;
            }
            Health = maxHealth;
            if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                _activeZombieAnim.SetBool(DeadParam, false);
            if (_ragdoll != null)
                _ragdoll.ResetRagdoll();
            if (_hitboxColliders != null)
            {
                for (int i = 0; i < _hitboxColliders.Length; i++)
                    if (_hitboxColliders[i] != null) _hitboxColliders[i].enabled = true;
            }
            _healthBar?.SetHealthRatio(1f, true);

            if (_isZombie && GameLoop.Instance != null && GameLoop.Instance.SelectedMode == GameModeType.ZombieSurvival && !NetworkSessionService.IsOnlineActive)
            {
                if (GameLoop.Instance.GetDynamicZombieRespawn(this, out Vector3 dynPos, out Quaternion dynRot))
                {
                    _spawnPos = dynPos;
                    _spawnRot = dynRot;
                }
            }
            if (_agent.isOnNavMesh)
            {
                _agent.Warp(_spawnPos);
                _agent.isStopped = false;
                MoveToNextWaypoint();
            }
            if (_isZombie) TriggerEmergeFromGround();
            transform.rotation = _spawnRot;
        }

        private void AttachRifleProp(GameObject rifleAsset)
        {
            if (rifleAsset == null) return;
            Transform anchor = new GameObject("BotRifleMount").transform;
            anchor.SetParent(visualRoot != null ? visualRoot.transform : transform);
            anchor.localPosition = new Vector3(0.22f, 1.25f, 0.34f);
            anchor.localRotation = Quaternion.Euler(0f, -90f, 0f);
            anchor.localScale = Vector3.one * 1.45f;
            GameObject r = Instantiate(rifleAsset, anchor);
            r.transform.localPosition = Vector3.zero;
            r.transform.localRotation = Quaternion.identity;
            foreach (Collider c in r.GetComponentsInChildren<Collider>(true))
                Destroy(c);

            GameObject muz = new GameObject("MuzzlePoint");
            muz.transform.SetParent(visualRoot != null ? visualRoot.transform : transform);
            muz.transform.localPosition = new Vector3(0.22f, 1.32f, 0.85f);
            muzzlePoint = muz.transform;

            _botRifleMount = anchor;
            if (_animator != null && _animator.isHuman)
            {
                _weaponIk = _animator.gameObject.GetComponent<SoldierWeaponIK>();
                if (_weaponIk == null) _weaponIk = _animator.gameObject.AddComponent<SoldierWeaponIK>();
                _weaponIk.Initialize(_animator, this, _botRifleMount, muzzlePoint);
            }
        }
    }
}
