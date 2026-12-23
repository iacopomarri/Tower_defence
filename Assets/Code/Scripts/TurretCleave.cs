using System.Collections.Generic;
using UnityEngine;

public class TurretCleave : MonoBehaviour, ITurret {
    [Header("References")]
    [SerializeField] private Transform head;
    [SerializeField] private SpriteRenderer sweep;
    [SerializeField] private LayerMask enemyMask;
    [SerializeField] private TurretUpgrader upgrader;

    [Header("Attack")]
    [SerializeField, Min(0.1f)] private float targetingRange = 2.75f;
    [SerializeField, Min(1)] private int damage = 1;

    // The sweep sprite spans 120 degrees, centred on its local +X axis.
    private const float HalfArc = 60f;
    private const float SwingDuration = 0.2f;
    private const float TurnSpeed = 540f;

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private readonly HashSet<EnemyHealth> enemies = new HashSet<EnemyHealth>();
    private ContactFilter2D filter;
    private EnemyHealth target;
    private float charge;
    private float swingRemaining;

    // Match the effect's unit radius to the range shown by the build preview.
    private void Awake() {
        filter.SetLayerMask(enemyMask);
        filter.useTriggers = true;
        sweep.transform.localScale = Vector3.one * targetingRange;
        sweep.enabled = false;
    }

    // Track one enemy and hold the impact direction still during the swing.
    private void Update() {
        if (Time.deltaTime <= 0f) return;
        charge = Mathf.Min(1f, charge + Time.deltaTime * CurrentStat);
        if (swingRemaining > 0f) {
            AnimateSwing();
            return;
        }

        Vector2 origin = transform.position;
        if (target == null || ((Vector2)target.transform.position - origin).sqrMagnitude > targetingRange * targetingRange) {
            FindTarget(origin);
            if (target == null) return;
        }

        Vector2 direction = (Vector2)target.transform.position - origin;
        Quaternion aim = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        head.rotation = Quaternion.RotateTowards(head.rotation, aim, TurnSpeed * Time.deltaTime);
        if (charge >= 1f && Quaternion.Angle(head.rotation, aim) < 1f) {
            Cleave(origin, aim);
        }
    }

    // Count each enemy once, even when it has multiple or child colliders.
    private void CollectEnemies(Vector2 origin) {
        Physics2D.OverlapCircle(origin, targetingRange, filter, hits);
        enemies.Clear();
        foreach (Collider2D hit in hits) {
            EnemyHealth enemy = hit.GetComponentInParent<EnemyHealth>();
            if (enemy == null) continue;
            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (offset.sqrMagnitude <= targetingRange * targetingRange) enemies.Add(enemy);
        }
    }

    // Lock onto the nearest enemy until it dies or leaves the range disc.
    private void FindTarget(Vector2 origin) {
        CollectEnemies(origin);
        target = null;
        float nearest = float.PositiveInfinity;
        foreach (EnemyHealth enemy in enemies) {
            float distance = ((Vector2)enemy.transform.position - origin).sqrMagnitude;
            if (distance < nearest) {
                nearest = distance;
                target = enemy;
            }
        }
    }

    // Resolve the whole sector on one frame, including enemies that just entered.
    private void Cleave(Vector2 origin, Quaternion aim) {
        CollectEnemies(origin);
        Vector2 forward = aim * Vector3.right;
        foreach (EnemyHealth enemy in enemies) {
            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (Vector2.Angle(forward, offset) <= HalfArc) enemy.TakeDamage(damage);
        }

        charge = 0f;
        swingRemaining = SwingDuration;
        sweep.transform.rotation = aim;
        sweep.color = Color.white;
        sweep.enabled = true;
        head.rotation = aim * Quaternion.Euler(0f, 0f, -HalfArc);
    }

    // Sweep the blade through the flash, then ease back to the aiming position.
    private void AnimateSwing() {
        swingRemaining = Mathf.Max(0f, swingRemaining - Time.deltaTime);
        float t = 1f - swingRemaining / SwingDuration;
        float angle = t < 0.6f ? Mathf.Lerp(-HalfArc, HalfArc, t / 0.6f)
                               : Mathf.SmoothStep(HalfArc, 0f, (t - 0.6f) / 0.4f);
        head.rotation = sweep.transform.rotation * Quaternion.Euler(0f, 0f, angle);
        sweep.color = new Color(1f, 1f, 1f, 1f - t * t);
        sweep.enabled = swingRemaining > 0f;
    }

    public float TargetingRange => targetingRange;
    public int Level => upgrader.Level;
    public int MaxLevel => upgrader.MaxLevel;
    public string StatLabel => upgrader.StatLabel;
    public float CurrentStat => upgrader.CurrentStat;
    public float NextStat => upgrader.NextStat;
    public int NextUpgradeCost => upgrader.NextUpgradeCost;
    public bool CanUpgrade => upgrader.CanUpgrade;

    // Charge uses the upgraded attack rate on the next frame.
    public bool TryUpgrade() => upgrader.TryUpgrade(out _);

    // Bind this tower to the shared upgrade panel.
    public void OpenUpgradeUI() => TurretUpgradeUI.main.Open(this);

    // Hide the shared upgrade panel.
    public void CloseUpgradeUI() => TurretUpgradeUI.main.Close();
}
