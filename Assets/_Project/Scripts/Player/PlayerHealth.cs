using UnityEngine;

// tracks the player health and ends the run when it runs out
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] private GameSettings settings;

    // current health points
    public float Health { get; private set; }

    // most health the player can have with the max health upgrade
    public float MaxHealth => settings.playerMaxHealth + RunState.UpgradeLevel(Upgrade.MaxHealth) * settings.maxHealthUpgrade;

    // true while health is at its most so a tonic stays where it is
    public bool IsFull => Health >= MaxHealth;

    // health from 0 to 1 for the health bar
    public float HealthFraction => Health / MaxHealth;

    // real time of the last hit for the red flash
    public float LastHitTime { get; private set; } = float.NegativeInfinity;

    // start at full health
    private void Awake()
    {
        Restore();
    }

    // lose health and end the run at zero unless the unlimited health cheat is on
    public void TakeDamage(float amount)
    {
        LastHitTime = Time.unscaledTime;
        Sfx.Flat(Sfx.Bank.batonHit);
        Sfx.Flat(Sfx.Pick(Sfx.Bank.playerHurt));
        if (Health <= 0f || GameOptions.UnlimitedHealth) return;
        Health = Mathf.Max(0f, Health - amount);
        if (Health <= 0f) GameManager.Instance.GameOver("You died");
    }

    // a tonic gives health back but never past the most
    public void Heal(float amount)
    {
        Health = Mathf.Min(MaxHealth, Health + amount);
    }

    // back to full health after a respawn
    public void Restore()
    {
        Health = MaxHealth;
    }
}