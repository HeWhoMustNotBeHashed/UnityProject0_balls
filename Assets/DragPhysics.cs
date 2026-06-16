using System;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UI;

public class DragPhysics : MonoBehaviour
{

    public GameObject forceParticles;
    public bool touchedGround = true;
    private bool healthZero = false;
    private bool isBurnedOut = false;

   
    public Slider healthSlider;
    public float maxHealth = 100f;
    public float drainSpeed = 25f;

    
    public float uiCatchUpSpeed = 15f;
    public float currentHealth;

   
    public LineRenderer lr;
    public int trajectoryPoints = 12;
    public float timeStep = 0.08f;
    public float power = 10f;
    public Rigidbody2D rb;
    public Vector2 minPower;
    public Vector2 maxPower;

    Vector3 startPoint;
    Vector3 endPoint;
    Vector2 force;
    public Camera cam;

    
    public Transform ballVisual;
    public float stretchModifier = 0.1f;
    public float maxStretch = 2f;
    private Vector3 originalScale;

    private void Start()
    {
        currentHealth = maxHealth;
        if (healthSlider != null) healthSlider.value = currentHealth;

        lr = GetComponent<LineRenderer>();
        lr.enabled = false;

        if (ballVisual != null)
        {
            originalScale = ballVisual.localScale;
        }
        else
        {
            Debug.LogWarning("Please assign the Ball Visual transform in the inspector", this);
            originalScale = transform.localScale;
        }
    }

    private void Update()
    {
        // Initial Click
        if (Input.GetMouseButtonDown(0))
        {
            startPoint = cam.ScreenToWorldPoint(Input.mousePosition);
            startPoint.z = 15;
            isBurnedOut = false;
        }

        // Holding Down & Aiming
        if (Input.GetMouseButton(0))
        {
            if (touchedGround && !healthZero && !isBurnedOut)
            {
                DrawTrajectory();
                ApplyStretch();

                // Continuous Health Drain
                currentHealth -= drainSpeed * Time.unscaledDeltaTime;
                currentHealth = Mathf.Max(currentHealth, 0f);

                // Burnout Trigger
                if (currentHealth <= 0f)
                {
                    healthZero = true;
                    isBurnedOut = true;
                    lr.enabled = false;
                    ResetStretch();
                }
            }
        }

        // 3. Mouse Release
        if (Input.GetMouseButtonUp(0))
        {
            if (!healthZero && !isBurnedOut)
            {
                HandleLaunch();
                
        }
            else
            {
                lr.enabled = false;
                ResetStretch();
            }

            isBurnedOut = false;
        }

        
        if (healthSlider != null)
        {
            healthSlider.value = Mathf.Lerp(
                healthSlider.value,
                currentHealth,
                Time.unscaledDeltaTime * uiCatchUpSpeed
            );
        }
    }

    void HandleLaunch()
    {
        endPoint = cam.ScreenToWorldPoint(Input.mousePosition);
        endPoint.z = 15;

        force = new Vector2(
            Mathf.Clamp(startPoint.x - endPoint.x, minPower.x, maxPower.x),
            Mathf.Clamp(startPoint.y - endPoint.y, minPower.y, maxPower.y)
        );

        if (touchedGround)
        {
            rb.linearVelocity = Vector2.zero;
            rb.AddForce(force * power, ForceMode2D.Impulse);
            Instantiate(forceParticles, transform.position, Quaternion.identity);
            touchedGround = false;
        }

        lr.enabled = false;
        ResetStretch();
    }

    void ApplyStretch()
    {
        if (ballVisual == null) return;

        Vector3 currentMousePos = cam.ScreenToWorldPoint(Input.mousePosition);
        currentMousePos.z = 15;

        Vector2 dragDir = currentMousePos - startPoint;
        float dragDistance = dragDir.magnitude;

        if (dragDistance > 0.05f)
        {
            float angle = Mathf.Atan2(dragDir.y, dragDir.x) * Mathf.Rad2Deg;
            ballVisual.rotation = Quaternion.Euler(0, 0, angle);

            float stretchFactor = Mathf.Min(dragDistance * stretchModifier, maxStretch - 1f);

            float newX = originalScale.x + (originalScale.x * stretchFactor);
            float newY = originalScale.y - (originalScale.y * stretchFactor * 0.5f);

            newY = Mathf.Max(newY, originalScale.y * 0.3f);

            ballVisual.localScale = new Vector3(newX, newY, originalScale.z);
        }
    }

    void ResetStretch()
    {
        if (ballVisual == null) return;
        ballVisual.rotation = Quaternion.identity;
        ballVisual.localScale = originalScale;
    }

    void DrawTrajectory()
    {
        lr.enabled = true;
        lr.positionCount = trajectoryPoints;

        Vector3 currentMousePos = cam.ScreenToWorldPoint(Input.mousePosition);
        currentMousePos.z = 15;

        Vector2 previewForce = new Vector2(
            Mathf.Clamp(startPoint.x - currentMousePos.x, minPower.x, maxPower.x),
            Mathf.Clamp(startPoint.y - currentMousePos.y, minPower.y, maxPower.y)
        );

        Vector2 velocity = (previewForce * power) / rb.mass;

        for (int i = 0; i < trajectoryPoints; i++)
        {
            float t = i * timeStep;

            Vector2 point =
                (Vector2)transform.position +
                velocity * t +
                0.5f * Physics2D.gravity * rb.gravityScale * t * t;

            lr.SetPosition(i, point);
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Ground"))
        {
            touchedGround = true;

            if (!Input.GetMouseButton(0))
            {
                healthZero = false;
                currentHealth = maxHealth; 
            }
        }


        System.Random rand = new System.Random();
        if (collision.gameObject.CompareTag("Collider"))
        {
            touchedGround = true;

            ScoreManager scoreManager = FindAnyObjectByType<ScoreManager>();
            if (scoreManager != null) scoreManager.AddScore(200);

            int direction = rand.Next(1, 5);
            float boost = 40f;

            switch (direction)
            {
                case 1:
                    rb.AddForce(Vector2.up * (float)boost, ForceMode2D.Impulse);
                    break;
                case 2:
                    rb.AddForce(Vector2.down * (float)boost, ForceMode2D.Impulse);
                    break;
                case 3:
                    rb.AddForce(Vector2.right * (float)boost, ForceMode2D.Impulse);
                    break;
                case 4:
                    rb.AddForce(Vector2.left * (float)boost, ForceMode2D.Impulse);
                    break;

            }
            

        }

    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.CompareTag("Enemy") || collision.CompareTag("pintuEnemy") || collision.CompareTag("abhinavEnemy"))
        {
            touchedGround = true;

            if (!Input.GetMouseButton(0))
            {
                healthZero = false;
                currentHealth = maxHealth;
            }

            ScoreManager scoreManager = FindAnyObjectByType<ScoreManager>();
            if (collision.CompareTag("Enemy")){
               
                if (scoreManager != null) scoreManager.AddScore(100);
            }
            else if (collision.CompareTag("pintuEnemy")){
               
                if (scoreManager != null) scoreManager.AddScore(300);
            }
            else if (collision.CompareTag("abhinavEnemy"))
            {
                if (scoreManager != null) scoreManager.AddScore(300);
            }
           
        }
    }
}