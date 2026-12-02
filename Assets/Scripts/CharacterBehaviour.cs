using System;
using System.Collections;
using System.Collections.Generic;
//using UnityEditor.Tilemaps;
using UnityEngine;
using Random = UnityEngine.Random;

public class CharacterBehaviour : MonoBehaviour
{
    public bool isGrounded = true;

    public HealthManager healthManager;
    public MovementManager movementManager;
    public SoundManager soundManager;
    public GameObject player;
    public float checkPoint = 0;
    public Rigidbody2D rb;
    [SerializeField] private float impulse;
    [SerializeField] private AudioClip victory;
    [SerializeField] private AudioClip action1;
    [SerializeField] private AudioClip action2;
    public Vector3 lastGroundPosition;
    private Animator anima;
    public GameObject victoria;
    [SerializeField]
    private float Up = 200;
    public Vector3 checkpointPosition;
    private bool firstCheckpointSet = false;

    private bool levelFinished = false;

    [Header("Checkpoint Analytics")]
    [SerializeField] private CheckpointFlag checkpoint1;
    [SerializeField] private CheckpointFlag checkpoint2;

    [SerializeField] private float skipDetectionOffset = 0.5f;

    private bool checkpoint1Reached = false;
    private bool checkpoint2Reached = false;

    private bool checkpoint1Skipped = false;
    private bool checkpoint2Skipped = false;

    private void Awake()
    {
        healthManager = GetComponent<HealthManager>();
        movementManager = GetComponent<MovementManager>();
        rb = GetComponent<Rigidbody2D>();
        anima = GetComponent<Animator>();
        AudioClip selectedClip = (Random.Range(0, 2) == 0) ? action1 : action2;
        //checkpointPosition = Vector3.zero;
        lastGroundPosition = transform.position;
        checkpointPosition = transform.position;
    }

    private void Start()
    {
        AnalyticsManager.instance.BeginLevelAttempt();
    }

    private void Update()
    {
        CheckForSkippedCheckpoints();
    }

    private void CheckForSkippedCheckpoints()
    {
        float playerX = transform.position.x;

        // Checkpoint 1 omitido: el siguiente es CP2.
        if (!checkpoint1Reached && !checkpoint1Skipped && playerX > checkpoint1.transform.position.x + skipDetectionOffset)
        {
            checkpoint1Skipped = true;
            AnalyticsManager.instance.RegisterRunSectionCompleted(
            "start_to_cp1", "start", "cp1"
        );
            AnalyticsManager.instance.RegisterCheckpointSkipped(1, 2, transform.position);

            Debug.Log("Checkpoint 1 omitido");
        }

        // Checkpoint 2 omitido: no existe otro checkpoint.
        if (!checkpoint2Reached && !checkpoint2Skipped && playerX > checkpoint2.transform.position.x + skipDetectionOffset)
        {
            checkpoint2Skipped = true;
            AnalyticsManager.instance.RegisterRunSectionCompleted(
            "cp1_to_cp2", "cp1", "cp2"
        );
            AnalyticsManager.instance.RegisterCheckpointSkipped(2, 0, transform.position);

            Debug.Log("Checkpoint 2 omitido");
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Cloud"))
        {
            isGrounded = true;
            anima.SetBool("Jumping", false);
            lastGroundPosition = transform.position;

            //if (!firstCheckpointSet)
            //{
            //    //checkpointPosition = new GameObject("FirstCheckpoint");
            //    checkpointPosition.transform.position = transform.position;
            //    firstCheckpointSet = true;
            //}

            if (movementManager.bubbleMode && isGrounded)
            {
                
                if (movementManager.timesPressed >= movementManager.useLimit)
                {
                    anima.SetBool("Gording", false);
                    anima.SetBool("Skinny", true);
                    movementManager.bubbleMode = false;
                    Debug.Log("salio de bubblemode por colision");
                }

                movementManager.timesPressed = 0; 
            }
        }

        if (collision.gameObject.CompareTag("Obstacle"))
        {
            healthManager.TakeDamage(1, false, "obstacle");
            impulse = 5;
            Vector2 direccion = (transform.position - collision.transform.position).normalized;
            rb.AddForce(direccion * impulse, ForceMode2D.Impulse);
            //if (rb != null)
            //{
            //    rb.velocity = Vector2.zero;
            //    impulse = 7;
            //}
            //impulse = 10;
        }

        if (collision.gameObject.CompareTag("Bubble"))
        {
            SodaBubble bubble = collision.gameObject.GetComponent<SodaBubble>();

            if (bubble != null)
            {
                AnalyticsManager.instance.RegisterGreenBubble(bubble.BubbleId, GetCurrentSectionId(), true, transform.position);
            }

            healthManager.TakeDamage(1, false, "bubble");

            Vector2 direccion = Vector2.up;
            isGrounded = false;
            rb.velocity = Vector2.zero;
            rb.AddForce(direccion * impulse, ForceMode2D.Impulse);
        }

        if (collision.gameObject.CompareTag("Exit") && !levelFinished)
        {
            levelFinished = true;
            AnalyticsManager.instance.RegisterRunSectionCompleted(
        "cp2_to_goal",
        "cp2",
        "goal"
    );

            AnalyticsManager.instance.RegisterSectorCompleted(3);
            AnalyticsManager.instance.EndLevelAttempt("completed", transform.position, GetCurrentSectionId(), Mathf.RoundToInt(healthManager.currentHealth));

            Time.timeScale = 0;
            victoria.SetActive(true);

            try
            {
                AnalyticsManager.instance.RegisterLevelCollectibles();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            SoundManager.instance.PlaySound(victory);

            firstCheckpointSet = false;
        }
        //        if(!collision.gameObject.CompareTag("Ground") && !collision.gameObject.CompareTag("Cloud"))
        //{
        //            anima.SetBool("Jumping", true);
        //        }
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Cloud"))
        {
            isGrounded = true;
            anima.SetBool("Jumping", false);
            if (movementManager.bubbleMode)
            {
                movementManager.bubbleMode = false;
                anima.SetBool("Gording", false);
                anima.SetBool("Skinny", true);
            }
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground") || collision.gameObject.CompareTag("Cloud"))
        {
            isGrounded = false;
            //anima.SetBool("Jumping", true);
            //anima.SetBool("Running", false);
            //anima.SetBool("Idle", false);
            //anima.SetBool("Gording", false);
            //anima.SetBool("Skinny", true);

        }
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Lava"))
        {
            healthManager.TakeDamage(1, true, "lava");
        }

        if (collision.gameObject.CompareTag("Checkpoint"))
        {
            SetCheckpoint(collision.gameObject);
        }
    }

    public void ResetPhysicsWithDelay(Vector3 respawnPosition)
    {
        StartCoroutine(ResetPhysicsCoroutine(respawnPosition));
    }

    private IEnumerator ResetPhysicsCoroutine(Vector3 respawnPosition)
    {
        rb.simulated = false;
        transform.position = respawnPosition;
        yield return new WaitForSeconds(0.1f);
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.simulated = true;
        isGrounded = false;
    }

    public void RespawnAtCheckpoint()
    {
        transform.position = checkpointPosition + Vector3.up * 0.5f;
        ResetPhysicsWithDelay(checkpointPosition);
    }

    public void RespawnAtLastGround()
    {
        transform.position = lastGroundPosition + Vector3.up * 0.5f;
        rb.velocity = Vector2.zero;
        rb.angularVelocity = 0;
    }

    public void SetCheckpoint(GameObject newCheckpoint)
    {
        checkpointPosition = newCheckpoint.transform.position;

        CheckpointFlag flag = newCheckpoint.GetComponent<CheckpointFlag>();

        if (flag == null)
        {
            Debug.LogWarning("El checkpoint no tiene CheckpointFlag.");
            return;
        }

        switch (flag.CheckpointId)
        {
            case 1:
                if (checkpoint1Reached) return;

                checkpoint1Reached = true;

                AnalyticsManager.instance.RegisterRunSectionCompleted(
        "start_to_cp1",
        "start",
        "cp1"
    );

                AnalyticsManager.instance.RegisterCheckpointReached(1, "start_to_cp1");

                AnalyticsManager.instance.RegisterSectorCompleted(1);
                AnalyticsManager.instance.RegisterLastCheckpoint(1);
                AnalyticsManager.instance.RegisterSectionReached("cp1_to_cp2");
                break;

            case 2:
                if (checkpoint2Reached) return;

                checkpoint2Reached = true;

                AnalyticsManager.instance.RegisterRunSectionCompleted(
       "cp1_to_cp2",
       "cp1",
       "cp2"
   );

                AnalyticsManager.instance.RegisterCheckpointReached(2, "cp1_to_cp2");

                AnalyticsManager.instance.RegisterLastCheckpoint(2);
                AnalyticsManager.instance.RegisterSectionReached("cp2_to_goal");
                AnalyticsManager.instance.RegisterSectorCompleted(2);
                break;
        }
    }

    public string GetCurrentSectionId()
    {
        if (checkpoint2Reached || checkpoint2Skipped)
            return "cp2_to_goal";

        if (checkpoint1Reached || checkpoint1Skipped)
            return "cp1_to_cp2";

        return "start_to_cp1";
    }
}


