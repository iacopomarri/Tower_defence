using UnityEngine;

[DisallowMultipleComponent]
public class PoisonStatus : MonoBehaviour {
    private const double TickInterval = 0.25;

    private EnemyHealth health;
    private SpriteRenderer mark;
    private double nextTick;
    private double expiresAt;
    private float tickDamage;

    // Create one reusable status icon just above the enemy's health bar.
    private void Awake() {
        health = GetComponent<EnemyHealth>();
        mark = new GameObject("Poison Mark").AddComponent<SpriteRenderer>();
        mark.transform.SetParent(transform, false);
        mark.transform.localPosition = new Vector3(0f, 0.95f, 0f);
        mark.sortingOrder = 4;
        enabled = false;
    }

    // Refresh the duration without stacking damage or postponing a pending tick.
    public void Apply(float damagePerSecond, int seconds, Sprite icon) {
        double now = Time.timeAsDouble;
        if (enabled) ProcessTicks(now);
        if (!enabled) nextTick = now + TickInterval;
        tickDamage = damagePerSecond * (float)TickInterval;
        expiresAt = now + seconds;
        mark.sprite = icon;
        mark.enabled = true;
        enabled = true;
    }

    // Pulse the icon in sync with health loss using scaled game time.
    private void Update() {
        double now = Time.timeAsDouble;
        ProcessTicks(now);
        float pulse = Mathf.Clamp01((float)((nextTick - now) / TickInterval));
        mark.transform.localScale = Vector3.one * (1f + 0.22f * pulse * pulse);
    }

    // Catch up across slow frames, including the tick exactly at expiry.
    private void ProcessTicks(double now) {
        while (nextTick <= now && nextTick <= expiresAt) {
            health.TakeDamage(tickDamage);
            nextTick += TickInterval;
        }
        if (now >= expiresAt) {
            mark.enabled = false;
            enabled = false;
        }
    }
}
