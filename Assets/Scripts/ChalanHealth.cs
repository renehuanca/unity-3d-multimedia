using System;
using UnityEngine;

public class ChalanHealth : MonoBehaviour
{
    public int maxHealth = 100;
    [SerializeField] private int currentHealth;
    public Transform respawnPoint;
    public float respawnDelay = 1.2f;

    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;
    public bool IsDead { get; private set; }

    public event Action<int, int> OnHealthChanged;
    public event Action OnDied;
    public event Action OnRespawned;

    private CharacterController charController;

    private void Awake()
    {
        charController = GetComponent<CharacterController>();
        currentHealth = maxHealth;

        if (respawnPoint == null)
        {
            GameObject sp = new GameObject("AutoSpawnPoint");
            sp.transform.position = transform.position;
            respawnPoint = sp.transform;
        }
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (IsDead || amount <= 0) return;

        currentHealth = Mathf.Clamp(currentHealth - amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0)
        {
            IsDead = true;
            OnDied?.Invoke();
            Invoke(nameof(Respawn), respawnDelay);
        }
    }

    public void Heal(int amount)
    {
        if (IsDead || amount <= 0) return;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0, maxHealth);
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }
    public void Respawn()
    {
        CancelInvoke(nameof(Respawn));
        currentHealth = maxHealth;
        IsDead = false;

        if (respawnPoint != null)
        {
            if (charController != null) charController.enabled = false;
            transform.position = respawnPoint.position;
            if (charController != null) charController.enabled = true;
        }

        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        OnRespawned?.Invoke();
    }
}