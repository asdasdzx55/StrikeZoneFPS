using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace StrikeZone
{
    /// <summary>
    /// Tactical NavMesh AI combatant for both Hostile (Terrorist) and Allied (SWAT) squads.
    /// Animates via Humanoid BlendTree (Speed -> Idle/Walk/Run), seeks cover/lanes, and burst-fires.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class SoldierBot : MonoBehaviour
    {
        [Header("Identity & Team")]
        [SerializeField] private TeamSide team = TeamSide.Hostile;
        [SerializeField] private string botName = "HOSTILE-01";
        [SerializeField] private int maxHealth = 100;

        [Header("Combat")]
        [SerializeField] private float detectRange = 36f;
        [SerializeField] private float engageRange = 24f;
        [SerializeField] private float fireInterval = 0.24f;
        [SerializeField] private int botDamage = 11;
        [SerializeField] private float aimSpread = 0.085f;
        [SerializeField] private LayerMask sightMask = ~0;

        [Header("Setup")]
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform[] patrolWaypoints;

        public TeamSide Team => team;
        public string BotName => botName;
        public bool IsDead { get; private set; }
        public int Health { get; private set; }

        private NavMeshAgent _agent;
        private Animator _animator;
        private Vector3 _spawnPos;
        private Quaternion _spawnRot;
        private int _waypointIndex;
        private float _nextFireTime;
        private float _strafeTimer;
        private float _strafeDir = 1f;
        private float _respawnTimer;
        private Transform _currentTarget;
        private Collider[] _allColliders;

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
            _allColliders = GetComponentsInChildren<Collider>(true);
            _spawnPos = transform.position;
            _spawnRot = transform.rotation;
            Health = maxHealth;

            // Keep kinematic Rigidbody on root so trigger/physics queries remain valid while NavMeshAgent steers.
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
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
            _waypointIndex = Random.Range(0, patrolWaypoints != null ? Mathf.Max(1, patrolWaypoints.Length) : 1);
            MoveToNextWaypoint();
        }

        private void Update()
        {
            if (GameLoop.Instance == null) return;

            if (GameLoop.Instance.State == GameState.Title)
            {
                if (_animator != null) _animator.SetFloat(SpeedParam, 0f);
                return;
            }

            if (GameLoop.Instance.State != GameState.Playing)
            {
                if (_agent.isOnNavMesh && !_agent.isStopped) _agent.isStopped = true;
                return;
            }

            if (_agent.isOnNavMesh && _agent.isStopped)
                _agent.isStopped = false;

            if (IsDead)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                    Respawn();
                return;
            }

            _currentTarget = FindNearestVisibleEnemy();

            if (_currentTarget != null)
            {
                Vector3 toTarget = _currentTarget.position - transform.position;
                float dist = toTarget.magnitude;
                Vector3 flatDir = new Vector3(toTarget.x, 0f, toTarget.z);
                if (flatDir.sqrMagnitude > 0.01f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(flatDir);
                    transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * 8f);
                }

                // Tactical strafe when in combat range, advance if too far
                if (dist <= engageRange)
                {
                    _strafeTimer -= Time.deltaTime;
                    if (_strafeTimer <= 0f)
                    {
                        _strafeDir = Random.value > 0.5f ? 1f : -1f;
                        _strafeTimer = Random.Range(1.1f, 2.2f);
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

            if (_animator != null && _agent.isOnNavMesh)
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
            Vector3 eyePos = transform.position + Vector3.up * 1.55f;

            // Check player if this bot is Hostile
            if (team == TeamSide.Hostile && GameLoop.Instance.Player != null && !GameLoop.Instance.Player.IsDead)
            {
                Transform pTr = GameLoop.Instance.Player.transform;
                float d = Vector3.Distance(transform.position, pTr.position);
                if (d < bestDist && HasLineOfSight(eyePos, pTr.position + Vector3.up * 1.4f, pTr))
                {
                    bestDist = d;
                    best = pTr;
                }
            }

            // Check opposing bots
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
            if (len < 0.01f) return true;
            if (Physics.Raycast(from, dir / len, out RaycastHit hit, len, sightMask, QueryTriggerInteraction.Ignore))
                return hit.transform == targetRoot || hit.transform.IsChildOf(targetRoot) || hit.transform.IsChildOf(transform);
            return true;
        }

        private void FireBurst(Transform target)
        {
            _nextFireTime = Time.time + fireInterval + Random.Range(0.05f, 0.25f);

            Vector3 origin = muzzlePoint != null ? muzzlePoint.position : (transform.position + Vector3.up * 1.45f + transform.forward * 0.6f);
            Vector3 aimPoint = target.position + Vector3.up * 1.32f;
            Vector3 dir = (aimPoint - origin).normalized;
            Vector2 spread = Random.insideUnitCircle * aimSpread;
            dir = (dir + transform.right * spread.x + Vector3.up * spread.y).normalized;

            Vector3 endPos = origin + dir * 40f;
            AudioManager.Instance?.PlayWeaponFire(WeaponKind.Rifle, origin, false);
            VfxPool.Instance?.SpawnMuzzleBurst(origin, dir);

            if (Physics.Raycast(origin, dir, out RaycastHit hit, 45f, sightMask, QueryTriggerInteraction.Ignore))
            {
                if (!hit.transform.IsChildOf(transform))
                {
                    endPos = hit.point;
                    Hitbox hb = hit.collider.GetComponent<Hitbox>();
                    if (hb != null)
                    {
                        hb.ApplyHit(botDamage, 1.5f, botName, team, hit.point, hit.normal, false);
                        VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, true);
                    }
                    else
                    {
                        VfxPool.Instance?.SpawnImpact(hit.point, hit.normal, false);
                    }
                }
            }

            VfxPool.Instance?.SpawnTracer(origin, endPos, false);
        }

        public bool TakeDamage(int amount, bool headshot, string attackerName, TeamSide attackerTeam, Vector3 hitPoint, Vector3 hitNormal, bool attackerIsPlayer)
        {
            if (IsDead || attackerTeam == team) return false;
            if (GameLoop.Instance == null || GameLoop.Instance.State != GameState.Playing) return false;

            Health = Mathf.Max(0, Health - amount);
            if (Health <= 0)
            {
                Die(attackerName, attackerTeam, headshot, attackerIsPlayer);
            }
            return true;
        }

        private void Die(string killerName, TeamSide killerTeam, bool headshot, bool killerIsPlayer)
        {
            IsDead = true;
            _respawnTimer = 4.0f;
            if (_agent.isOnNavMesh)
            {
                _agent.ResetPath();
                _agent.isStopped = true;
            }
            if (_allColliders != null)
            {
                for (int i = 0; i < _allColliders.Length; i++)
                    _allColliders[i].enabled = false;
            }
            if (visualRoot != null) visualRoot.SetActive(false);

            GameLoop.Instance?.RegisterKill(killerTeam, killerName, botName, killerIsPlayer ? (GameLoop.Instance.Player?.Arsenal?.ActiveWeapon?.displayName ?? "HK416") : "HK416", headshot, killerIsPlayer, false);
        }

        public void Respawn()
        {
            IsDead = false;
            Health = maxHealth;
            if (_allColliders != null)
            {
                for (int i = 0; i < _allColliders.Length; i++)
                    _allColliders[i].enabled = true;
            }
            if (visualRoot != null) visualRoot.SetActive(true);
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
