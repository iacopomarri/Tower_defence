using System.Collections.Generic;
using UnityEngine;

public class VenomBloom : MonoBehaviour, ITurret {
    [Header("Flower")]
    [SerializeField] private Transform head;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private VenomSpit droplet;
    [SerializeField] private LayerMask enemyMask;

    [Header("Venom")]
    [SerializeField] private TurretUpgrader upgrader;
    [SerializeField, Min(1)] private int poisonSeconds = 3;
    [SerializeField, Min(0.1f)] private float shotInterval = 2f;
    [SerializeField, Min(0.1f)] private float targetingRange = 3.5f;

    private readonly List<Collider2D> hits = new List<Collider2D>();
    private ContactFilter2D filter;
    private Collider2D target;
    private float cooldown;
    private float nextSearch;

    // Reuse a layer-filtered query for the lifetime of the flower.
    private void Awake() {
        filter.SetLayerMask(enemyMask);
        filter.useTriggers = true;
    }

    // Turn the jaws toward a valid target before releasing the loaded drop.
    private void Update() {
        if (Time.deltaTime <= 0f) return;
        cooldown = Mathf.Max(0f, cooldown - Time.deltaTime);
        AnimateBloom();
        if (cooldown > 0f) return;

        Vector2 origin = transform.position;
        if (!target || !target.isActiveAndEnabled ||
            ((Vector2)target.bounds.center - origin).sqrMagnitude > targetingRange * targetingRange) {
            if (Time.time < nextSearch) return;
            nextSearch = Time.time + 0.1f;
            target = FindTarget(origin);
            if (!target) return;
        }

        Vector2 direction = (Vector2)target.bounds.center - origin;
        Quaternion aim = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        head.rotation = Quaternion.RotateTowards(head.rotation, aim, 540f * Time.deltaTime);
        if (Quaternion.Angle(head.rotation, aim) > 1f) return;

        droplet.Launch(target, CurrentStat, poisonSeconds);
        droplet.transform.localScale = Vector3.zero;
        cooldown = shotInterval;
        target = null;
    }

    // Spread venom to fresh enemies first; refresh the nearest if all are poisoned.
    private Collider2D FindTarget(Vector2 origin) {
        Physics2D.OverlapCircle(origin, targetingRange, filter, hits);
        Collider2D best = null;
        float bestDistance = float.PositiveInfinity;
        bool bestPoisoned = false;
        foreach (Collider2D hit in hits) {
            float distance = ((Vector2)hit.bounds.center - origin).sqrMagnitude;
            if (distance > targetingRange * targetingRange) continue;
            EnemyHealth health = hit.GetComponentInParent<EnemyHealth>();
            if (!health) continue;
            bool poisoned = health.TryGetComponent(out PoisonStatus status) && status.enabled;
            if (best && (poisoned != bestPoisoned ? poisoned : distance >= bestDistance)) continue;
            best = hit;
            bestDistance = distance;
            bestPoisoned = poisoned;
        }
        return best;
    }

    // Flex the petals on recoil, regrow the drop and pulse the luminous heart.
    private void AnimateBloom() {
        float charge = 1f - cooldown / shotInterval;
        float breath = Mathf.Sin(Time.time * 3f);
        float recoil = Mathf.Max(0f, 1f - (shotInterval - cooldown) / 0.22f);
        head.localScale = new Vector3(1f - 0.13f * recoil, 1f + 0.09f * recoil + 0.025f * breath, 1f);
        droplet.transform.localScale = Vector3.one * Mathf.SmoothStep(0f, 1f, charge);
        glow.color = new Color(1f, 1f, 1f, 0.4f + 0.25f * charge + 0.15f * breath + 0.4f * recoil);
    }

    public float TargetingRange => targetingRange;
    public int Level => upgrader.Level;
    public int MaxLevel => upgrader.MaxLevel;
    public string StatLabel => upgrader.StatLabel;
    public float CurrentStat => upgrader.CurrentStat;
    public float NextStat => upgrader.NextStat;
    public int NextUpgradeCost => upgrader.NextUpgradeCost;
    public bool CanUpgrade => upgrader.CanUpgrade;

    // Apply the upgraded DPS to subsequent shots.
    public bool TryUpgrade() => upgrader.TryUpgrade(out _);

    // Bind the flower to the shared upgrade panel.
    public void OpenUpgradeUI() => TurretUpgradeUI.main.Open(this);

    // Hide the shared upgrade panel.
    public void CloseUpgradeUI() => TurretUpgradeUI.main.Close();
}
