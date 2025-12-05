using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LineGen : MonoBehaviour
{
    public MathPhysicsCube mathCube;

    public Material material;
    public float cubeSize;
    public Vector2 cubePos;
    public float zPos;

    public Vector2 platformPos = new Vector2(0, -3);
    public float platformZ = 0;
    public float platformWidth = 10f;
    public float platformHeight = 0.5f;

    private void OnPostRender() => DrawLine();

    private void OnDrawGizmos()
{
    Gizmos.color = Color.white;
    Vector3 cubeCenter = new Vector3(cubePos.x, cubePos.y, zPos);
    Gizmos.DrawWireCube(cubeCenter, Vector3.one * cubeSize * 2);

    Gizmos.color = Color.gray;
    Vector3 platformCenter = new Vector3(platformPos.x, platformPos.y - platformHeight / 2, platformZ);
    Gizmos.DrawWireCube(platformCenter, new Vector3(platformWidth, platformHeight, cubeSize));

    if (mathCube == null) return;

    if (Application.isPlaying)
    {
        if (mathCube.powerups != null)
        {
            foreach (var pu in mathCube.powerups)
            {
                if (!pu.active) continue;
                Gizmos.color = pu.type == MathPhysicsCube.PowerupType.ExtraLife ? Color.green :
                               pu.type == MathPhysicsCube.PowerupType.Invincibility ? Color.yellow :
                               Color.red;
                Vector3 pos = new Vector3(pu.pos.x, pu.pos.y, zPos);
                Gizmos.DrawWireCube(pos, Vector3.one * cubeSize);
            }
        }
    }
    else
    {
        foreach (var spawn in mathCube.powerupSpawns)
        {
            Gizmos.color = spawn.type == MathPhysicsCube.PowerupType.ExtraLife ? Color.green :
                           spawn.type == MathPhysicsCube.PowerupType.Invincibility ? Color.yellow :
                           Color.red;
            Vector3 pos = new Vector3(spawn.pos.x, spawn.pos.y, zPos);
            Gizmos.DrawWireCube(pos, Vector3.one * cubeSize);
        }
    }

    if (Application.isPlaying)
    {
        foreach (var o in mathCube.obstacles)
        {
            if (!o.active) continue;
            Gizmos.color = o.instakill ? Color.red : Color.gray;
            Vector3 pos = new Vector3(o.pos.x, o.pos.y, zPos);
            Vector3 size = new Vector3(o.width, o.height, cubeSize);
            Gizmos.DrawWireCube(pos, size);
        }
    }
    else
    {
        foreach (var spawn in mathCube.obstacleSpawns)
        {
            Gizmos.color = spawn.instakill ? Color.red : Color.gray;
            Vector3 pos = new Vector3(spawn.pos.x, spawn.pos.y, zPos);
            Vector3 size = new Vector3(spawn.width, spawn.height, cubeSize);
            Gizmos.DrawWireCube(pos, size);
        }
    }

    if (Application.isPlaying)
    {
        foreach (var e in mathCube.enemies)
        {
            if (!e.active) continue;
            Gizmos.color = Color.magenta;
            Vector3 pos = new Vector3(e.pos.x, e.pos.y, zPos);
            Gizmos.DrawWireCube(pos, Vector3.one * cubeSize);
        }
    }
    else
    {
        foreach (var spawn in mathCube.enemySpawns)
        {
            Gizmos.color = Color.magenta;
            Vector3 pos = new Vector3(spawn.pos.x, spawn.pos.y, zPos);
            Gizmos.DrawWireCube(pos, Vector3.one * cubeSize);
        }
    }

    Gizmos.color = Color.cyan;
    Vector3 goalPos = new Vector3(mathCube.endGoalPos.x, mathCube.endGoalPos.y, zPos);
    Gizmos.DrawWireCube(goalPos, Vector3.one * mathCube.endGoalSize);
}

    public void DrawLine()
{
    if (mathCube != null)
        cubePos = mathCube.lineGen.cubePos;

    if (material == null)
    {
        Debug.LogError("You need to add a material");
        return;
    }

    if (PerspectiveCamera.Instance == null)
        return;

    GL.PushMatrix();
    GL.Begin(GL.LINES);
    material.SetPass(0);

    // Cube
    var frontSquare = GetCube(cubePos);
    var frontZ = PerspectiveCamera.Instance.GetPerspective(zPos + cubeSize * 0.5f);
    var backSquare = GetCube(cubePos);
    var backZ = PerspectiveCamera.Instance.GetPerspective(zPos - cubeSize * 0.5f);
    var computedFront = RenderSquare(frontSquare, frontZ);
    var computedBack = RenderSquare(backSquare, backZ);
    for (int i = 0; i < 4; i++)
    {
        GL.Vertex(computedFront[i]);
        GL.Vertex(computedBack[i]);
    }

    var platSquare = GetPlatform(platformPos, platformWidth);
    var platFrontZ = PerspectiveCamera.Instance.GetPerspective(platformZ + platformHeight);
    var platBackZ = PerspectiveCamera.Instance.GetPerspective(platformZ - platformHeight);
    var platFront = RenderSquare(platSquare, platFrontZ);
    var platBack = RenderSquare(platSquare, platBackZ);
    for (int i = 0; i < 4; i++)
    {
        GL.Vertex(platFront[i]);
        GL.Vertex(platBack[i]);
    }

    GL.End();
    GL.PopMatrix();

    if (mathCube != null)
    {
        DrawPowerups(mathCube.powerups, zPos);
        DrawObstacles(mathCube.obstacles, zPos);
        DrawEnemies(mathCube.enemies, zPos);
    }
}
    public Vector2[] GetCube(Vector2 pos)
    {
        Vector2[] square =
        {
            new Vector2( 1,  1),
            new Vector2(-1,  1),
            new Vector2(-1, -1),
            new Vector2( 1, -1)
        };

        for (int i = 0; i < 4; i++)
            square[i] = pos + square[i] * cubeSize;

        return square;
    }

    public Vector2[] GetPlatform(Vector2 pos, float width)
    {
        float half = width * 0.5f;

        Vector2[] square =
        {
            new Vector2( half, 0),
            new Vector2(-half, 0),
            new Vector2(-half, -platformHeight),
            new Vector2( half, -platformHeight)
        };

        for (int i = 0; i < 4; i++)
            square[i] += pos;

        return square;
    }

    public Vector2[] RenderSquare(Vector2[] square, float perspective)
    {
        Vector2[] output = new Vector2[square.Length];
        for (int i = 0; i < square.Length; i++)
        {
            output[i] = square[i] * perspective;

            int next = (i + 1) % square.Length;
            GL.Vertex(output[i]);
            GL.Vertex(square[next] * perspective);
        }
        return output;
    }

    public struct Bounds3D
    {
        public float minX, maxX;
        public float minY, maxY;
        public float minZ, maxZ;

        public bool Collide(Bounds3D other)
        {
            return !(maxX < other.minX || minX > other.maxX ||
                     maxY < other.minY || minY > other.maxY ||
                     maxZ < other.minZ || minZ > other.maxZ);
        }
    }

    public Bounds3D GetCubeDimensions(Vector2 pos, float z)
    {
        float half = cubeSize;
        return new Bounds3D
        {
            minX = pos.x - half,
            maxX = pos.x + half,
            minY = pos.y - half,
            maxY = pos.y + half,
            minZ = z - half,
            maxZ = z + half
        };
    }

    public Bounds3D GetCubeDimensions(Vector2 pos, float z, float width, float height)
    {
        return new Bounds3D
        {
            minX = pos.x - width / 2,
            maxX = pos.x + width / 2,
            minY = pos.y - height / 2,
            maxY = pos.y + height / 2,
            minZ = z - platformHeight / 2,
            maxZ = z + platformHeight / 2
        };
    }

    public void DrawFireballs(List<Vector2> fireballs, float zPos)
    {
        if (material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        material.SetPass(0);

        foreach (var f in fireballs)
        {
            Vector2[] square = GetCube(f);
            float frontZ = PerspectiveCamera.Instance.GetPerspective(zPos + cubeSize * 0.5f);
            var computedFront = RenderSquare(square, frontZ);

            for (int i = 0; i < 4; i++)
            {
                GL.Vertex(computedFront[i]);
                GL.Vertex(computedFront[(i + 1) % 4]);
            }
        }

        GL.End();
        GL.PopMatrix();
    }

    public void DrawPowerups(List<MathPhysicsCube.PowerupData> powerups, float zPos)
    {
        if (material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        material.SetPass(0);

        foreach (var pu in powerups)
        {
            if (!pu.active) continue;

            GL.Color(pu.type == MathPhysicsCube.PowerupType.ExtraLife ? Color.green :
                    pu.type == MathPhysicsCube.PowerupType.Invincibility ? Color.yellow :
                    Color.red);

            Vector2[] square = GetCube(pu.pos);
            float frontZ = 1f;
            for (int i = 0; i < 4; i++)
            {
                GL.Vertex(square[i]);
                GL.Vertex(square[(i + 1) % 4]);
            }
        }

        GL.End();
        GL.PopMatrix();
    }
    
    public void DrawObstacles(List<MathPhysicsCube.Obstacle> obstacles, float zPos)
    {
        if (material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        material.SetPass(0);

        foreach (var o in obstacles)
        {
            if (!o.active) continue;
            GL.Color(Color.gray);

            Vector2[] square =
            {
                new Vector2(o.pos.x + o.width/2, o.pos.y + o.height/2),
                new Vector2(o.pos.x - o.width/2, o.pos.y + o.height/2),
                new Vector2(o.pos.x - o.width/2, o.pos.y - o.height/2),
                new Vector2(o.pos.x + o.width/2, o.pos.y - o.height/2)
            };

            for (int i = 0; i < 4; i++)
            {
                GL.Vertex(square[i]);
                GL.Vertex(square[(i + 1) % 4]);
            }
        }

        GL.End();
        GL.PopMatrix();
    }
    public void DrawEnemies(List<MathPhysicsCube.EnemyData> enemies, float zPos)
    {
        if (material == null) return;

        GL.PushMatrix();
        GL.Begin(GL.LINES);
        material.SetPass(0);

        foreach (var e in enemies)
        {
            if (!e.active) continue;

            Vector2[] square = GetCube(e.pos);
            float frontZ = PerspectiveCamera.Instance.GetPerspective(zPos + cubeSize * 0.5f);
            var computed = RenderSquare(square, frontZ);

            for (int i = 0; i < 4; i++)
            {
                GL.Vertex(computed[i]);
                GL.Vertex(computed[(i + 1) % 4]);
            }
        }

        GL.End();
        GL.PopMatrix();
    }

    void UpdateCubePosFromCube()
    {
        if (mathCube != null)
            cubePos = mathCube.lineGen.cubePos;
    }

}
