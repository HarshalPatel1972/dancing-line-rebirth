using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class LanternRelay
{
    private Transform[] skinModels;
    private RenderTexture[] skinPreviews;
    private Transform[] lanternLinks;
    private Transform[] prismShards;
    private LineRenderer[] mantaWake;
    private Transform mantaLeft;
    private Transform mantaRight;
    private Transform prismCore;
    private Vector3[] sampledWake = new Vector3[48];
    private const float ClassicSize = 0.285f;
    private const float ClassicHalfSize = ClassicSize * 0.5f;
    private bool IsClassicLine => selectedLine == 3;
    private Mesh classicTrailMesh;
    private Transform classicTrail;
    private readonly List<Vector3> classicPath = new List<Vector3>();
    private readonly List<Vector3> classicVertices = new List<Vector3>();
    private readonly List<Vector3> classicNormals = new List<Vector3>();
    private readonly List<int> classicTriangles = new List<int>();

    private void BuildLineModels()
    {
        player.GetComponent<MeshRenderer>().enabled = false;
        player.localScale = Vector3.one;
        var frame = MakeMaterial(new Color(0.55f, 0.31f, 0.13f));
        var mantaBody = MakeMaterial(new Color(0.14f, 0.45f, 0.60f));
        var prismBody = MakeMaterial(new Color(0.52f, 0.32f, 0.82f));
        var classicBody = MakeMaterial(new Color(0.59f, 0.84f, 0.77f));
        var bodies = new[] { frame, mantaBody, prismBody, classicBody };
        skinModels = new Transform[SignalStyles.Length];
        for (int i = 0; i < skinModels.Length; i++)
            skinModels[i] = CreateSkinHead(i, player, bodies[i], true);
        classicTrailMesh = new Mesh { name = "Classic trail mesh" };
        classicTrailMesh.MarkDynamic();
        classicTrail = SkinMesh("Classic trail", transform, classicTrailMesh, classicBody);

        lanternLinks = new Transform[10];
        prismShards = new Transform[8];
        Mesh shardMesh = DiamondMesh(0.055f, 0.07f);
        for (int i = 0; i < lanternLinks.Length; i++)
        {
            lanternLinks[i] = SkinBlock("Linked lantern tail", transform, Vector3.zero,
                new Vector3(0.17f, 0.105f, 0.22f), i % 3 == 0 ? frame : styleTrails[0]);
        }
        for (int i = 0; i < prismShards.Length; i++)
            prismShards[i] = SkinMesh("Prism fragment", transform, shardMesh, styleTrails[2]);

        mantaWake = new LineRenderer[2];
        for (int i = 0; i < mantaWake.Length; i++)
        {
            var wake = MakePropRoot("Manta wake", transform).gameObject.AddComponent<LineRenderer>();
            wake.sharedMaterial = styleTrails[1];
            wake.widthMultiplier = SignalStyles[1].Width;
            wake.widthCurve = new AnimationCurve(new Keyframe(0f, 0.02f), new Keyframe(0.6f, 0.55f), new Keyframe(1f, 1f));
            wake.numCapVertices = 4;
            wake.shadowCastingMode = ShadowCastingMode.Off;
            mantaWake[i] = wake;
        }
        skinPreviews = CreateSkinPreviews(bodies);
    }

    private Transform CreateSkinHead(int style, Transform parent, Material body, bool live)
    {
        Transform root = MakePropRoot(SignalStyles[style].Name + " model", parent);
        Material core = styleHeads[style];
        if (style == 0)
        {
            SkinBlock("Lantern foot", root, new Vector3(0, -0.13f, 0), new Vector3(.32f, .075f, .32f), body);
            SkinBlock("Lantern glass", root, Vector3.zero, new Vector3(.19f, .23f, .19f), core);
            SkinBlock("Lantern crown", root, new Vector3(0, .135f, 0), new Vector3(.31f, .08f, .31f), body);
            SkinBlock("Lantern finial", root, new Vector3(0, .195f, 0), new Vector3(.10f, .055f, .10f), core);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                SkinBlock("Lantern frame", root, new Vector3(x * .115f, 0, z * .115f),
                    new Vector3(.036f, .27f, .036f), body);
        }
        else if (style == 1)
        {
            Transform hull = SkinMesh("Manta body", root, DiamondMesh(.17f, .076f), body);
            hull.localScale = new Vector3(1f, 1f, 1.65f);
            SkinBlock("Manta crest", root, new Vector3(0f, .078f, .092f), new Vector3(.10f, .037f, .13f), core);
            Transform left = CreateMantaFin(root, -1f, body, core);
            Transform right = CreateMantaFin(root, 1f, body, core);
            if (live)
            {
                mantaLeft = left;
                mantaRight = right;
            }
        }
        else if (style == 2)
        {
            Transform shell = SkinMesh("Cut crystal", root, DiamondMesh(.205f, .222f), body);
            shell.localRotation = Quaternion.Euler(0f, 22.5f, 0f);
            Transform glint = SkinMesh("Crystal crown", root, DiamondMesh(.098f, .105f), core);
            glint.localPosition = Vector3.up * .155f;
            if (live)
                prismCore = shell;
        }
        else
        {
            SkinBlock("Classic line body", root, Vector3.zero, Vector3.one * ClassicSize, body);
        }
        return root;
    }

    private Transform CreateMantaFin(Transform root, float side, Material body, Material stripe)
    {
        Transform pivot = MakePropRoot("Manta fin pivot", root);
        pivot.localPosition = new Vector3(side * .105f, 0, 0);
        var points = new Vector3[]
        {
            new Vector3(0, 0, .19f), new Vector3(side * .25f, -.012f, -.037f),
            new Vector3(side * .10f, .008f, -.23f), new Vector3(0, -.043f, -.095f)
        };
        int[] triangles = side > 0 ? new[] { 0, 1, 2, 0, 2, 3, 0, 3, 1, 1, 3, 2 } :
            new[] { 0, 2, 1, 0, 3, 2, 0, 1, 3, 1, 2, 3 };
        SkinMesh("Folded manta fin", pivot, Facets("Folded fin", points, triangles), body);
        Transform accent = SkinBlock("Manta fin edge", pivot, new Vector3(side * .17f, .018f, .038f),
            new Vector3(.16f, .022f, .032f), stripe);
        accent.localRotation = Quaternion.Euler(0f, side * 38f, 0f);
        return pivot;
    }

    private static Mesh DiamondMesh(float radius, float height)
    {
        var points = new Vector3[10];
        points[0] = Vector3.up * height;
        points[1] = Vector3.down * height;
        var triangles = new int[48];
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            points[i + 2] = new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
            int current = i + 2;
            int next = (i + 1) % 8 + 2;
            int face = i * 6;
            triangles[face] = 0;
            triangles[face + 1] = next;
            triangles[face + 2] = current;
            triangles[face + 3] = 1;
            triangles[face + 4] = current;
            triangles[face + 5] = next;
        }
        return Facets("Cut octagonal crystal", points, triangles);
    }

    private static Mesh Facets(string name, Vector3[] points, int[] faces)
    {
        var vertices = new Vector3[faces.Length];
        var triangles = new int[faces.Length];
        for (int i = 0; i < faces.Length; i++)
        {
            vertices[i] = points[faces[i]];
            triangles[i] = i;
        }
        var mesh = new Mesh { name = name, vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private static Transform SkinBlock(string label, Transform parent, Vector3 position, Vector3 size, Material material)
    {
        var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
        part.name = label;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = position;
        part.transform.localScale = size;
        part.GetComponent<MeshRenderer>().sharedMaterial = material;
        Destroy(part.GetComponent<Collider>());
        return part.transform;
    }

    private Transform SkinMesh(string label, Transform parent, Mesh mesh, Material material)
    {
        Transform part = MakePropRoot(label, parent);
        part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        part.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        return part;
    }

    private void SetLineModel()
    {
        for (int i = 0; i < skinModels.Length; i++)
        {
            skinModels[i].gameObject.SetActive(i == selectedLine);
            styleHeads[i].color = Color.Lerp(SignalStyles[i].Color, Color.white, 0.40f);
        }
        trail.enabled = selectedLine == 2;
        trail.sharedMaterial = styleTrails[selectedLine];
        trail.widthMultiplier = SignalStyles[selectedLine].Width;
        trail.widthCurve = new AnimationCurve(new Keyframe(0f, 0.04f), new Keyframe(0.55f, 0.56f), new Keyframe(1f, 1f));
        classicTrailMesh.Clear(false);
        classicTrail.gameObject.SetActive(IsClassicLine);
        if (selectedLine != 0)
        {
            foreach (Transform link in lanternLinks)
                link.gameObject.SetActive(false);
        }
        if (selectedLine != 2)
        {
            foreach (Transform shard in prismShards)
                shard.gameObject.SetActive(false);
        }
        foreach (LineRenderer wake in mantaWake)
            wake.enabled = selectedLine == 1;
        AnimateLineModel();
        UpdateLineWake();
    }

    private void AnimateLineModel()
    {
        if (skinModels == null)
            return;
        Quaternion forward = Quaternion.LookRotation(Directions[heading], Vector3.up);
        skinModels[selectedLine].rotation = forward;
        float time = Time.unscaledTime;
        if (selectedLine == 1)
        {
            float flap = 13f * Mathf.Sin(time * 8.4f);
            mantaLeft.localRotation = Quaternion.Euler(0f, 0f, -flap);
            mantaRight.localRotation = Quaternion.Euler(0f, 0f, flap);
        }
        if (selectedLine == 2)
            prismCore.localRotation = Quaternion.Euler(14f, 22.5f + time * 58f, 10f);
    }

    private void UpdateLineWake()
    {
        if (skinModels == null || IsClassicLine)
            return;
        int count = trail.positionCount;
        if (sampledWake.Length < count)
            sampledWake = new Vector3[Mathf.NextPowerOfTwo(count)];
        trail.GetPositions(sampledWake);
        if (selectedLine == 1)
        {
            for (int i = 0; i < mantaWake.Length; i++)
            {
                LineRenderer wake = mantaWake[i];
                wake.positionCount = count;
                for (int j = 0; j < count; j++)
                {
                    Vector3 direction = sampledWake[Mathf.Min(j + 1, count - 1)] - sampledWake[Mathf.Max(0, j - 1)];
                    Vector3 side = Vector3.Cross(Vector3.up, direction.normalized);
                    wake.SetPosition(j, sampledWake[j] + side * ((i == 0 ? -1 : 1) * 0.16f));
                }
            }
            return;
        }
        bool lantern = selectedLine == 0;
        Transform[] objects = lantern ? lanternLinks : prismShards;
        for (int i = 0; i < objects.Length; i++)
        {
            Transform piece = objects[i];
            bool found = SampleWake((i + 1) * (lantern ? 0.43f : 0.55f), count, out Vector3 position, out Vector3 direction);
            piece.gameObject.SetActive(found);
            if (!found)
                continue;
            if (lantern)
            {
                piece.position = position;
                piece.rotation = Quaternion.LookRotation(direction, Vector3.up);
            }
            else
            {
                Vector3 side = Vector3.Cross(Vector3.up, direction);
                piece.position = position + side * (i % 2 == 0 ? .16f : -.16f) + Vector3.up * (.04f + .012f * i);
                piece.rotation = Quaternion.Euler(15f * i, Time.unscaledTime * 110f + 37f * i, 12f * i);
            }
        }
    }

    private void DrawClassicLine(Vector3 end)
    {
        classicPath.Clear();
        foreach (Vector3 point in tailCorners)
            AddClassicPoint(point);
        // The last cap stays inside the matching cube as it rounds a corner.
        // Trimming back by half a cube dropped the new bend for a few frames.
        AddClassicPoint(end);

        classicTrailMesh.Clear(false);
        if (classicPath.Count < 2)
            return;

        classicVertices.Clear();
        classicNormals.Clear();
        classicTriangles.Clear();
        Vector3 top = Vector3.up * (HeadHeight + ClassicHalfSize);
        Vector3 down = Vector3.down * ClassicSize;
        Vector3 startSide = ClassicSide(0);
        for (int i = 0; i < classicPath.Count - 1; i++)
        {
            Vector3 endSide = ClassicSide(i + 1);
            Vector3 a = classicPath[i] + top - startSide;
            Vector3 b = classicPath[i] + top + startSide;
            Vector3 c = classicPath[i + 1] + top + endSide;
            Vector3 d = classicPath[i + 1] + top - endSide;
            AddClassicFace(a, d, c, b);
            AddClassicFace(a + down, b + down, c + down, d + down);
            AddClassicFace(a, a + down, d + down, d);
            AddClassicFace(b, c, c + down, b + down);
            if (i == 0)
                AddClassicFace(a, b, b + down, a + down);
            if (i == classicPath.Count - 2)
                AddClassicFace(c, d, d + down, c + down);
            startSide = endSide;
        }
        classicTrailMesh.SetVertices(classicVertices);
        classicTrailMesh.SetNormals(classicNormals);
        classicTrailMesh.SetTriangles(classicTriangles, 0);
    }

    private void AddClassicPoint(Vector3 point)
    {
        int last = classicPath.Count - 1;
        if (last >= 0 && (point - classicPath[last]).sqrMagnitude < 0.000001f)
            return;
        if (last >= 1)
        {
            Vector3 incoming = (classicPath[last] - classicPath[last - 1]).normalized;
            Vector3 outgoing = (point - classicPath[last]).normalized;
            if (Vector3.Dot(incoming, outgoing) > 0.99999f)
            {
                classicPath[last] = point;
                return;
            }
        }
        classicPath.Add(point);
    }

    private Vector3 ClassicSide(int point)
    {
        Vector3 previous = classicPath[Mathf.Max(0, point - 1)];
        Vector3 current = classicPath[point];
        Vector3 next = classicPath[Mathf.Min(classicPath.Count - 1, point + 1)];
        Vector3 incoming = Vector3.Cross(Vector3.up, current - previous).normalized;
        Vector3 outgoing = Vector3.Cross(Vector3.up, next - current).normalized;
        if (point == 0)
            return outgoing * ClassicHalfSize;
        if (point == classicPath.Count - 1)
            return incoming * ClassicHalfSize;
        // Keep the seam a half-width from both legs, including shallow joins.
        float alignment = Vector3.Dot(incoming, outgoing);
        return alignment < -0.5f ? incoming * ClassicHalfSize
            : (incoming + outgoing) * (ClassicHalfSize / (1f + alignment));
    }

    private void AddClassicFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int first = classicVertices.Count;
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        classicVertices.Add(a);
        classicVertices.Add(b);
        classicVertices.Add(c);
        classicVertices.Add(d);
        for (int i = 0; i < 4; i++)
            classicNormals.Add(normal);
        classicTriangles.Add(first);
        classicTriangles.Add(first + 1);
        classicTriangles.Add(first + 2);
        classicTriangles.Add(first);
        classicTriangles.Add(first + 2);
        classicTriangles.Add(first + 3);
    }

    private void OnDestroy()
    {
        if (classicTrailMesh != null)
            Destroy(classicTrailMesh);
        if (leftTurnDots != null)
            Destroy(leftTurnDots);
        if (rightTurnDots != null)
            Destroy(rightTurnDots);
        if (estuaryRockMesh != null)
            Destroy(estuaryRockMesh);
        if (auroraStoneMesh != null)
            Destroy(auroraStoneMesh);
        if (crownMark != null)
            Destroy(crownMark);
        if (coastArtwork != null && coastArtwork.hideFlags == HideFlags.DontSave)
            Destroy(coastArtwork);
        if (forgeArtwork != null && forgeArtwork.hideFlags == HideFlags.DontSave)
            Destroy(forgeArtwork);
        if (auroraArtwork != null && auroraArtwork.hideFlags == HideFlags.DontSave)
            Destroy(auroraArtwork);
        if (metroArtwork != null && metroArtwork.hideFlags == HideFlags.DontSave)
            Destroy(metroArtwork);
        if (ownedScore != null)
            Destroy(ownedScore);
        if (skinPreviews != null)
        {
            foreach (RenderTexture preview in skinPreviews)
            {
                if (preview != null)
                    Destroy(preview);
            }
        }
    }

    private bool SampleWake(float distance, int count, out Vector3 position, out Vector3 direction)
    {
        for (int i = count - 1; i > 0; i--)
        {
            Vector3 delta = sampledWake[i] - sampledWake[i - 1];
            float length = delta.magnitude;
            if (length >= distance)
            {
                direction = delta / length;
                position = sampledWake[i] - direction * distance;
                return true;
            }
            distance -= length;
        }
        position = default;
        direction = default;
        return false;
    }

    private RenderTexture[] CreateSkinPreviews(Material[] bodies)
    {
        var previews = new RenderTexture[bodies.Length];
        if (mobileLayout || SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            return previews;
        Transform room = MakePropRoot("Skin preview stage", transform);
        room.position = new Vector3(890f, 30f, 890f);
        Transform lens = MakePropRoot("Skin preview camera", room);
        lens.localPosition = new Vector3(1.6f, 1.35f, 1.65f);
        lens.LookAt(room.position);
        Camera camera = lens.gameObject.AddComponent<Camera>();
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 0.42f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.clear;
        for (int i = 0; i < previews.Length; i++)
        {
            Transform model = CreateSkinHead(i, room, bodies[i], false);
            previews[i] = new RenderTexture(192, 112, 16, RenderTextureFormat.ARGB32);
            camera.targetTexture = previews[i];
            camera.Render();
            model.gameObject.SetActive(false);
        }
        camera.targetTexture = null;
        Destroy(room.gameObject);
        return previews;
    }
}
