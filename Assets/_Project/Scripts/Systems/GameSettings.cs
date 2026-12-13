using UnityEngine;

// All tunable values for Clockwork Heist
[CreateAssetMenu(fileName = "GameSettings", menuName = "Clockwork Heist/Game Settings")]
public class GameSettings : ScriptableObject
{
    [Header("Player")]
    public float playerWalkSpeed = 3f; // m/s
    public float playerCrouchSpeed = 2f; // m/s
    public float playerSprintSpeed = 5f; // m/s
    public float playerMaxHealth = 100f;
    public float capsuleRadius = 0.35f; // m
    public float capsuleHeight = 1.8f; // m
    public float crouchCapsuleHeight = 1.1f; // m
    public float lookSensitivity = 0.1f;
    public float airAcceleration = 4f; // m/s^2
    public float jumpHeight = 1f; // m
    public float vaultHeight = 2f; // m highest ledge above the feet the player can climb onto
    public float vaultReach = 0.6f; // m in front of the capsule a ledge can be grabbed
    public float vaultTime = 0.4f; // s one climb takes
    public float leanDistance = 0.5f; // m the camera slides sideways
    public float leanAngle = 10f; // degrees the camera tilts

    [Header("Teleport")]
    public float teleportMaxDistance = 15f; // m
    public float teleportCooldown = 3f; // s
    public float aimTimeScale = 0.1f; // time scale while aiming

    [Header("Thrown gadgets")]
    public float throwSpeed = 14f; // m/s
    public float projectileGravity = 9.81f; // m/s^2
    public float stuckGadgetDespawnSeconds = 300f; // 5 min of not being activated or picked up

    [Header("Ability wheel")]
    public float wheelTimeScale = 0.1f;

    [Header("Enemies")]
    public float visionConeAngle = 60f; // degrees front facing
    public float visionMaxDistance = 15f; // m
    public float visionCloseRange = 2.5f; // m flat distance inside which a guard also sees down to his feet
    public float enemyWalkSpeed = 2f; // m/s
    public float enemyRunSpeed = 5f; // m/s
    public float enemyMaxHealth = 100f;
    public float enemyHitDamage = 20f;
    public float enemyAttackRange = 1.5f; // m
    public float enemyAttackInterval = 1f; // s
    public float enemySwingHitTime = 0.35f; // s from the start of a swing until the baton comes down
    public float confusionTime = 5f; // s
    public float alertShoutRadius = 12f; // m
    public float bodySearchTime = 10f; // s after seeing a body
    public float wakeSearchTime = 5f; // s after waking up

    [Header("Detection (multipliers apply to time-to-detect)")]
    public float detectTimePointBlank = 0.1f; // s right next to the guard
    public float detectTimeClose = 0.5f; // s
    public float detectTimeFar = 1.5f; // s
    public float closeDistance = 5f; // m
    public float pointBlankDistance = 1.5f; // m
    public float darkTimeMultiplier = 2f; // in shadow detection takes 2x longer
    public float crouchTimeMultiplier = 1.5f;
    public float sprintTimeMultiplier = 0.7f;
    public float meterDrainPerSecond = 1f;

    [Header("Noise radii (m)")]
    public float noiseCrouch = 0f;
    public float noiseWalk = 4f;
    public float noiseSprint = 10f;
    public float noiseBodyDrop = 3f;

    [Header("Decoy")]
    public float decoySoundRadius = 12f; // m
    public float decoyConfusionTime = 4f; // s
    public int decoyHits = 3; // baton hits a decoy takes before it blows away

    [Header("Security cameras")]
    public float cameraConeAngle = 60f; // degrees
    public float cameraRange = 12f; // m
    public float cameraAlertRadius = 20f; // m
    public float cameraReportTime = 3f; // s a camera stays red after calling guards and waits before calling them again
    public float cameraTurnSpeed = 90f; // degrees per s a camera turns to follow the player or a body

    [Header("Camera hacking minigame")]
    public float hackMemorizeTime = 3f; // s
    public float hackSolveTime = 12f; // s
    public int hackDifferences = 3;
    public float hackRetryDelay = 10f; // s
    public float hackRange = 10f; // m the player can hack a camera from while aiming at it
    public float hackShiftDistance = 0.8f; // m a moved prop slides sideways
    public float hackWrongClickPenalty = 2f; // s taken off the timer for a wrong click
    public float hackTabletTime = 0.75f; // s for the tablet to come up or go down
    public float hackGlitchTime = 0.4f; // s of static between the original feed and the changed one

    [Header("Combat")]
    public float bladeDamage = 25f;
    public float takedownRange = 1.5f; // m
    public float clubSwingTime = 0.4f; // s
    public float weaponSwitchTime = 0.3f; // s
    public float knockoutDuration = 60f; // s until the enemy wakes
    public float pickpocketHoldTime = 1.5f; // s
    public float bodyHoldTime = 0.8f; // s e is held on a body to lift it while a shorter press only loots it
    public float bladeSwingTime = 0.4f; // s
    public float interactRange = 2f; // m reach for e

    [Header("Health tonics")]
    public float tonicHeal = 50f; // health one tonic gives back
    public int maxTonics = 3; // most tonics the player can carry
    public float drinkTime = 0.8f; // s drinking takes before the health comes back

    [Header("Sleep Dart")]
    public float dartSpeed = 80f; // m/s the dart leaves the wrist at
    public float dartGravity = 9.81f; // m/s^2 pulling the dart down so long shots dip
    public float dartMissNoiseRadius = 4f;// m

    [Header("Whistleblower")]
    public float lostSightTime = 5f; // s
    public float alarmPullTime = 1.5f; // s

    [Header("Game over")]
    public float gameOverDelay = 3f; // real s the game over screen shows before the respawn

    [Header("World bounds")]
    public Vector3 worldMin = new Vector3(-200f, -50f, -200f); // m lowest x y and z the player can be at before they count as out of the world
    public Vector3 worldMax = new Vector3(200f, 200f, 200f); // m highest x y and z

    [Header("Black market upgrades")]
    public float cooldownUpgrade = 0.5f; // s taken off the teleport cooldown per tier
    public float rangeUpgrade = 3f; // m added to how far teleport reaches
    public float quietWalkNoise = 2f; // m walking noise radius with quieter walk
    public float hackRangeUpgrade = 5f; // m added to the hack range
    public float maxHealthUpgrade = 25f; // health points added to the most health
}