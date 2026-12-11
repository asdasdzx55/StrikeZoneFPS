using System;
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
        public bool IsZombie => _isZombie;
        public bool IsBossZombie => _isBossZombie;
        public Vector3 SpawnPos => _spawnPos;
        public Quaternion SpawnRot => _spawnRot;
        public string BotName => botName;
        public bool IsDead { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth => maxHealth;
        public bool DisableRespawn { get; set; }
        public bool HoldInStandby { get; set; }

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
        private string _originalName;
        private float _baseSpeed = 3.8f;
        private GameObject _zombieWalkerObj;
        private GameObject _zombieBossObj;
        private Animator _activeZombieAnim;
        private Transform _botRifleMount;
        private SoldierWeaponIK _weaponIk;
        private float _nextZombieGroanTime;
        private static readonly int AttackParam = Animator.StringToHash("Attack");
        private static readonly int DeadParam = Animator.StringToHash("Dead");
        private readonly Dictionary<Renderer, Material[]> _origMats = new Dictionary<Renderer, Material[]>();
        private readonly Dictionary<Renderer, Material[]> _zombieMats = new Dictionary<Renderer, Material[]>();

        private static readonly int SpeedParam = Animator.StringToHash("Speed");
        private static readonly List<SoldierBot> AllBots = new List<SoldierBot>();

        public static IReadOnlyList<SoldierBot> ActiveBots => AllBots;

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
        }

        private void OnEnable()
        {
            if (!AllBots.Contains(this)) AllBots.Add(this);
        }

        private void OnDisable()
        {
            AllBots.Remove(this);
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

        public void ApplyMatchRole(TeamSide assignedTeam, bool zombie, int wave, bool isBoss = false)
        {
            team = assignedTeam;
            _isZombie = zombie;
            _isBossZombie = zombie && isBoss;

            bool hasCustomZombieMesh = zombie && EnsureZombieVisual(_isBossZombie);
            if (!zombie)
            {
                if (_zombieWalkerObj != null) _zombieWalkerObj.SetActive(false);
                if (_zombieBossObj != null) _zombieBossObj.SetActive(false);
                _activeZombieAnim = null;
            }
            transform.localScale = _isBossZombie ? Vector3.one * 1.48f : Vector3.one;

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
                if (_isBossZombie)
                {
                    botName = "GIANT BOSS MUTANT";
                    maxHealth = Mathf.RoundToInt((420 + (wave - 1) * 140) * hpMult);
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
            }
            else
            {
                botName = string.IsNullOrEmpty(_originalName) ? "BOT" : _originalName;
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
            _healthBar?.SetHealthRatio(1f, true);
        }

        private bool EnsureZombieVisual(bool boss)
        {
            if (_zombieWalkerObj != null) _zombieWalkerObj.SetActive(false);
            if (_zombieBossObj != null) _zombieBossObj.SetActive(false);
            _activeZombieAnim = null;

            GameObject targetObj = boss ? _zombieBossObj : _zombieWalkerObj;
            if (targetObj == null)
            {
                GameObject prefab = Resources.Load<GameObject>(boss ? "Zombies/ZombieBoss" : "Zombies/ZombieWalker");
                if (prefab == null) return false;
                targetObj = Instantiate(prefab, transform);
                targetObj.transform.localPosition = Vector3.zero;
                targetObj.transform.localRotation = Quaternion.identity;
                foreach (Collider c in targetObj.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                if (boss) _zombieBossObj = targetObj;
                else _zombieWalkerObj = targetObj;
            }

            targetObj.SetActive(true);
            _activeZombieAnim = targetObj.GetComponentInChildren<Animator>(true);
            return true;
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

            if (GameLoop.Instance.State != GameState.Playing || HoldInStandby)
            {
                if (_agent.isOnNavMesh && !_agent.isStopped) _agent.isStopped = true;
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

            if (_currentTarget != null)
            {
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
                if (!_agent.pathPending && _agent.remainingDistance < 1.2f)
                    MoveToNextWaypoint();
            }

            if (_animator != null && _animator.enabled && _agent.isOnNavMesh)
                _animator.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.12f, Time.deltaTime);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled && _agent.isOnNavMesh)
                _activeZombieAnim.SetFloat(SpeedParam, _agent.velocity.magnitude, 0.10f, Time.deltaTime);
        }

        private void MoveToNextWaypoint()
        {
            if (patrolWaypoints == null || patrolWaypoints.Length == 0 || !_agent.isOnNavMesh) return;
            Transform wp = patrolWaypoints[_waypointIndex % patrolWaypoints.Length];
            _waypointIndex = (_waypointIndex + 1) % patrolWaypoints.Length;
            if (wp != null) _agent.SetDestination(wp.position);
        }

        private Transform FindNearestVisibleEnemy()
        {
            Transform best = null;
            float bestDist = detectRange;
            Vector3 eyePos = transform.position + Vector3.up * 1.50f;

            if (GameLoop.Instance.Player != null && !GameLoop.Instance.Player.IsDead && GameLoop.Instance.Player.Team != team)
            {
                Transform pTr = GameLoop.Instance.Player.transform;
                float d = Vector3.Distance(transform.position, pTr.position);
                if (d < bestDist && (_isZombie || HasLineOfSight(eyePos, pTr.position + Vector3.up * 1.35f, pTr)))
                {
                    bestDist = d;
                    best = pTr;
                }
            }

            for (int i = 0; i < AllBots.Count; i++)
            {
                SoldierBot other = AllBots[i];
                if (other == null || other == this || other.IsDead || other.team == team) continue;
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
                player.TakeDamage(botDamage, false, botName, team, player.transform.position + Vector3.up);
                VfxPool.Instance?.SpawnImpact(player.transform.position + Vector3.up * 1.2f, -dir, true);
                return;
            }

            SoldierBot otherBot = target.GetComponent<SoldierBot>();
            if (otherBot != null)
            {
                otherBot.TakeDamage(botDamage, false, botName, team, otherBot.transform.position + Vector3.up, -dir, dir, false);
                VfxPool.Instance?.SpawnImpact(otherBot.transform.position + Vector3.up * 1.2f, -dir, true);
            }
        }

        private bool HasLineOfSight(Vector3 from, Vector3 to, Transform targetRoot)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            if (len < 0.6f) return true;
            Vector3 rayDir = dir / len;
            RaycastHit[] hits = Physics.RaycastAll(from + rayDir * 0.45f, rayDir, len - 0.45f, sightMask, QueryTriggerInteraction.Ignore);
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
            _nextFireTime = Time.time + fireInterval + UnityEngine.Random.Range(0.05f, 0.22f);

            Vector3 origin = muzzlePoint != null ? muzzlePoint.position : (transform.position + Vector3.up * 1.40f + transform.forward * 0.7f);
            Vector3 aimPoint = target.position + Vector3.up * 1.25f;
            Vector3 dir = (aimPoint - origin).normalized;
            Vector2 spread = UnityEngine.Random.insideUnitCircle * aimSpread;
            dir = (dir + transform.right * spread.x + Vector3.up * spread.y).normalized;

            Vector3 endPos = origin + dir * 45f;
            AudioManager.Instance?.PlayWeaponFire(WeaponKind.Rifle, origin, false);
            VfxPool.Instance?.SpawnMuzzleBurst(origin, dir);
            _weaponIk?.RecordShotRecoil();

            RaycastHit[] hits = Physics.RaycastAll(origin, dir, 45f, sightMask, QueryTriggerInteraction.Ignore);
            Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.transform.IsChildOf(transform)) continue;

                endPos = hit.point;
                Hitbox hb = hit.collider.GetComponent<Hitbox>();
                if (hb != null)
                {
                    if ((hb.ownerBot != null && hb.ownerBot.team == team) || (hb.ownerPlayer != null && hb.ownerPlayer.Team == team))
                        continue;

                    hb.ApplyHit(botDamage, 1.5f, botName, team, hit.point, hit.normal, dir, false);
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

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDirection, bool attackerIsPlayer, string weaponOverride = null)
        {
            if (IsDead || attackerTeam == team) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            Health = Mathf.Max(0, Health - amount);
            _healthBar?.SetHealthRatio((float)Health / maxHealth, Health > 0);

            if (Health <= 0)
            {
                Die(attackerName, attackerTeam, headshot, hitDirection, attackerIsPlayer, weaponOverride);
            }
            return true;
        }

        private void Die(string killerName, TeamSide killerTeam, bool headshot, Vector3 hitDirection, bool killerIsPlayer, string weaponOverride = null)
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

            // Play Zombie Death animation when using 3D zombie prefab, or ragdoll soldier collapse!
            if (_isZombie)
                AudioManager.Instance?.PlayZombieDeath(transform.position, _isBossZombie);
            if (_activeZombieAnim != null && _activeZombieAnim.enabled)
                _activeZombieAnim.SetBool(DeadParam, true);
            else if (_ragdoll != null)
                _ragdoll.TriggerRagdoll(hitDirection, headshot);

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
            GameLoop.Instance?.RegisterKill(killerTeam, killerName, botName, weap, headshot, killerIsPlayer, false);
        }

        public void Respawn()
        {
            IsDead = false;
            if (_isZombie && GameLoop.Instance != null)
            {
                int w = GameLoop.Instance.ZombieWave;
                maxHealth = Mathf.RoundToInt((_isBossZombie ? (420 + (w - 1) * 140) : (100 + (w - 1) * 25)) * GameLoop.Instance.DifficultyHealthMult);
                if (_agent != null) _agent.speed = ((_isBossZombie ? 4.6f : 5.2f) + (w - 1) * 0.22f) * GameLoop.Instance.DifficultySpeedMult;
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

            if (_agent.isOnNavMesh)
            {
                _agent.Warp(_spawnPos);
                _agent.isStopped = false;
                MoveToNextWaypoint();
            }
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
