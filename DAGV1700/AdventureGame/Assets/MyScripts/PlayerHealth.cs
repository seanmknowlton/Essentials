using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Owns the player's health.
///  - Health is stored in the same "Health" ScriptableObject the health bar already uses.
///  - Health is reset to full when the level starts, and always kept between 0 and 1.
///  - After getting hurt the player blinks and can't be hurt again for a short time
///    (this stops the pig from draining all your health in a couple of seconds).
///  - When health reaches 0, "On Death" is called (wired to MyGameManager.ShowGameOver).
///
/// Enemies, spikes, falling and the apple call TakeDamage / Heal through their
/// Inspector events, so you can change the amounts there.
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    [Tooltip("The Health asset shared with the health bar (0 = empty, 1 = full).")]
    public SimpleFloatData health;

    [Tooltip("The health bar image on the Canvas.")]
    public SimpleImageBehaviour healthBar;

    [Tooltip("The player's sprite, blinked while invincible.")]
    public SpriteRenderer art;

    [Tooltip("Seconds you can't be hurt after taking a hit.")]
    public float invincibleTime = 1.5f;

    [Tooltip("Seconds you can't be hurt when the level first starts.")]
    public float startGraceTime = 2f;

    [Tooltip("Called once when health reaches zero.")]
    public UnityEvent onDeath;

    [Tooltip("Called each time the player takes damage.")]
    public UnityEvent onHurt;

    private bool isInvincible;
    private bool isDead;

    public bool IsDead => isDead;

    private void Start()
    {
        health.SetValue(1f);
        RefreshBar();
        StartCoroutine(Invincibility(startGraceTime, blink: false));
    }

    /// <summary>Removes health (amount is positive, e.g. 0.1 = 10%).</summary>
    public void TakeDamage(float amount)
    {
        if (isDead || isInvincible) return;

        health.SetValue(Mathf.Clamp01(health.value - amount));
        RefreshBar();
        onHurt.Invoke();

        if (health.value <= 0f)
        {
            isDead = true;
            onDeath.Invoke();
            return;
        }

        StartCoroutine(Invincibility(invincibleTime, blink: true));
    }

    /// <summary>Adds health (amount is positive, e.g. 0.1 = 10%).</summary>
    public void Heal(float amount)
    {
        if (isDead) return;
        health.SetValue(Mathf.Clamp01(health.value + amount));
        RefreshBar();
    }

    private void RefreshBar()
    {
        // Set the bar's fill directly (calling the bar's own update before its
        // Start() has run caused a NullReferenceException).
        if (healthBar == null) return;
        var image = healthBar.GetComponent<Image>();
        if (image != null) image.fillAmount = health.value;
    }

    private IEnumerator Invincibility(float seconds, bool blink)
    {
        isInvincible = true;
        var timer = 0f;
        while (timer < seconds)
        {
            if (blink && art != null) art.enabled = !art.enabled;
            yield return new WaitForSeconds(0.1f);
            timer += 0.1f;
        }
        if (art != null) art.enabled = true;
        isInvincible = false;
    }
}
