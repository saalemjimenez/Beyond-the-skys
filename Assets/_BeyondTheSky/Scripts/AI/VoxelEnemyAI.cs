using System.Collections.Generic;
using UnityEngine;
using BeyondTheSky.Combat;
using BeyondTheSky.Core;
using BeyondTheSky.UI;

namespace BeyondTheSky.AI
{
    public enum EnemyArchetype
    {
        MeadowWolf    = 0, // Lobo de pradera (35 HP, mordida y salto corto)
        HollowSoldier = 1, // Soldado hueco (55 HP, tajo lento, postura rompible con ataque pesado)
        RuinGuardian  = 2, // Guardián de ruina (90 HP, élite)
        BossCentinela = 3, // Jefe I: El Centinela (220 HP, Fase 1 y Fase 2 con grietas de energía)
        Stalker = 5, Hunter = 6, Aberration = 7, Administrator = 8,
        FalseSpecter  = 4  // Espectro falso / Entidad revelada con Visión Fragmentada
    }

    public enum AIState
    {
        Idle,
        Patrol,
        Chase,
        WindupTelegraph,
        Attacking,
        Recovery,
        Staggered,
        ReturnHome,
        Dead
    }

    /// <summary>
    /// Máquina de estados de IA para enemigos básicos, élites y Jefe I (El Centinela) según GDD Secciones 12, 13 y 21.
    /// Incluye telégrafos claros de ataque, sistema de postura (Stagger), fases de jefe y respawn en checkpoints.
    /// </summary>
    public class VoxelEnemyAI : MonoBehaviour, IDamageable
    {
        public static readonly List<VoxelEnemyAI> AllEnemies = new List<VoxelEnemyAI>();

        [Header("Arquetipo y Estadísticas (GDD Sección 12 y 13)")]
        public EnemyArchetype archetype = EnemyArchetype.MeadowWolf;
        public string enemyName = "Lobo de Pradera";
        public float maxHP = 35f;
        public float currentHP = 35f;
        public float maxPosture = 30f;
        public float currentPosture = 30f;

        [Header("Combate y Detección")]
        public float detectionRange = 13f;
        public float attackRange = 2.2f;
        public float leashRange = 24f;
        public float moveSpeed = 3.8f;
        public float attackDamage = 14f;
        public float windupDuration = 0.65f;
        public float recoveryDuration = 0.95f;
        public int xpReward = 25;
        public int ecosReward = 15;

        [Header("Estado Actual")]
        public AIState currentState = AIState.Idle;
        public int bossPhase = 1;

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _patrolTarget;
        private float _stateTimer;
        private bool _hasDealtDamageThisAttack;
        private int _attackPatternIndex;

        private Transform _player;
        private Transform _lockOnPoint;
        private Transform _visualRoot;
        private Renderer[] _renderers;
        private float _hitFlashTimer;
        private Terrain _terrain;
        private World.CampaignArea _area;
        private CampaignBoss _campaignBoss;
        private float _lostSight;
        public bool IsBoss => archetype == EnemyArchetype.BossCentinela || archetype == EnemyArchetype.Aberration || archetype == EnemyArchetype.Administrator;

        // Barra flotante sobre enemigos comunes
        private Transform _healthBarRoot;
        private Transform _healthFillBar;

        public string DisplayName => enemyName;
        public float CurrentHP => currentHP;
        public float MaxHP => maxHP;
        public bool IsAlive => currentState != AIState.Dead && currentHP > 0f;
        public Transform LockOnPoint => _lockOnPoint != null ? _lockOnPoint : transform;

        private void OnEnable()
        {
            if (!AllEnemies.Contains(this))
                AllEnemies.Add(this);
        }

        private void OnDestroy()
        {
            AllEnemies.Remove(this);
        }

        private void Awake()
        {
            _area = GetComponentInParent<World.CampaignArea>();
            _campaignBoss = GetComponent<CampaignBoss>();
            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;
            _patrolTarget = _spawnPosition;
            foreach (var tile in Terrain.activeTerrains)
            {
                Vector3 local = _spawnPosition - tile.transform.position;
                Vector3 size = tile.terrainData.size;
                if (local.x >= 0 && local.z >= 0 && local.x < size.x && local.z < size.z)
                {
                    _terrain = tile;
                    break;
                }
            }
            if (_terrain == null && _area != null)
                _terrain = _area.GetComponentInChildren<Terrain>(true);
        }

        private void Start()
        {
            ConfigureStatsByArchetype();

            var lockChild = transform.Find("LockOnTarget");
            if (lockChild == null)
            {
                var go = new GameObject("LockOnTarget");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, archetype == EnemyArchetype.BossCentinela ? 2.1f : 1.0f, 0f);
                _lockOnPoint = go.transform;
            }
            else
            {
                _lockOnPoint = lockChild;
            }

            _visualRoot = transform.Find("VisualMesh");
            if (_visualRoot == null && transform.childCount > 0)
                _visualRoot = transform.GetChild(0);

            _renderers = GetComponentsInChildren<Renderer>(true);

            if (!IsBoss)
                CreateFloatingHealthBar();
        }

        public void ConfigureStatsByArchetype()
        {
            switch (archetype)
            {
                case EnemyArchetype.Stalker:
                case EnemyArchetype.FalseSpecter:
                    enemyName = archetype == EnemyArchetype.Stalker ? "Acechador fragmentado" : "Espectro falso";
                    maxHP = archetype == EnemyArchetype.Stalker ? 68f : 28f;
                    attackDamage = 17f; moveSpeed = 4.8f; windupDuration = .6f; xpReward = 42;
                    break;
                case EnemyArchetype.Hunter:
                    enemyName = "Cazador del censo"; maxHP = 120f; detectionRange = 18f; leashRange = 38f;
                    moveSpeed = 4.6f; attackDamage = 24f; recoveryDuration = 1.2f; xpReward = 70; break;
                case EnemyArchetype.Aberration:
                case EnemyArchetype.Administrator:
                    bool final = archetype == EnemyArchetype.Administrator;
                    enemyName = final ? "El Administrador" : "La Aberración";
                    maxHP = final ? 420f : 315f; maxPosture = final ? 130f : 105f;
                    attackRange = 3.2f; detectionRange = 19f; leashRange = 28f; moveSpeed = final ? 3.6f : 4.2f;
                    attackDamage = final ? 29f : 25f; windupDuration = .8f; recoveryDuration = 1.15f;
                    xpReward = final ? 350 : 240; ecosReward = final ? 230 : 170; break;
                case EnemyArchetype.MeadowWolf:
                    enemyName = "Lobo de Pradera";
                    maxHP = 35f;
                    maxPosture = 25f;
                    detectionRange = 13.5f;
                    leashRange = 18f;
                    attackRange = 2.3f;
                    moveSpeed = 4.6f;
                    attackDamage = 12f;
                    windupDuration = 0.58f;
                    recoveryDuration = 0.90f;
                    xpReward = 25;
                    ecosReward = 12;
                    break;

                case EnemyArchetype.HollowSoldier:
                    enemyName = "Soldado Hueco";
                    maxHP = 55f;
                    maxPosture = 40f;
                    detectionRange = 12.0f;
                    if (_area == null) leashRange = 17f;
                    attackRange = 2.4f;
                    moveSpeed = 3.1f;
                    attackDamage = 18f;
                    windupDuration = 0.75f;
                    recoveryDuration = 1.05f;
                    xpReward = 40;
                    ecosReward = 22;
                    break;

                case EnemyArchetype.RuinGuardian:
                    enemyName = "Guardián de Ruina";
                    maxHP = 90f;
                    maxPosture = 65f;
                    detectionRange = 13.0f;
                    attackRange = 2.7f;
                    moveSpeed = 2.9f;
                    attackDamage = 24f;
                    windupDuration = 0.80f;
                    recoveryDuration = 1.10f;
                    xpReward = 75;
                    ecosReward = 45;
                    break;

                case EnemyArchetype.BossCentinela:
                    enemyName = "El Centinela — Custodio del Umbral";
                    maxHP = 240f;
                    maxPosture = 100f;
                    detectionRange = 18.0f;
                    attackRange = 3.4f;
                    leashRange = 32.0f;
                    moveSpeed = 3.3f;
                    attackDamage = 26f;
                    windupDuration = 0.85f;
                    recoveryDuration = 1.15f;
                    xpReward = 200;
                    ecosReward = 150;
                    break;
            }

            currentHP = maxHP;
            currentPosture = maxPosture;
        }

        private void CreateFloatingHealthBar()
        {
            var hb = new GameObject("FloatingHealthBar");
            hb.transform.SetParent(transform, false);
            hb.transform.localPosition = new Vector3(0f, archetype == EnemyArchetype.MeadowWolf ? 1.45f : 2.25f, 0f);
            _healthBarRoot = hb.transform;

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");

            var bg = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(bg.GetComponent<Collider>());
            bg.transform.SetParent(_healthBarRoot, false);
            bg.transform.localScale = new Vector3(0.95f, 0.11f, 0.02f);
            var bgMat = new Material(unlit) { color = new Color(0.08f, 0.08f, 0.10f, 1f) };
            bg.GetComponent<MeshRenderer>().sharedMaterial = bgMat;

            var fillHolder = new GameObject("FillPivot");
            fillHolder.transform.SetParent(_healthBarRoot, false);
            fillHolder.transform.localPosition = new Vector3(-0.45f, 0f, -0.01f);
            _healthFillBar = fillHolder.transform;

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(_healthFillBar, false);
            fill.transform.localPosition = new Vector3(0.45f, 0f, 0f);
            fill.transform.localScale = new Vector3(0.90f, 0.08f, 0.02f);
            var fillMat = new Material(unlit) { color = new Color(0.82f, 0.16f, 0.18f, 1f) };
            fill.GetComponent<MeshRenderer>().sharedMaterial = fillMat;

            _healthBarRoot.gameObject.SetActive(false);
        }

        private bool _guardianFollowup;

        private void Update()
        {
            if (currentState == AIState.Dead) return;

            if (_player == null && PlayerStatsAndSaveSystem.Instance != null)
                _player = PlayerStatsAndSaveSystem.Instance.transform;

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer -= Time.deltaTime;
                if (_hitFlashTimer <= 0f)
                    SetTintColor(Color.white);
            }

            // Actualizar barra flotante
            if (_healthBarRoot != null && Camera.main != null)
            {
                bool showBar = currentHP < maxHP && currentHP > 0f;
                if (_healthBarRoot.gameObject.activeSelf != showBar)
                    _healthBarRoot.gameObject.SetActive(showBar);

                if (showBar)
                {
                    _healthBarRoot.rotation = Camera.main.transform.rotation;
                    float ratio = Mathf.Clamp01(currentHP / maxHP);
                    _healthFillBar.localScale = new Vector3(ratio, 1f, 1f);
                }
            }

            if (_player == null || (PlayerStatsAndSaveSystem.Instance != null && PlayerStatsAndSaveSystem.Instance.isDead))
            {
                currentState = AIState.ReturnHome;
            }

            float distToPlayer = _player != null ? Vector3.Distance(transform.position, _player.position) : 999f;
            if (distToPlayer > 150f) return;
            if (archetype == EnemyArchetype.Hunter && _player != null)
            {
                bool hidden = Physics.Linecast(transform.position + Vector3.up, _player.position + Vector3.up,
                    out var cover, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !cover.transform.IsChildOf(_player);
                _lostSight = hidden ? _lostSight + Time.deltaTime : 0f;
                if (hidden && (currentState == AIState.Idle || currentState == AIState.Patrol)) distToPlayer = 999f;
                if (_lostSight > 1.8f && currentState == AIState.Chase) currentState = AIState.ReturnHome;
            }
            float distToSpawn  = Vector3.Distance(transform.position, _spawnPosition);

            // Actualizar HUD de Jefe si El Centinela está en combate
            if (IsBoss && BeyondTheSkyHUD.Instance != null)
            {
                bool inBossFight = distToPlayer <= leashRange && currentState != AIState.Idle && currentState != AIState.Dead;
                BeyondTheSkyHUD.Instance.SetActiveBoss(inBossFight ? this : null);
            }

            _stateTimer += Time.deltaTime;

            switch (currentState)
            {
                case AIState.Idle:
                    AnimateIdle();
                    if (distToPlayer <= detectionRange)
                    {
                        currentState = AIState.Chase;
                        _stateTimer = 0f;
                    }
                    else if (_stateTimer > 2.8f && !IsBoss)
                    {
                        Vector2 rnd = Random.insideUnitCircle * 4.5f;
                        _patrolTarget = _spawnPosition + new Vector3(rnd.x, 0f, rnd.y);
                        currentState = AIState.Patrol;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.Patrol:
                    if (distToPlayer <= detectionRange)
                    {
                        currentState = AIState.Chase;
                        _stateTimer = 0f;
                        break;
                    }
                    MoveTowardsPoint(_patrolTarget, moveSpeed * 0.55f);
                    if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(_patrolTarget.x, _patrolTarget.z)) < 0.6f || _stateTimer > 4.0f)
                    {
                        currentState = AIState.Idle;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.Chase:
                    if (distToSpawn > leashRange)
                    {
                        currentState = AIState.ReturnHome;
                        _stateTimer = 0f;
                        break;
                    }
                    if (distToPlayer <= attackRange)
                    {
                        currentState = AIState.WindupTelegraph;
                        _stateTimer = 0f;
                        _hasDealtDamageThisAttack = false;
                        _guardianFollowup = false;
                        _attackPatternIndex = (_attackPatternIndex + 1) % 3;
                        // Telégrafo visual claro (GDD Sección 22: rojos de peligro para avisar del ataque)
                        SetTintColor(new Color(1.35f, 0.45f, 0.38f, 1f));
                        break;
                    }
                    MoveTowardsPoint(_player.position, moveSpeed * (bossPhase == 2 ? 1.25f : 1.0f));
                    break;

                case AIState.WindupTelegraph:
                    FaceTarget(_player.position, 8f);
                    AnimateWindup();
                    float actualWindup = windupDuration * (bossPhase == 2 ? 0.78f : 1.0f);
                    if (_stateTimer >= actualWindup)
                    {
                        SetTintColor(Color.white);
                        currentState = AIState.Attacking;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.Attacking:
                    ExecuteAttackMotion();
                    if (!_hasDealtDamageThisAttack && _stateTimer >= 0.12f)
                    {
                        _hasDealtDamageThisAttack = true;
                        PerformAttackHitCheck();
                    }
                    if (_stateTimer >= 0.38f)
                    {
                        if (_visualRoot != null)
                        {
                            _visualRoot.localPosition = Vector3.zero;
                            _visualRoot.localRotation = Quaternion.identity;
                        }
                        if (archetype == EnemyArchetype.RuinGuardian && !_guardianFollowup)
                        {
                            _guardianFollowup = true;
                            _hasDealtDamageThisAttack = false;
                            currentState = AIState.WindupTelegraph;
                            SetTintColor(new Color(1.35f, 0.45f, 0.38f));
                        }
                        else
                            currentState = AIState.Recovery;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.Recovery:
                    AnimateIdle();
                    if (_stateTimer >= recoveryDuration)
                    {
                        currentState = AIState.Chase;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.Staggered:
                    // Postura rota por ataque pesado (GDD Sección 5 y 12)
                    if (_visualRoot != null)
                        _visualRoot.localRotation = Quaternion.Euler(-18f, Mathf.Sin(_stateTimer * 25f) * 8f, 0f);

                    if (_stateTimer >= 1.65f)
                    {
                        if (_visualRoot != null) _visualRoot.localRotation = Quaternion.identity;
                        currentPosture = maxPosture;
                        currentState = AIState.Chase;
                        _stateTimer = 0f;
                    }
                    break;

                case AIState.ReturnHome:
                    MoveTowardsPoint(_spawnPosition, moveSpeed * 1.15f);
                    currentHP = Mathf.Min(maxHP, currentHP + maxHP * 0.15f * Time.deltaTime);
                    if (Vector2.Distance(new Vector2(transform.position.x, transform.position.z), new Vector2(_spawnPosition.x, _spawnPosition.z)) < 0.8f)
                    {
                        transform.rotation = _spawnRotation;
                        currentHP = maxHP;
                        currentState = AIState.Idle;
                        _stateTimer = 0f;
                    }
                    break;
            }
        }

        private bool TrySampleGroundY(Vector3 worldPos, out float groundY)
        {
            var hits = Physics.RaycastAll(new Vector3(worldPos.x, worldPos.y + 3.0f, worldPos.z), Vector3.down, 7.5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float bestY = float.NegativeInfinity;
            bool found = false;
            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                if (hit.collider.transform.IsChildOf(transform)) continue;
                if (_player != null && hit.collider.transform.IsChildOf(_player)) continue;
                if (hit.collider.GetComponentInParent<VoxelEnemyAI>() != null) continue;
                if (hit.point.y > bestY)
                {
                    bestY = hit.point.y;
                    found = true;
                }
            }
            if (found)
            {
                groundY = bestY;
                return true;
            }
            if (_terrain != null)
            {
                Vector3 local = worldPos - _terrain.transform.position;
                Vector3 size = _terrain.terrainData.size;
                if (local.x >= 0f && local.z >= 0f && local.x <= size.x && local.z <= size.z)
                {
                    groundY = _terrain.SampleHeight(worldPos) + _terrain.transform.position.y;
                    return true;
                }
            }
            groundY = worldPos.y;
            return false;
        }

        private void MoveTowardsPoint(Vector3 targetPos, float speed)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                dir.Normalize();
                Vector3 moveDir = dir;
                if (Physics.Raycast(transform.position + Vector3.up * 0.85f, moveDir, out var wall, 0.85f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !wall.collider.transform.IsChildOf(transform)
                    && (_player == null || !wall.collider.transform.IsChildOf(_player))
                    && Vector3.Dot(wall.normal, Vector3.up) < 0.55f)
                {
                    Vector3 slide = Vector3.ProjectOnPlane(moveDir, wall.normal);
                    slide.y = 0f;
                    if (slide.sqrMagnitude < 0.01f) return;
                    moveDir = slide.normalized;
                }

                Vector3 next = transform.position + moveDir * (speed * Time.deltaTime);
                if (_area != null)
                {
                    if (!TrySampleGroundY(next, out float nextGroundY)) return;
                    if (Mathf.Abs(nextGroundY - transform.position.y) > 2.2f) return;
                    next.y = nextGroundY;
                }
                transform.position = next;
                if (_area == null) SnapToTerrain();
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 10f * Time.deltaTime);
            }

            // Animación procedural de marcha voxel
            if (_visualRoot != null)
            {
                float bob = Mathf.Abs(Mathf.Sin(Time.time * speed * 2.8f)) * 0.12f;
                float sway = Mathf.Sin(Time.time * speed * 2.8f) * 4.5f;
                _visualRoot.localPosition = new Vector3(0f, bob, 0f);
                _visualRoot.localRotation = Quaternion.Euler(0f, 0f, sway);
            }
        }

        private void FaceTarget(Vector3 targetPos, float rotSpeed)
        {
            Vector3 dir = targetPos - transform.position;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized, Vector3.up), rotSpeed * Time.deltaTime);
            }
        }

        private void AnimateIdle()
        {
            if (_visualRoot != null)
            {
                float breath = Mathf.Sin(Time.time * 2.5f) * 0.03f;
                _visualRoot.localPosition = new Vector3(0f, breath, 0f);
                _visualRoot.localRotation = Quaternion.identity;
            }
        }

        private void AnimateWindup()
        {
            if (_visualRoot != null)
            {
                // Se inclina hacia atrás preparándose para embestir o golpear
                float t = Mathf.Clamp01(_stateTimer / Mathf.Max(0.1f, windupDuration));
                _visualRoot.localPosition = new Vector3(0f, t * 0.12f, -t * 0.22f);
                _visualRoot.localRotation = Quaternion.Euler(-t * 22f, 0f, 0f);
            }
        }

        private void ExecuteAttackMotion()
        {
            // Avance rápido durante el golpe (salto corto en lobos, tajo en soldados, pisotón/barrido en El Centinela)
            float lungeSpeed = archetype == EnemyArchetype.MeadowWolf ? 7.5f : 4.2f;
            transform.position += transform.forward * (lungeSpeed * Time.deltaTime);
            SnapToTerrain();

            if (_visualRoot != null)
            {
                _visualRoot.localPosition = new Vector3(0f, 0.08f, 0.28f);
                _visualRoot.localRotation = Quaternion.Euler(26f, 0f, 0f);
            }
        }

        private void PerformAttackHitCheck()
        {
            if (_player == null || PlayerStatsAndSaveSystem.Instance == null) return;

            float dist = Vector3.Distance(transform.position, _player.position);
            float effectiveRange = attackRange + (archetype == EnemyArchetype.BossCentinela && _attackPatternIndex == 2 ? 1.8f : 0.65f);

            // En Fase 2 de El Centinela, el pisotón deja grietas de energía en el suelo (GDD Sección 13)
            if (archetype == EnemyArchetype.BossCentinela && (bossPhase == 2 || _attackPatternIndex == 2))
            {
                SpawnBossEnergyCrackVFX();
            }

            if (dist <= effectiveRange)
            {
                Vector3 toPlayer = (_player.position - transform.position).normalized;
                bool stomp = archetype == EnemyArchetype.BossCentinela && _attackPatternIndex == 2;
                if (stomp || Vector3.Dot(transform.forward, toPlayer) > 0.15f || dist < 1.6f)
                {
                    float dmg = attackDamage * (bossPhase == 2 ? 1.25f : 1.0f);
                    PlayerStatsAndSaveSystem.Instance.ReceivePlayerDamage(dmg, transform.position);
                }
            }
        }

        private void SpawnBossEnergyCrackVFX()
        {
            var crack = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(crack.GetComponent<Collider>());
            crack.name = "GrietaEnergia_Centinela";
            crack.transform.position = transform.position + transform.forward * 2.2f + Vector3.up * 0.08f;
            crack.transform.rotation = transform.rotation;
            crack.transform.localScale = new Vector3(2.8f, 0.12f, 3.6f);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            if (unlit == null) unlit = Shader.Find("Sprites/Default");
            var mat = new Material(unlit) { color = new Color(0.25f, 0.92f, 1.0f, 1f) };
            crack.GetComponent<MeshRenderer>().sharedMaterial = mat;
            Destroy(mat, 1.8f);
            Destroy(crack, 1.8f);
        }

        public void TakeDamage(float damage, float postureDamage, Vector3 hitPoint, Vector3 knockbackDir, bool isHeavyAttack)
        {
            if (currentState == AIState.Dead || (_campaignBoss != null && !_campaignBoss.AcceptHit())) return;
            if (archetype == EnemyArchetype.FalseSpecter && SoulslikeCombatController.Instance.isFragmentedVisionActive) damage = maxHP;

            // Si está aturdido (postura rota), recibe 35% más de daño
            if (currentState == AIState.Staggered)
                damage *= 1.35f;

            if (archetype == EnemyArchetype.RuinGuardian && !isHeavyAttack &&
                currentState != AIState.Recovery && currentState != AIState.Staggered &&
                Vector3.Dot(transform.forward, -knockbackDir.normalized) > 0.3f)
                damage *= 0.25f;

            currentHP = Mathf.Max(0f, currentHP - damage);
            currentPosture -= postureDamage;

            // Retroceso al recibir impacto
            BeyondTheSkyAudio.Play(isHeavyAttack ? SfxType.HeavyImpact : SfxType.HitEnemy);
            knockbackDir.y = 0f;
            if (knockbackDir.sqrMagnitude > 0.01f)
            {
                float kbDist = IsBoss ? 0.18f : (isHeavyAttack ? 0.65f : 0.35f);
                Vector3 kbNext = transform.position + knockbackDir.normalized * kbDist;
                if (_area == null || TrySampleGroundY(kbNext, out _))
                {
                    transform.position = kbNext;
                    SnapToTerrain();
                }
            }

            SetTintColor(new Color(1.6f, 0.35f, 0.35f, 1f));
            _hitFlashTimer = 0.16f;

            // Transición a Fase 2 de El Centinela al llegar al 50% de vida (GDD Sección 13)
            if (archetype == EnemyArchetype.BossCentinela && bossPhase == 1 && currentHP <= maxHP * 0.5f && currentHP > 0f)
            {
                bossPhase = 2;
                BeyondTheSkyAudio.Play(SfxType.BossAlert);
                DiegeticWindow3D.SpawnInFrontOfPlayer(
                    _player != null ? _player : transform,
                    "ALERTA DEL SISTEMA // JEFE FASE 2",
                    "El Centinela libera energía corrupta del umbral",
                    new Color(1.0f, 0.32f, 0.32f, 0.95f),
                    4.0f);
            }

            if (currentHP <= 0f)
            {
                HandleDeath();
                return;
            }

            if (currentPosture <= 0f)
            {
                currentState = AIState.Staggered;
                _stateTimer = 0f;
                SetTintColor(new Color(1.0f, 0.85f, 0.30f, 1f));
            }
            else if (currentState == AIState.Idle || currentState == AIState.Patrol)
            {
                currentState = AIState.Chase;
                _stateTimer = 0f;
            }
        }

        private void HandleDeath()
        {
            currentState = AIState.Dead;
            if (_healthBarRoot != null)
                _healthBarRoot.gameObject.SetActive(false);

            if (PlayerStatsAndSaveSystem.Instance != null)
            {
                PlayerStatsAndSaveSystem.Instance.GrantXPAndEcos(
                    xpReward,
                    ecosReward,
                    archetype == EnemyArchetype.MeadowWolf);

                if (_campaignBoss != null) _campaignBoss.Defeated(PlayerStatsAndSaveSystem.Instance);
                if (archetype == EnemyArchetype.BossCentinela)
                {
                    PlayerStatsAndSaveSystem.Instance.boss1Defeated = true;
                    PlayerStatsAndSaveSystem.Instance.SaveMilestone();
                    PlayerStatsAndSaveSystem.Instance.currentObjective = "¡El Centinela ha caído! El acceso al Bosque Fragmentado (Área II) se ha desbloqueado.";
                    if (BeyondTheSkyHUD.Instance != null)
                        BeyondTheSkyHUD.Instance.SetActiveBoss(null);

                    DiegeticWindow3D.SpawnInFrontOfPlayer(
                        PlayerStatsAndSaveSystem.Instance.transform,
                        "REGISTRO DE SISTEMA // JEFE I DERROTADO",
                        "EL CENTINELA ELIMINADO (+200 XP)\nRuta hacia el Bosque Fragmentado abierta",
                        new Color(0.98f, 0.82f, 0.28f, 0.95f),
                        7.0f);
                }
            }

            gameObject.SetActive(false);
        }

        public void RespawnEnemy()
        {
            // Los jefes derrotados no reaparecen al descansar en un checkpoint (GDD Sección 5 y 26)
            if (archetype == EnemyArchetype.BossCentinela && PlayerStatsAndSaveSystem.Instance != null && PlayerStatsAndSaveSystem.Instance.boss1Defeated)
                return;

            if (_area != null && (!_area.gameObject.activeInHierarchy || (IsBoss && PlayerStatsAndSaveSystem.Instance != null &&
                (!_area.Open(PlayerStatsAndSaveSystem.Instance.campaign) || _area.Defeated(PlayerStatsAndSaveSystem.Instance.campaign))))) return;
            gameObject.SetActive(true);
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            currentHP = maxHP;
            currentPosture = maxPosture;
            bossPhase = 1;
            currentState = AIState.Idle;
            _stateTimer = 0f;
            SetTintColor(Color.white);
        }

        public static void RespawnAllCommonEnemies()
        {
            foreach (var enemy in AllEnemies)
            {
                if (enemy != null)
                    enemy.RespawnEnemy();
            }
        }

        private void SnapToTerrain()
        {
            if (_area != null)
            {
                if (TrySampleGroundY(transform.position, out float areaY))
                {
                    Vector3 ap = transform.position;
                    ap.y = areaY;
                    transform.position = ap;
                }
                return;
            }
            if (_terrain == null) _terrain = Terrain.activeTerrain;
            if (_terrain != null)
            {
                Vector3 p = transform.position;
                p.y = _terrain.SampleHeight(p) + _terrain.transform.position.y;
                transform.position = p;
            }
        }

        private void SetTintColor(Color tint)
        {
            if (_renderers == null) return;
            var mpb = new MaterialPropertyBlock();
            foreach (var r in _renderers)
            {
                if (r == null || (_healthBarRoot != null && r.transform.IsChildOf(_healthBarRoot))) continue;
                r.GetPropertyBlock(mpb);
                mpb.SetColor("_Tint", tint);
                mpb.SetColor("_BaseColor", tint);
                r.SetPropertyBlock(mpb);
            }
        }
    }
}
