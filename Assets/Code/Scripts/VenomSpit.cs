using UnityEngine;

public class VenomSpit : MonoBehaviour {
    [SerializeField, Min(0.1f)] private float speed = 6f;
    [SerializeField] private Sprite poisonIcon;

    private Collider2D target;
    private float damagePerSecond;
    private int duration;

    // The droplet in the flower stays dormant; only its launched copy moves.
    public void Launch(Collider2D victim, float dps, int seconds) {
        VenomSpit shot = Instantiate(this, transform.position, transform.rotation);
        shot.transform.localScale = Vector3.one * 1.35f;
        shot.target = victim;
        shot.damagePerSecond = dps;
        shot.duration = seconds;
        shot.enabled = true;
    }

    // Home in on the target's surface without displacing it or hitting bystanders.
    private void Update() {
        if (!target || !target.isActiveAndEnabled) {
            Destroy(gameObject);
            return;
        }
        if (Time.deltaTime <= 0f) return;

        Vector2 position = transform.position;
        Vector2 offset = target.ClosestPoint(position) - position;
        float step = speed * Time.deltaTime;
        if (offset.sqrMagnitude > step * step) {
            transform.right = offset;
            transform.position = position + offset.normalized * step;
            return;
        }

        EnemyHealth health = target.GetComponentInParent<EnemyHealth>();
        if (health != null) {
            if (!health.TryGetComponent(out PoisonStatus poison)) {
                poison = health.gameObject.AddComponent<PoisonStatus>();
            }
            poison.Apply(damagePerSecond, duration, poisonIcon);
        }
        Destroy(gameObject);
    }
}
