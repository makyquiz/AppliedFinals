using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class MathPhysicsCube : MonoBehaviour
{
    public LineGen lineGen;

    public float gravity = -9.8f;
    public float jumpForce = 7f;
    public float moveSpeed = 5f;
    public bool isGrounded;

    private Vector3 velocity;

    public Vector2 platformPos = new Vector2(0, -3);
    public float platformZ = 0;
    public float platformWidth = 10f;
    public float platformHeight = 0.5f;

    private bool hit = false;

    // --- Fireball / Powerup stuff ---
    public float fireballSpeed = 10f;
    public float invincibilityTime = 5f;
    public int lives = 3;
    public bool isInvincible = false;
    private float invincibilityTimer = 0f;
    private bool gameOver = false;

    private List<Vector2> fireballs = new List<Vector2>();

    public enum PowerupType { ExtraLife, Invincibility, Fireball }
    public struct PowerupData
    {
        public Vector2 pos;
        public PowerupType type;
        public bool active;
    }
    public List<PowerupData> powerups = new List<PowerupData>();

    [System.Serializable]
    public struct PowerupSpawn
    {
        public Vector2 pos;    
        public MathPhysicsCube.PowerupType type; 
    }
    public List<PowerupSpawn> powerupSpawns = new List<PowerupSpawn>();

    public struct EnemyData
    {
        public Vector2 pos;
        public float speed; 
        public bool movingRight;
        public bool active;
    }

    public List<EnemyData> enemies = new List<EnemyData>();

    [System.Serializable]
    public struct EnemySpawn
    {
        public Vector2 pos;
        public float speed;
        public bool movingRight;
    }
    public List<EnemySpawn> enemySpawns = new List<EnemySpawn>();

    // --- Obstacles ---
    public struct Obstacle
    {
        public Vector2 pos;
        public float width;
        public float height;
        public bool instakill;
        public bool active;
    }
    public List<Obstacle> obstacles = new List<Obstacle>();

    [System.Serializable]
    public struct ObstacleSpawn
    {
        public Vector2 pos;
        public float width;
        public float height;
        public bool instakill;
    }
    public List<ObstacleSpawn> obstacleSpawns = new List<ObstacleSpawn>();

    // --- End Goal ---
    public Vector2 endGoalPos = new Vector2(20, 0);
    public float endGoalSize = 1f;
    public bool reachedGoal = false;

    private void Start()
    {
        foreach (var spawn in powerupSpawns)
            SpawnPowerup(spawn.pos, spawn.type);

        foreach (var spawn in enemySpawns)
            SpawnEnemy(spawn.pos, spawn.speed, spawn.movingRight);

        foreach (var spawn in obstacleSpawns)
            SpawnObstacle(spawn.pos, spawn.width, spawn.height, spawn.instakill);
    }

    public void SpawnEnemy(Vector2 pos, float speed, bool movingRight)
    {
        EnemyData e = new EnemyData
        {
            pos = pos,
            speed = speed,
            movingRight = movingRight,
            active = true
        };
        enemies.Add(e);
    }

    public void SpawnObstacle(Vector2 pos, float width, float height, bool instakill)
    {
        Obstacle o = new Obstacle
        {
            pos = pos,
            width = width,
            height = height,
            instakill = instakill,
            active = true
        };
        obstacles.Add(o);
    }

    private void Update()
    {
        if (gameOver) return;

        platformWidth = lineGen.platformWidth;
        platformHeight = lineGen.platformHeight;
        platformPos = lineGen.platformPos;
        HandleMovement();
        SimulateGravity();
        UpdateCubePosition();
        CheckPlatformCollision();
        CheckObstacleCollision();
        CheckEndGoal();
        UpdateCubeMaterial();
        UpdateEnemies();

        // --- Fireball / Powerup updates ---
        UpdatePowerups();
        lineGen.DrawFireballs(fireballs, lineGen.zPos);
        lineGen.DrawPowerups(powerups, lineGen.zPos);
        lineGen.DrawEnemies(enemies, lineGen.zPos);
        lineGen.DrawObstacles(obstacles, lineGen.zPos); 
        DrawEndGoal();
        DrawObstacles();
        DrawEndGoal();

        if (Input.GetKeyDown(KeyCode.F)) 
        {
            ShootFireball();
        }

        
    }

    void HandleMovement()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float speed = isGrounded ? moveSpeed : moveSpeed * 0.5f;
        lineGen.cubePos.x += horizontal * speed * Time.deltaTime;
    }

    void SimulateGravity()
    {
        if (!isGrounded)
        {
            if (velocity.y > 0)
                velocity.y += gravity * 1.5f * Time.deltaTime;
            else
                velocity.y += gravity * 0.5f * Time.deltaTime;
        }

        if (isGrounded && Input.GetKeyDown(KeyCode.Space))
        {
            velocity.y = jumpForce;
            isGrounded = false;
        }
    }

    void UpdateCubePosition()
    {
        lineGen.cubePos.y += velocity.y * Time.deltaTime;
    }

    void CheckPlatformCollision()
    { 
        float cubeBottom = lineGen.cubePos.y - lineGen.cubeSize;
        float platformTop = platformPos.y + platformHeight / 2; 

        bool horizontalOverlap =
            lineGen.cubePos.x + lineGen.cubeSize > platformPos.x - platformWidth / 2 &&
            lineGen.cubePos.x - lineGen.cubeSize < platformPos.x + platformWidth / 2;

        if (cubeBottom <= platformTop && cubeBottom >= platformTop - 0.1f && horizontalOverlap)
        {
            lineGen.cubePos.y = platformTop + lineGen.cubeSize;
            velocity.y = 0;
            isGrounded = true;
            hit = true;
        }
        else
        {
            hit = false;
            isGrounded = false;
        }
    }

    void CheckObstacleCollision()
    {
        float halfCube = lineGen.cubeSize;
        for (int i = 0; i < obstacles.Count; i++)
        {
            if (!obstacles[i].active) continue;
            var o = obstacles[i];

            bool overlapX = lineGen.cubePos.x + halfCube > o.pos.x - o.width / 2 &&
                            lineGen.cubePos.x - halfCube < o.pos.x + o.width / 2;
            bool overlapY = lineGen.cubePos.y + halfCube > o.pos.y - o.height / 2 &&
                            lineGen.cubePos.y - halfCube < o.pos.y + o.height / 2;

            if (overlapX && overlapY)
            {
                if (o.instakill)
                {
                    gameOver = true;
                    Debug.Log("Hit an instakill obstacle! Resetting scene...");
                    SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    return;
                }
                else
                {
                    lineGen.cubePos.y = o.pos.y + o.height / 2 + halfCube;
                    velocity.y = 0;
                    isGrounded = true;
                }
            }
        }
    }

    void CheckEndGoal()
    {
        if (reachedGoal) return;

        float halfCube = lineGen.cubeSize;
        bool overlapX = lineGen.cubePos.x + halfCube > endGoalPos.x - endGoalSize / 2 &&
                        lineGen.cubePos.x - halfCube < endGoalPos.x + endGoalSize / 2;
        bool overlapY = lineGen.cubePos.y + halfCube > endGoalPos.y - endGoalSize / 2 &&
                        lineGen.cubePos.y - halfCube < endGoalPos.y + endGoalSize / 2;

        if (overlapX && overlapY)
        {
            reachedGoal = true;
            gameOver = true;
            Debug.Log("You reached the goal! Resetting in 3 seconds...");
            StartCoroutine(ResetSceneAfterDelay(3f));
        }
    }

    void UpdateCubeMaterial()
    {
        if (hit)
            lineGen.material.color = Color.green;
        else if (isInvincible)
            lineGen.material.color = Color.yellow;
        else
            lineGen.material.color = Color.white;
    }

    void UpdatePowerups()
    {
        for (int i = 0; i < powerups.Count; i++)
        {
            if (!powerups[i].active) continue;

            var pu = powerups[i];
            float halfCube = lineGen.cubeSize;

            bool overlapX = lineGen.cubePos.x + halfCube > pu.pos.x - 0.2f &&
                            lineGen.cubePos.x - halfCube < pu.pos.x + 0.2f;
            bool overlapY = lineGen.cubePos.y + halfCube > pu.pos.y - 0.2f &&
                            lineGen.cubePos.y - halfCube < pu.pos.y + 0.2f;

            if (overlapX && overlapY)
            {
                ApplyPowerup(pu.type);
                pu.active = false;
                powerups[i] = pu;
            }
        }

        if (isInvincible)
        {
            invincibilityTimer -= Time.deltaTime;
            if (invincibilityTimer <= 0f)
            {
                isInvincible = false;
            }
        }

        for (int i = fireballs.Count - 1; i >= 0; i--)
        {
            fireballs[i] += Vector2.right * fireballSpeed * Time.deltaTime;
            if (fireballs[i].x > 50f) fireballs.RemoveAt(i);
        }
    }

    void ApplyPowerup(PowerupType type)
    {
        switch (type)
        {
            case PowerupType.ExtraLife: lives++; break;
            case PowerupType.Invincibility:
                isInvincible = true;
                invincibilityTimer = invincibilityTime;
                break;
            case PowerupType.Fireball: ShootFireball(); break;
        }
    }

    void ShootFireball()
    {
        fireballs.Add(lineGen.cubePos + Vector2.right * (lineGen.cubeSize + 0.1f));
    }

    public void SpawnPowerup(Vector2 pos, PowerupType type)
    {
        PowerupData pu = new PowerupData
        {
            pos = pos,
            type = type,
            active = true
        };
        powerups.Add(pu);
    }

    public List<Vector2> GetActiveFireballs() => fireballs;

    void UpdateEnemies()
    {
        for (int i = 0; i < enemies.Count; i++)
        {
            if (!enemies[i].active) continue;

            var e = enemies[i];

            e.pos.x += (e.movingRight ? 1 : -1) * e.speed * Time.deltaTime;

            if (e.pos.x > 10f) e.movingRight = false;
            if (e.pos.x < -10f) e.movingRight = true;

            float halfCube = lineGen.cubeSize;
            bool overlapX = lineGen.cubePos.x + halfCube > e.pos.x - 0.5f &&
                            lineGen.cubePos.x - halfCube < e.pos.x + 0.5f;
            bool overlapY = lineGen.cubePos.y + halfCube > e.pos.y - 0.5f &&
                            lineGen.cubePos.y - halfCube < e.pos.y + 0.5f;

            if (overlapX && overlapY && !isInvincible)
            {
                lives--;
                Debug.Log("Hit by enemy! Lives: " + lives);
            }

            enemies[i] = e;
        }
    }

    void DrawObstacles()
    {
        if (lineGen == null || lineGen.material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        lineGen.material.SetPass(0);

        foreach (var o in obstacles)
        {
            if (!o.active) continue;

            Vector2[] square =
            {
                new Vector2(o.pos.x + o.width/2, o.pos.y + o.height/2),
                new Vector2(o.pos.x - o.width/2, o.pos.y + o.height/2),
                new Vector2(o.pos.x - o.width/2, o.pos.y - o.height/2),
                new Vector2(o.pos.x + o.width/2, o.pos.y - o.height/2)
            };

            float frontZ = PerspectiveCamera.Instance.GetPerspective(lineGen.zPos + lineGen.cubeSize/2);
            Vector2[] computed = lineGen.RenderSquare(square, frontZ);

            for (int i = 0; i < 4; i++)
            {
                GL.Vertex(computed[i]);
                GL.Vertex(computed[(i + 1) % 4]);
            }
        }

        GL.End();
        GL.PopMatrix();
    }

    void DrawEndGoal()
    {
        if (lineGen == null || lineGen.material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        lineGen.material.SetPass(0);

        Vector2[] square =
        {
            new Vector2(endGoalPos.x + endGoalSize/2, endGoalPos.y + endGoalSize/2),
            new Vector2(endGoalPos.x - endGoalSize/2, endGoalPos.y + endGoalSize/2),
            new Vector2(endGoalPos.x - endGoalSize/2, endGoalPos.y - endGoalSize/2),
            new Vector2(endGoalPos.x + endGoalSize/2, endGoalPos.y - endGoalSize/2)
        };

        float frontZ = PerspectiveCamera.Instance.GetPerspective(lineGen.zPos + lineGen.cubeSize/2);
        Vector2[] computed = lineGen.RenderSquare(square, frontZ);

        for (int i = 0; i < 4; i++)
        {
            GL.Vertex(computed[i]);
            GL.Vertex(computed[(i + 1) % 4]);
        }

        GL.End();
        GL.PopMatrix();
    }

    private IEnumerator ResetSceneAfterDelay(float delay)
    {
        yield return new WaitForSeconds(delay);
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
