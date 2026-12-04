using UnityEngine;

public class Hazard : MonoBehaviour
{
    [Header("Stats")]
    public float speed = 3f;
    public int damage = 1;
    public int health = 2; // Added health so it can be destroyed by the player
    public float size = 2.5f; // Added size so it can be scaled in the inspector

    [Header("Visual Feedback")]
    // Drag your HitSpark prefab here in the inspector
    public GameObject hitEffectPrefab;
    // Drag you GoldCoin prefab here in the inspector
    public GameObject goldCoinPrefab;

    private Transform player;

    [Header("Chase")]
    public float detectRange = 15f;
    public float attackRange = 1.5f;
    public float attackCooldown = 1f;
    public float turnSpeed = 8f;

    [Header("Animation State Names")]
    public string idleState = "idle1";
    public string runState = "run1";
    public string attackState = "attack3"; //changed to attack3 to match the new animation

    private Animator animator;
    private float nextAttackTime;
    private float attackEndTime;
    private string currentState;

    void Start()
{
    GameObject p = GameObject.FindGameObjectWithTag("Player");
    if (p != null) player = p.transform;
    animator = GetComponentInChildren<Animator>();
}

void Update()
{
    if (player == null) return;

    Vector3 toPlayer = player.position - transform.position;
    toPlayer.y = 0f;
    float dist = toPlayer.magnitude;

    bool inRange = dist <= detectRange;
    bool chasing = inRange && dist > attackRange;

    if (inRange && dist > 0.01f)
    {
        Quaternion look = Quaternion.LookRotation(toPlayer);
        transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * Time.deltaTime);
    }

    if (chasing)
    {
        Vector3 target = new Vector3(player.position.x, transform.position.y, player.position.z);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
    }
    else if (inRange && dist <= attackRange && Time.time >= nextAttackTime)
    {
        nextAttackTime = Time.time + attackCooldown;
        attackEndTime = Time.time + 0.8f;
        PlayState(attackState, true);
        player.GetComponent<PlayerHealth>()?.TakeDamage(damage);
    }

    if (Time.time >= attackEndTime)
        PlayState(chasing ? runState : idleState);
    }

    void PlayState(string stateName, bool restart = false)
    {
        if (animator == null) return;
        if (!restart && currentState == stateName) return;
        animator.CrossFadeInFixedTime(stateName, 0.15f);
        currentState = stateName;
    }

    //Damage the player on contact
    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.GetComponent<PlayerHealth>()?.TakeDamage(damage);
            Destroy(gameObject);
        }
    }

    // The function called by PlayerAttack (or TreasureRoomTrigger)
    public void TakeDamage(int amount)
    {
        health -= amount;

        // ---- Visual Feedback on Hit ----
        // Instantiate the hit effect at our current position/rotation
        if (hitEffectPrefab != null)
        {
            Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
        }
        // -------------------------------------

        if (health <= 0)
        {
            // ---- VAMPIRIC LEECH UPGRADE CHECK ----
            if (GameManager.Instance != null && GameManager.Instance.hasVampiricUpgrades)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null)
                {
                    PlayerHealth playerHealth = playerObj.GetComponent<PlayerHealth>();
                    if (playerHealth != null)
                    {
                        // Heal player using the value defined in GameManager
                        playerHealth.HealPercent(GameManager.Instance.vampiricHealAmount);
                        Debug.Log("Vampiric Leech triggered! Health stolen from enemy.");
                    }
                }
            }
            // --------------------------------------

            // Visual Effect on Death
            if (hitEffectPrefab != null)
            {
                Instantiate(hitEffectPrefab, transform.position, Quaternion.identity);
            }

            // Spawn coin loot
            if (goldCoinPrefab != null)
            {
                Vector3 spawnPos = transform.position + Vector3.up * 0.5f;
                GameObject coin = Instantiate(goldCoinPrefab, spawnPos, Quaternion.Euler(90, 0, 0));

                Rigidbody rb = coin.GetComponent<Rigidbody>();
                if (rb != null)
                {
                    Vector3 randomForce = Random.insideUnitSphere * 2f + Vector3.up * 3f;
                    rb.AddForce(randomForce, ForceMode.Impulse);
                }
            }

            Destroy(gameObject);
        }
    }
}