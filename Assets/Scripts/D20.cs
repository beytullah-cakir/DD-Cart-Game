using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>A numbered icosahedron that tumbles and lands on a chosen face.</summary>
[ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class D20 : MonoBehaviour
{
    [SerializeField] float rollSeconds = 1.1f;
    [SerializeField] int spins = 3;
    [SerializeField] float throwHeight = 7;

    // Neighbours of each number on a standard d20 (opposite faces add up to 21).
    static readonly int[][] Neighbours =
    {
        null,
        new[] { 7, 13, 19 }, new[] { 12, 18, 20 }, new[] { 16, 17, 19 }, new[] { 11, 14, 18 }, new[] { 13, 15, 18 },
        new[] { 9, 14, 16 }, new[] { 1, 15, 17 }, new[] { 10, 16, 20 }, new[] { 6, 11, 19 }, new[] { 8, 12, 17 },
        new[] { 4, 9, 13 }, new[] { 2, 10, 15 }, new[] { 1, 5, 11 }, new[] { 4, 6, 20 }, new[] { 5, 7, 12 },
        new[] { 3, 6, 8 }, new[] { 3, 7, 10 }, new[] { 2, 4, 5 }, new[] { 1, 3, 9 }, new[] { 2, 8, 14 },
    };

    static Vector3[] corners; // 20 faces x 3 corners, clockwise seen from outside
    static int[] numbers;     // number printed on each face

    void OnEnable()
    {
        GetComponent<MeshFilter>().sharedMesh = BuildMesh();
        transform.localRotation = Facing(Battle.Faces);
    }

    /// <summary>Outward normal of the face that carries a number.</summary>
    public static Vector3 Normal(int number)
    {
        BuildFaces();
        int f = System.Array.IndexOf(numbers, number) * 3;
        return (corners[f] + corners[f + 1] + corners[f + 2]).normalized;
    }

    /// <summary>Rotation that shows a number upright to a camera looking along +Z.</summary>
    public static Quaternion Facing(int number)
    {
        var normal = Normal(number);
        int f = System.Array.IndexOf(numbers, number) * 3;
        var up = Vector3.ProjectOnPlane(corners[f], normal);
        return Quaternion.LookRotation(Vector3.back, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(normal, up));
    }

    /// <summary>Takes the die off the table until the next roll.</summary>
    public void Hide() => GetComponent<MeshRenderer>().enabled = false;

    /// <summary>Flies in from below, tumbles, then stops with the number facing the player.</summary>
    public IEnumerator RollTo(int number)
    {
        var from = transform.localRotation;
        var to = Facing(number);
        var axis = new Vector3(Random.Range(-1f, 1f), Random.value < .5f ? -1 : 1, Random.Range(-.4f, .4f)).normalized;
        var size = transform.localScale;
        var place = transform.localPosition;
        GetComponent<MeshRenderer>().enabled = true;
        for (float t = 0; t < 1; t += Time.deltaTime / rollSeconds)
        {
            float left = Mathf.Pow(1 - t, 3);
            transform.localRotation = Quaternion.AngleAxis(360 * spins * left, axis) * Quaternion.Slerp(to, from, left);
            transform.localScale = size * (1 + .22f * Mathf.Sin(t * Mathf.PI));
            transform.localPosition = place + Vector3.down * (throwHeight * left);
            yield return null;
        }
        transform.localRotation = to;
        transform.localScale = size;
        transform.localPosition = place;
    }

    static void BuildFaces()
    {
        if (corners != null) return;
        float g = (1 + Mathf.Sqrt(5)) / 2;
        var v = new[]
        {
            new Vector3(-1, g, 0), new Vector3(1, g, 0), new Vector3(-1, -g, 0), new Vector3(1, -g, 0),
            new Vector3(0, -1, g), new Vector3(0, 1, g), new Vector3(0, -1, -g), new Vector3(0, 1, -g),
            new Vector3(g, 0, -1), new Vector3(g, 0, 1), new Vector3(-g, 0, -1), new Vector3(-g, 0, 1),
        }.Select(p => p.normalized).ToArray();

        var found = new System.Collections.Generic.List<Vector3>();
        for (int a = 0; a < 12; a++)
            for (int b = a + 1; b < 12; b++)
                for (int c = b + 1; c < 12; c++)
                {
                    const float edge = 1.06f; // neighbouring corners are 1.0515 apart, others 1.70+
                    if (Vector3.Distance(v[a], v[b]) > edge || Vector3.Distance(v[b], v[c]) > edge || Vector3.Distance(v[a], v[c]) > edge) continue;
                    bool clockwise = Vector3.Dot(Vector3.Cross(v[b] - v[a], v[c] - v[a]), v[a]) > 0;
                    found.AddRange(clockwise ? new[] { v[a], v[b], v[c] } : new[] { v[a], v[c], v[b] });
                }
        var all = found.ToArray();
        numbers = new int[20];
        Assign(all, 0, new bool[21]);
        corners = all;
    }

    // Backtracking: give every face a number so that touching faces match the standard layout.
    static bool Assign(Vector3[] all, int face, bool[] used)
    {
        if (face == 20) return true;
        for (int n = 20; n > 0; n--)
        {
            if (used[n]) continue;
            bool fits = true;
            for (int other = 0; other < face && fits; other++)
            {
                int shared = 0;
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                        if (all[face * 3 + i] == all[other * 3 + j]) shared++;
                fits = shared == 2 == Neighbours[n].Contains(numbers[other]);
            }
            if (!fits) continue;
            used[n] = true;
            numbers[face] = n;
            if (Assign(all, face + 1, used)) return true;
            used[n] = false;
        }
        return false;
    }

    static Mesh BuildMesh()
    {
        BuildFaces();
        var uv = new Vector2[60];
        for (int f = 0; f < 20; f++)
        {
            // D20Faces.png is a 5x4 grid of 400 px cells, number 1 at the top left.
            int col = (numbers[f] - 1) % 5, row = (numbers[f] - 1) / 5;
            Vector2 At(float x, float y) => new Vector2((col * 400 + x) / 2000, 1 - (row * 400 + y) / 1600);
            uv[f * 3] = At(200, 28);
            uv[f * 3 + 1] = At(366, 316);
            uv[f * 3 + 2] = At(34, 316);
        }
        var mesh = new Mesh
        {
            name = "D20",
            hideFlags = HideFlags.HideAndDontSave,
            vertices = corners,
            uv = uv,
            triangles = Enumerable.Range(0, 60).ToArray(),
        };
        mesh.RecalculateNormals();
        return mesh;
    }
}
