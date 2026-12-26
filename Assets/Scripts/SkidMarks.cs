using System.Collections.Generic;
using UnityEngine;

// Skid marks of the rear wheels after a hit: straight while the car brakes, otherwise a slalom.
// They follow the way of the wheels, so a lane change bends them. They lie on the road and move with it.
[DefaultExecutionOrder(1)] // after the road, so the marks start in its pixels
public class SkidMarks : MonoBehaviour
{
    [SerializeField] private GlobalSettings global;
    [SerializeField] private Transform map;
    [SerializeField] private Transform car; // turns during a lane change
    [SerializeField] private Animator bodyAnimator; // while it plays a hit, the tires have no grip
    [SerializeField] private CarSoundController engine;

    // The marks consist of rows with the height of one pixel of the road. See Tools/textures/skid_mark.py for the texture.
    private const float cell = 0.04f;
    private const int width = 5; // has to be odd to fit into the pixels of the road
    private const int stride = 8;
    private const int strengths = 4;
    private const int textureHeight = 64;

    private static readonly Vector3 rearAxle = new Vector3(0f, -1.3f, 0f);
    private const float halfTrack = 0.9f;
    private const float slalomWidth = 0.2f; // to each side
    private const float slalomLength = 2.2f; // short, because little of the road behind the car is visible
    private const float fadeInLength = 0.5f;
    private const float fadeOutDuration = 0.2f;

    private float axleX; // in the last frame
    private float axleY;
    private bool skidding;
    private bool straight;
    private float strength;
    private float startY; // where the rear axle was at the hit
    private int lastRow = int.MinValue;

    private Mesh mesh;
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<Vector2> uvs = new List<Vector2>();
    private readonly List<int> triangles = new List<int>();
    private static readonly int[] corners = { 0, 1, 2, 0, 2, 3 }; // two triangles per row

    void Start()
    {
        mesh = new Mesh();
        mesh.MarkDynamic();
        // A triangle without a size, so the shader is loaded before the first hit. Otherwise the Editor shows the first
        // marks in cyan while it compiles the shader, and other devices can stutter.
        mesh.SetVertices(new Vector3[3]);
        mesh.SetUVs(0, new Vector2[3]);
        mesh.SetTriangles(new[] { 0, 1, 2 }, 0);
        GetComponent<MeshFilter>().sharedMesh = mesh;
        axleX = car.TransformPoint(rearAxle).x;
        axleY = car.TransformPoint(rearAxle).y;
    }

    // after the lane change and the Animator
    void LateUpdate()
    {
        float distance = global.GetRoadSpeed() * Time.deltaTime;
        transform.Translate(Vector2.down * distance);
        float lastX = axleX;
        axleX = car.TransformPoint(rearAxle).x;

        bool hit = !bodyAnimator.GetCurrentAnimatorStateInfo(0).IsName("Idle");
        if (hit && !skidding)
            StartMarks();
        else if (strength > 0f && distance > 0f)
        {
            if (!hit)
                strength = Mathf.MoveTowards(strength, 0f, Time.deltaTime / fadeOutDuration);
            AddRows(lastX, distance);
            UpdateMesh();
        }
        skidding = hit;
    }

    private void StartMarks()
    {
        // old marks can still be visible, otherwise start again at the pixels of the road
        if (vertices.Count == 0 || lastRow * cell + transform.position.y < -32f)
        {
            vertices.Clear();
            uvs.Clear();
            triangles.Clear();
            lastRow = int.MinValue;
            transform.position = new Vector3(0f, map.position.y, transform.position.z);
        }

        straight = engine.IsBraking();
        strength = 1f;
        startY = axleY - transform.position.y;
    }

    // for the distance of this frame
    private void AddRows(float lastX, float distance)
    {
        float y = axleY - transform.position.y, lastY = y - distance;
        int first = Mathf.Max(lastRow + 1, Mathf.FloorToInt(lastY / cell));
        lastRow = Mathf.FloorToInt(y / cell);
        for (int row = first; row <= lastRow; row++)
        {
            float rowY = (row + 0.5f) * cell;
            float x = Mathf.Lerp(lastX, axleX, Mathf.InverseLerp(lastY, y, rowY));
            if (!straight)
                x += slalomWidth * Mathf.Sin((rowY - startY) / slalomLength * 2f * Mathf.PI);

            int level = Mathf.CeilToInt(Mathf.Min(strength, (rowY - startY) / fadeInLength) * strengths);
            if (level > 0)
            {
                AddRow(row, x - halfTrack, level, 0);
                AddRow(row, x + halfTrack, level, textureHeight / 2); // not the same rubber on both sides
            }
        }
    }

    private void AddRow(int row, float x, int level, int textureOffset)
    {
        float left = (Mathf.Round(x / cell) - width * 0.5f) * cell, bottom = row * cell;
        float u = (level - 1) / (float) strengths, uWidth = width / (float) (stride * strengths);
        float v = Mathf.Repeat(row + textureOffset, textureHeight) / textureHeight, vHeight = 1f / textureHeight;

        int start = vertices.Count;
        vertices.Add(new Vector3(left, bottom));
        vertices.Add(new Vector3(left, bottom + cell));
        vertices.Add(new Vector3(left + width * cell, bottom + cell));
        vertices.Add(new Vector3(left + width * cell, bottom));
        uvs.Add(new Vector2(u, v));
        uvs.Add(new Vector2(u, v + vHeight));
        uvs.Add(new Vector2(u + uWidth, v + vHeight));
        uvs.Add(new Vector2(u + uWidth, v));
        foreach (int corner in corners)
            triangles.Add(start + corner);
    }

    private void UpdateMesh()
    {
        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(triangles, 0); // also updates the bounds
    }
}
