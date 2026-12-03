using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Vida (10 = 5 corazones)")]
    [SerializeField] private int maxHealth = 10;
    [SerializeField] private int currentHealth;

    [Header("Invulnerabilidad tras golpe")]
    [SerializeField] private float invulTime = 0.5f;
    private bool invulnerable;

    [Header("Game Over")]
    [SerializeField] private bool disableOnDeath = true;
    private bool isDead;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    public event Action<int, int> OnHealthChanged;

    private void Awake()
    {
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void Recover()
    {
        StopAllCoroutines();
        invulnerable = false;
        isDead = false;
        currentHealth = maxHealth;
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public bool Heal(int amount)
    {
        if (isDead || amount <= 0 || currentHealth >= maxHealth) return false;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        return true;
    }

    public void TakeDamage(int amount)
    {
        if (invulnerable)
        {
            return;
        }

        if (isDead)
        {
            return;
        }

        currentHealth -= amount;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth > 0)
        {
            StartCoroutine(Invulnerability());
            return;
        }

        isDead = true;
        HandleDeath();
    }

    private System.Collections.IEnumerator Invulnerability()
    {
        invulnerable = true;
        yield return new WaitForSeconds(invulTime);
        invulnerable = false;
    }

    private void HandleDeath()
    {
        // Debug.Log("Jugador muerto - Game Over");

        if (disableOnDeath)
        {
            gameObject.SetActive(false);
        }

        if (GameManager.Instance != null)
        {
            GameManager.Instance.GameOver();
        }
    }
}
