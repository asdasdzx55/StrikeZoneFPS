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
        public string BotName => botName;
        public bool IsDead { get; private set; }
        public int Health { get; private set; }
        public int MaxHealth => maxHealth;

        private NavMeshAgent _agent;
        private Animator _animator;
        private RagdollHelper _ragdoll;
        private BotHealthBar _healthBar;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private int _waypointIndex;
        private float _nextFireTime;
        private float _strafeTimer;
        private float _strafeDir = 1f;
        private float _respawnTimer;
        private Transform _currentTarget;
        private Collider[] _hitboxColliders;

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
            _animator = GetComponentInChildren<Animator>(true);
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

            if (GameLoop.Instance.State != GameState.Playing)
            {
                if (_agent.isOnNavMesh && !_agent.isStopped) _agent.isStopped = true;
                return;
            }

            if (IsDead)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    Respawn();
                return;
            }

            if (_agent.isOnNavMesh && _agent.isStopped)
                _agent.isStopped = false;

            _currentTarget = FindNearestVisibleEnemy();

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

                    if (Time.time >= _nextFireTime)
                        FireBurst(_currentTarget);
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
                _animator.SetFloat(SpeedParam, _agent.velocity.magnitude);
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

            if (team == TeamSide.Hostile && GameLoop.Instance.Player != null && !GameLoop.Instance.Player.IsDead)
            {
                Transform pTr = GameLoop.Instance.Player.transform;
                float d = Vector3.Distance(transform.position, pTr.position);
                if (d < bestDist && HasLineOfSight(eyePos, pTr.position + Vector3.up * 1.35f, pTr))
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
                if (d < bestDist && HasLineOfSight(eyePos, other.transform.position + Vector3.up * 1.35f, other.transform))
                {
                    bestDist = d;
                    best = other.transform;
                }
            }
            return best;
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
                    if ((hb.ownerBot != null && hb.ownerBot.team == team) || (hb.ownerPlayer != null && team == TeamSide.Swat))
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

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, Vector3 hitDirection, bool attackerIsPlayer)
        {
            if (IsDead || attackerTeam == team) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            Health = Mathf.Max(0, Health - amount);
            _healthBar?.SetHealthRatio((float)Health / maxHealth, Health > 0);

            if (Health <= 0)
            {
                Die(attackerName, attackerTeam, headshot, hitDirection, attackerIsPlayer);
            }
            return true;
        }

        private void Die(string killerName, TeamSide killerTeam, bool headshot, Vector3 hitDirection, bool killerIsPlayer)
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

            // Real physics ragdoll death collapse instead of vanishing!
            if (_ragdoll != null)
                _ragdoll.TriggerRagdoll(hitDirection, headshot);

            // Drop tactical Ammo or Medkit pack at fallen location
            if (team == TeamSide.Hostile)
            {
                PickupType dropType = UnityEngine.Random.value > 0.35f ? PickupType.Ammo : PickupType.Medkit;
                PickupItem.SpawnRuntimeDrop(dropType, transform.position);
            }

            GameLoop.Instance?.RegisterKill(killerTeam, killerName, botName, killerIsPlayer ? (GameLoop.Instance.Player?.Arsenal?.ActiveWeapon?.displayName ?? "HK416") : "HK416", headshot, killerIsPlayer, false);
        }

        public void Respawn()
        {
            IsDead = false;
            Health = maxHealth;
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
        }
    }
}
