using UnityEngine;

public sealed partial class LanternRelay
{
    private const float WaterHeight = -4.7f;
    private const float RoadSeamTolerance = 0.002f;
    private static readonly Vector3 DesktopCameraOffset = new Vector3(-8.1f, 15.0f, -11.3f);
    private static readonly Vector3 MobileCameraOffset = new Vector3(-8.1f, 17.0f, -11.3f);
    private static readonly Vector3 ForgeCameraOffset = new Vector3(-7.2f, 22.5f, -10.6f);
    private static readonly Quaternion DesktopCameraRotation = Quaternion.LookRotation(-DesktopCameraOffset, Vector3.up);
    private static readonly Quaternion MobileCameraRotation = Quaternion.LookRotation(-MobileCameraOffset, Vector3.up);
    private static readonly Quaternion ForgeCameraRotation = Quaternion.LookRotation(-ForgeCameraOffset, Vector3.up);
    private Vector3 TideglassCameraOffset => IsAurora && !mobileLayout ? AuroraCameraOffset :
        IsSunforge ? ForgeCameraOffset : mobileLayout ? MobileCameraOffset : DesktopCameraOffset;
    private Quaternion TideglassCameraRotation => IsAurora && !mobileLayout ? AuroraCameraRotation :
        IsSunforge ? ForgeCameraRotation : mobileLayout ? MobileCameraRotation : DesktopCameraRotation;
    private Material waterHighlights;
    private Material channelLamps;
    private const double DropLockCue = 41.727d;
    private const double DropCue = 43.017d;
    private readonly Transform[] dropLockDoors = new Transform[2];
    private readonly Transform[] dropSuspension = new Transform[6];
    private Material dropLamps;
    private Mesh estuaryRockMesh;

    private readonly struct RoadSurface
    {
        private readonly Rect bounds;
        private readonly Vector3 start;
        private readonly Vector3 axis;
        private readonly float inverseLengthSquared;
        private readonly float heightChange;
        private readonly float radius;

        public readonly int Segment;

        public RoadSurface(Rect bounds, Vector3 start, Vector3 end, int segment, float radius = 0f)
        {
            this.bounds = bounds;
            this.start = start;
            axis = new Vector3(end.x - start.x, 0f, end.z - start.z);
            inverseLengthSquared = axis.sqrMagnitude > 0f ? 1f / axis.sqrMagnitude : 0f;
            heightChange = end.y - start.y;
            this.radius = radius;
            Segment = segment;
        }

        public bool TryHeight(Vector3 position, out float height)
        {
            height = start.y;
            if (position.x < bounds.xMin - RoadSeamTolerance || position.x > bounds.xMax + RoadSeamTolerance ||
                position.z < bounds.yMin - RoadSeamTolerance || position.z > bounds.yMax + RoadSeamTolerance)
                return false;
            if (radius > 0f && new Vector2(position.x - start.x, position.z - start.z).sqrMagnitude >
                (radius + RoadSeamTolerance) * (radius + RoadSeamTolerance))
                return false;
            float fraction = Mathf.Clamp01(Vector3.Dot(position - start, axis) * inverseLengthSquared);
            height += heightChange * fraction;
            return true;
        }
    }

    private bool TryRoadHeight(Vector3 position, out float height, bool visibleOnly = false)
    {
        foreach (RoadSurface surface in road)
        {
            if ((!visibleOnly || courseGroups[surface.Segment].gameObject.activeSelf) &&
                surface.TryHeight(position, out height))
                return true;
        }
        height = 0f;
        return false;
    }

    private float LandingWidth(int point)
    {
        if (point == 0)
            return 3.4f;
        if (point == points.Length - 1)
            return 9.6f;
        float width = Mathf.Max(RouteWidth(point - 1), RouteWidth(point));
        return point % 17 == 0 ? Mathf.Max(width, 1.95f) : width;
    }

    private void BuildTideglassDeck()
    {
        Material[] decks =
        {
            MakeMaterial(new Color(0.13f, 0.34f, 0.40f)),
            MakeMaterial(new Color(0.30f, 0.28f, 0.40f)),
            MakeMaterial(new Color(0.24f, 0.23f, 0.43f))
        };
        Material[] rims =
        {
            MakeMaterial(new Color(0.38f, 0.74f, 0.79f)),
            MakeMaterial(new Color(0.79f, 0.66f, 0.55f)),
            MakeMaterial(new Color(0.73f, 0.70f, 0.96f))
        };
        Material footing = MakeMaterial(new Color(0.13f, 0.23f, 0.29f));
        channelLamps = MakeMaterial(new Color(0.28f, 0.63f, 0.62f), true);
        for (int i = 0; i < points.Length; i++)
        {
            geometryParent = CourseRoadParent(i);
            Vector3 landing = points[i];
            float width = LandingWidth(i);
            double time = i == 0 ? 0 : LayoutMarks[Mathf.Min(i - 1, LayoutMarks.Length - 1)];
            int section = time < TideglassChart.CheckpointLayoutMarks[0] ? 0 :
                time < TideglassChart.CheckpointLayoutMarks[1] ? 1 : 2;
            float deckDepth = section == 1 ? 0.46f : section == 2 ? 0.26f : 0.34f;
            Block("Level landing", landing - Vector3.up * (deckDepth * 0.5f),
                new Vector3(width, deckDepth, width), decks[section]);
            Block("Landing fascia", landing - Vector3.up * (deckDepth + 0.065f),
                new Vector3(width * 0.94f, 0.13f, width * 0.94f), rims[section]);
            road.Add(new RoadSurface(Footprint(landing, width, width), landing, landing, i));

            if (section != 0 || i % 3 == 0)
                BuildPier(landing, Mathf.Min(width * 0.52f, 1.15f), footing, rims[section], deckDepth);
            if (i == points.Length - 1)
                continue;

            Vector3 direction = Directions[TideglassChart.Headings[i]];
            Vector3 start = landing + direction * (width * 0.5f);
            Vector3 end = points[i + 1] - direction * (LandingWidth(i + 1) * 0.5f);
            float length = Vector3.Dot(end - start, direction);
            float lane = TideglassChart.WidthForSegment(i);
            Slab("Inclined deck", start, end, lane, deckDepth, decks[section]);
            Vector3 center = (start + end) * 0.5f;
            Rect footprint = direction.x == 0 ? Footprint(center, lane, length) : Footprint(center, length, lane);
            road.Add(new RoadSurface(footprint, start, end, i));

            Vector3 side = Vector3.Cross(Vector3.up, direction) * (lane * 0.5f - 0.045f);
            const float rimHeight = 0.009f;
            Vector3 lift = Vector3.up * rimHeight;
            Slab("Left edge inlay", start - side + lift, end - side + lift, 0.055f, 0.015f, rims[section]);
            Slab("Right edge inlay", start + side + lift, end + side + lift, 0.055f, 0.015f, rims[section]);
            if (section == 2 && i % 3 == 0)
            {
                Vector3 lightStart = Vector3.Lerp(start, end, 0.29f) + lift * 1.7f;
                Vector3 lightEnd = Vector3.Lerp(start, end, 0.66f) + lift * 1.7f;
                Slab("Port channel light", lightStart - side, lightEnd - side, 0.052f, 0.018f, channelLamps);
                Slab("Starboard channel light", lightStart + side, lightEnd + side, 0.052f, 0.018f, channelLamps);
            }
            if (length > 8f)
                BuildPier(center, lane * 0.54f, footing, rims[section], deckDepth);
        }
        geometryParent = null;
    }

    private MeshRenderer Slab(string label, Vector3 start, Vector3 end, float width, float depth, Material material)
    {
        Vector3 axis = end - start;
        axis.y = 0;
        Vector3 side = Vector3.Cross(Vector3.up, axis.normalized) * (width * 0.5f);
        Vector3 a = start - side;
        Vector3 b = start + side;
        Vector3 c = end + side;
        Vector3 d = end - side;
        Vector3 down = Vector3.down * depth;
        Vector3 e = a + down;
        Vector3 f = b + down;
        Vector3 g = c + down;
        Vector3 h = d + down;
        var vertices = new Vector3[]
        {
            a, d, c, b, e, f, g, h, a, b, f, e,
            b, c, g, f, c, d, h, g, d, a, e, h
        };
        var indices = new int[36];
        for (int face = 0; face < 6; face++)
        {
            int vertex = face * 4;
            int index = face * 6;
            indices[index] = vertex;
            indices[index + 1] = vertex + 1;
            indices[index + 2] = vertex + 2;
            indices[index + 3] = vertex;
            indices[index + 4] = vertex + 2;
            indices[index + 5] = vertex + 3;
        }
        var mesh = new Mesh { name = label, vertices = vertices, triangles = indices };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        var slab = new GameObject(label);
        slab.transform.SetParent(geometryParent != null ? geometryParent : transform, false);
        slab.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer renderer = slab.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    private void BuildPier(Vector3 top, float width, Material stone, Material rim, float deckDepth = 0.34f)
    {
        float crown = top.y - deckDepth - 0.17f;
        float height = crown - WaterHeight;
        Vector3 baseCenter = new Vector3(top.x, WaterHeight + 0.16f, top.z);
        Block("Pier foot", baseCenter, new Vector3(width * 1.85f, 0.32f, width * 1.85f), stone);
        Block("Pier shaft", new Vector3(top.x, WaterHeight + height * 0.5f, top.z),
            new Vector3(width, height, width), stone);
        Block("Pier cap", top - Vector3.up * (deckDepth + 0.09f), new Vector3(width * 1.45f, 0.20f, width * 1.45f), rim);
    }

    private void BuildEstuary()
    {
        var water = MakeMaterial(new Color(0.037f, 0.092f, 0.145f), true);
        waterHighlights = MakeMaterial(new Color(0.105f, 0.24f, 0.30f), true);
        var stone = MakeMaterial(new Color(0.14f, 0.24f, 0.29f));
        var glass = MakeMaterial(new Color(0.23f, 0.52f, 0.47f));
        var brass = MakeMaterial(new Color(0.60f, 0.45f, 0.27f));
        Vector3 minimum = points[0];
        Vector3 maximum = points[0];
        foreach (Vector3 point in points)
        {
            minimum = Vector3.Min(minimum, point);
            maximum = Vector3.Max(maximum, point);
        }
        Vector3 center = (minimum + maximum) * 0.5f;
        center.y = WaterHeight - 0.06f;
        Block("Estuary water", center, new Vector3(maximum.x - minimum.x + 92f, 0.1f, maximum.z - minimum.z + 92f), water);
        BuildEstuaryShoreline();

        var random = new System.Random(381);
        waterCurrent = MakePropRoot("Water current", transform);
        geometryParent = waterCurrent;
        for (int i = 0; i < 210; i++)
        {
            Vector3 bank = points[random.Next(points.Length)];
            float x = bank.x + Mathf.Lerp(-11f, 11f, (float)random.NextDouble());
            float z = bank.z + Mathf.Lerp(-9f, 9f, (float)random.NextDouble());
            float length = 0.45f + (float)random.NextDouble() * 1.8f;
            Block("Water glint", new Vector3(x, WaterHeight + 0.002f, z),
                new Vector3(length, 0.012f, 0.042f), waterHighlights);
        }

        for (int i = 3; i < points.Length - 2; i += 4)
        {
            geometryParent = courseGroups[i];
            Vector3 landmark = points[i];
            Vector3 away = Vector3.Cross(Vector3.up, Directions[TideglassChart.Headings[i]]) * (i % 3 == 0 ? -1 : 1);
            landmark += away * (4.6f + (float)random.NextDouble() * 1.8f);
            landmark.y = WaterHeight + 0.52f;
            var island = Block("Tidal outcrop", landmark, new Vector3(3.6f, 1.3f, 2.5f), stone);
            island.Rotate(0, random.Next(90), 0);
            if (LayoutMarks[i - 1] < TideglassChart.CheckpointLayoutMarks[0])
            {
                for (int post = -1; post <= 1; post++)
                {
                    Vector3 piling = landmark + new Vector3(post * 0.75f, 0.8f, 0);
                    Block("Harbor piling", piling, new Vector3(0.25f, 1.6f, 0.25f), brass);
                    if (post == 0)
                        Block("Harbor lamp", piling + Vector3.up * 0.84f, new Vector3(0.22f, 0.15f, 0.22f), gold);
                }
            }
            else
            {
                for (int shard = 0; shard < 3; shard++)
                {
                    float height = 1.2f + (float)random.NextDouble() * 2.7f;
                    Vector3 basePosition = landmark + new Vector3(shard * 0.73f - 0.74f, 0.4f, 0);
                    Transform crystal = Block("Sea-glass fin", basePosition + Vector3.up * (height * 0.5f),
                        new Vector3(0.34f, height, 0.51f), glass);
                    crystal.Rotate(11f + 4f * shard, 17f + 19f * shard, shard * 13f - 15f);
                    movingFins.Add(new MovingFin(crystal, crystal.localRotation, i + shard * 0.8f));
                }
            }
        }

        BuildLockGate(TideglassChart.SegmentAt(20.60), stone, brass, gold);
        BuildLockGate(TideglassChart.SegmentAt(42.30), stone, glass, teal);
        BuildDropSetPiece();
        BuildTurnGuides();
        BuildTidalFerries(stone, brass);

        geometryParent = courseGroups[0];
        Vector3 launch = points[0];
        Block("Transmitter inlay", launch + Vector3.up * 0.018f, new Vector3(1.74f, 0.04f, 1.74f), brass);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 station = launch + new Vector3(1.29f * side, 0f, -0.57f);
            Block("Transmitter base", station + Vector3.up * 0.15f, new Vector3(0.45f, 0.30f, 0.55f), stone);
            Block("Transmitter coil", station + Vector3.up * 0.46f, new Vector3(0.25f, 0.45f, 0.25f), glass);
            Block("Transmitter lamp", station + Vector3.up * 0.75f, new Vector3(0.22f, 0.12f, 0.22f), gold);
        }
        launchRing = WaterRing("Transmitter pulse", teal, launch + Vector3.up * 0.064f);

        geometryParent = courseGroups[courseGroups.Length - 1];
        Vector3 finish = points[points.Length - 1];
        Vector3 approach = Directions[TideglassChart.Headings[TideglassChart.Headings.Length - 1]];
        Vector3 finalRight = Vector3.Cross(Vector3.up, approach);
        arrivalSocket = finish + approach * 1.62f;
        Quaternion gateFacing = Quaternion.LookRotation(approach);
        Transform receivingRail = Block("Receiver inlay", arrivalSocket + Vector3.up * 0.014f,
            new Vector3(2.7f, 0.031f, 3.0f), brass);
        receivingRail.rotation = gateFacing;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 gate = finish + finalRight * (3.66f * side);
            Block("Finish tower plinth", gate + Vector3.up * 0.18f, new Vector3(0.70f, 0.36f, 0.70f), brass);
            Block("Finish tower", gate + Vector3.up * 1.58f, new Vector3(0.40f, 2.72f, 0.40f), stone);
            Transform light = Block("Finish lantern", gate + Vector3.up * 3.03f,
                new Vector3(0.43f, 0.53f, 0.43f), teal);
            light.Rotate(0, 45f, 0);
            Vector3 railStart = finish - approach * 2.7f + finalRight * (0.94f * side) + Vector3.up * 0.036f;
            Vector3 railEnd = arrivalSocket + finalRight * (0.94f * side) + Vector3.up * 0.036f;
            Slab("Signal conductor", railStart, railEnd, 0.09f, 0.03f, teal);
            var dais = Block("Observatory rail", finish + finalRight * (4.23f * side) - approach * 0.6f - Vector3.up * 0.065f,
                new Vector3(0.47f, 0.40f, 6.85f), stone);
            dais.rotation = gateFacing;
        }
        Transform beacon = Block("Receiver prism", arrivalSocket + Vector3.up * 1.62f,
            new Vector3(0.78f, 0.78f, 0.78f), glass);
        beacon.rotation = Quaternion.Euler(45f, 24f, 45f);
        arrivalBeam = Block("Beacon beam", arrivalSocket + Vector3.up * 2.6f, Vector3.one * 0.10f, teal);
        arrivalRing = WaterRing("Receiver pulse", teal, arrivalSocket + Vector3.up * 0.075f);
        geometryParent = null;
        splashRing = WaterRing("Fall ripple", ivory, Vector3.zero);
    }

    private void BuildEstuaryShoreline()
    {
        Material shadow = MakeMaterial(new Color(0.026f, 0.067f, 0.106f), true);
        Material rock = MakeMaterial(new Color(0.13f, 0.23f, 0.30f));
        Material shelf = MakeMaterial(new Color(0.075f, 0.15f, 0.21f));
        Material reflection = MakeMaterial(new Color(0.079f, 0.17f, 0.23f), true);
        for (int segment = 0; segment < points.Length - 1; segment++)
        {
            geometryParent = CourseRoadParent(segment);
            Vector3 start = points[segment];
            Vector3 end = points[segment + 1];
            Vector3 axis = Directions[TideglassChart.Headings[segment]];
            Vector3 center = (start + end) * 0.5f + new Vector3(0.33f, 0f, -0.28f);
            center.y = WaterHeight - 0.006f;
            float length = Vector3.Dot(end - start, axis);
            Block("Deck shadow on water", center, new Vector3(1.40f, 0.004f, length + 1.40f), shadow).rotation = Quaternion.LookRotation(axis);
        }
        geometryParent = null;

        var vertices = new Vector3[16];
        var triangles = new System.Collections.Generic.List<int>();
        for (int i = 0; i < 8; i++)
        {
            float angle = i * Mathf.PI / 4f;
            Vector3 edge = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i] = edge;
            vertices[i + 8] = edge * (i % 3 == 0 ? 0.46f : 0.71f) + Vector3.up * (i % 2 == 0 ? 1f : 0.78f);
            int next = (i + 1) % 8;
            triangles.AddRange(new[] { i, i + 8, next + 8, i, next + 8, next });
            if (i > 0 && i < 7)
                triangles.AddRange(new[] { 8, i + 9, i + 8 });
        }
        estuaryRockMesh = Facets("Faceted estuary rock", vertices, triangles.ToArray());

        var random = new System.Random(726);
        for (int i = 6; i < points.Length - 5; i += 9)
        {
            Transform shore = MakePropRoot("Low estuary shoal", courseGroups[i]);
            Vector3 axis = Directions[TideglassChart.Headings[i]];
            Vector3 side = Vector3.Cross(Vector3.up, axis) * (i % 2 == 0 ? 1f : -1f);
            Vector3 bank = points[i] + side * (8f + (float)random.NextDouble() * 3f);
            bank.y = WaterHeight - 0.035f;
            Transform baseRock = SkinMesh("Waterline shelf", shore, estuaryRockMesh, shelf);
            baseRock.localPosition = bank;
            baseRock.localScale = new Vector3(4.15f, 0.24f, 2.65f);
            for (int j = -1; j <= 1; j++)
            {
                Transform stack = SkinMesh("Basalt outcrop", shore, estuaryRockMesh, rock);
                stack.localPosition = bank + axis * (j * 1.56f) + Vector3.up * 0.10f;
                stack.localScale = new Vector3(1.50f, 0.67f + (float)random.NextDouble() * 1.15f, 1.42f);
                stack.localRotation = Quaternion.Euler(0f, random.Next(90), 0f);
                Vector3 strip = bank - side * (2.65f + (j + 1) * 0.23f) + axis * (j * 0.36f);
                strip.y = WaterHeight + 0.004f;
                SkinBlock("Broken shoal reflection", shore, strip, new Vector3(1.88f - Mathf.Abs(j) * 0.41f, 0.007f, 0.036f), reflection);
            }
        }
    }

    private void AnimateEstuary()
    {
        // Only scenery reacts to the sound. The road and input use world geometry.
        double seconds = audioSource.isPlaying
            ? (double)audioSource.timeSamples / music.frequency - scoreLead
            : Time.unscaledTimeAsDouble;
        float tide = 0.5f + 0.5f * Mathf.Sin((float)seconds * 1.28f);
        float pulse = 0.5f + 0.5f * Mathf.Cos(((float)seconds - 1.99f) * (2f * Mathf.PI / 0.6415f));
        waterHighlights.color = Color.Lerp(new Color(0.076f, 0.20f, 0.245f), new Color(0.125f, 0.292f, 0.323f), tide);
        channelLamps.color = Color.Lerp(new Color(0.24f, 0.54f, 0.61f), new Color(0.48f, 0.85f, 0.79f), pulse * pulse);
        double scoreTime = audioSource.isPlaying ? seconds : runOffset;
        AnimateDropSetPiece(scoreTime);
        ExpireTurnFeedback();
        AnimateTidalProps();
    }

    private void BuildDropSetPiece()
    {
        var steel = MakeMaterial(new Color(0.11f, 0.20f, 0.26f));
        var copper = MakeMaterial(new Color(0.60f, 0.32f, 0.18f));
        dropLamps = MakeMaterial(new Color(0.16f, 0.20f, 0.22f), true);
        int lockSpan = TideglassChart.SegmentAt(42.30d);
        int firstSpan = TideglassChart.SegmentAt(DropCue);
        Vector3 lockAxis = Directions[TideglassChart.Headings[lockSpan]];
        Vector3 lockSide = Vector3.Cross(Vector3.up, lockAxis);
        Vector3 threshold = (points[lockSpan] + points[lockSpan + 1]) * 0.5f;
        TryRoadHeight(threshold, out threshold.y);
        for (int i = 0; i < dropLockDoors.Length; i++)
        {
            int sign = i * 2 - 1;
            Transform pivot = MakePropRoot("Floodgate hinge", courseGroups[lockSpan]);
            pivot.position = threshold + lockSide * (sign * 2.15f);
            SkinBlock("Floodgate leaf", pivot, new Vector3(-sign * 0.99f, 0.74f, 0f), new Vector3(1.98f, 1.50f, 0.18f), steel);
            SkinBlock("Floodgate cap", pivot, new Vector3(-sign * 0.99f, 1.46f, 0f), new Vector3(1.98f, 0.14f, 0.23f), copper);
            SkinBlock("Floodgate lamp", pivot, new Vector3(-sign * 1.65f, 1.61f, 0f), new Vector3(0.16f, 0.18f, 0.19f), dropLamps);
            dropLockDoors[i] = pivot;
        }

        for (int i = 0; i < dropSuspension.Length; i++)
        {
            int segment = firstSpan + i;
            Vector3 axis = Directions[TideglassChart.Headings[segment]];
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            Vector3 start = points[segment];
            Vector3 end = points[segment + 1];
            Vector3 middle = (start + end) * 0.5f;
            TryRoadHeight(middle, out middle.y);
            float edge = TideglassChart.WidthForSegment(segment) * 0.5f;
            Transform frame = MakePropRoot("Suspended chicane", CourseRoadParent(segment));
            dropSuspension[i] = frame;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 post = middle + side * (sign * (edge + 1.02f));
                SkinBlock("Suspension post", frame, post + Vector3.up * 0.59f, new Vector3(0.19f, 2.55f, 0.19f), steel);
                SkinBlock("Suspension lamp", frame, post + Vector3.up * 1.88f, new Vector3(0.21f, 0.16f, 0.21f), dropLamps);
                Vector3 rail = side * (sign * (edge - 0.045f));
                Vector3 insetStart = Vector3.Lerp(start, end, 0.30f) + rail + Vector3.up * 0.095f;
                Vector3 insetEnd = Vector3.Lerp(start, end, 0.70f) + rail + Vector3.up * 0.095f;
                Vector3 anchor = post + Vector3.up * 1.60f;
                BuildDropStrut(frame, anchor, insetStart, copper, 0.048f);
                BuildDropStrut(frame, anchor, insetEnd, copper, 0.048f);
                BuildDropStrut(frame, insetStart, insetEnd, dropLamps, 0.052f);
            }
        }
    }

    private static void BuildDropStrut(Transform frame, Vector3 start, Vector3 end, Material surface, float width)
    {
        Vector3 direction = end - start;
        Transform strut = SkinBlock("Suspension stay", frame, (start + end) * 0.5f, new Vector3(width, direction.magnitude, width), surface);
        strut.rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
    }

    private void AnimateDropSetPiece(double time)
    {
        float opening = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.70f, (float)(time - DropLockCue)));
        int lockSpan = TideglassChart.SegmentAt(42.30d);
        Quaternion facing = Quaternion.LookRotation(Directions[TideglassChart.Headings[lockSpan]]);
        for (int i = 0; i < dropLockDoors.Length; i++)
            dropLockDoors[i].rotation = facing * Quaternion.Euler(0f, (i * 2 - 1) * 86f * opening, 0f);

        float age = (float)(time - DropCue);
        for (int i = 0; i < dropSuspension.Length; i++)
        {
            float reveal = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(i * 0.07f, 0.34f + i * 0.07f, age));
            dropSuspension[i].localPosition = Vector3.down * ((1f - reveal) * 0.65f);
        }
        float flash = age < 0f ? 0f : Mathf.Exp(-age * 4.5f);
        dropLamps.color = age < 0f ? new Color(0.18f, 0.25f, 0.29f)
            : Color.Lerp(new Color(0.25f, 0.77f, 0.84f), new Color(1f, 0.85f, 0.57f), flash);
    }

    private void BuildLockGate(int segment, Material stone, Material frame, Material lamp)
    {
        geometryParent = courseGroups[segment];
        Vector3 axis = Directions[TideglassChart.Headings[segment]];
        Vector3 side = Vector3.Cross(Vector3.up, axis);
        Vector3 center = (points[segment] + points[segment + 1]) * 0.5f;
        TryRoadHeight(center, out center.y);
        float height = center.y - WaterHeight + 0.66f;
        Quaternion rotation = Quaternion.LookRotation(axis);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Vector3 basePosition = center + side * (sign * 2.22f);
            basePosition.y = WaterHeight;
            Block("Lock tower", basePosition + Vector3.up * (height * 0.5f),
                new Vector3(0.94f, height, 0.94f), stone);
            Vector3 crown = basePosition + Vector3.up * height;
            Block("Lock coping", crown + Vector3.up * 0.08f, new Vector3(1.18f, 0.19f, 1.18f), frame);
            Transform lampSet = Block("Lock signal", crown + Vector3.up * 0.31f,
                new Vector3(0.23f, 0.33f, 0.23f), lamp);
            lampSet.Rotate(0f, 45f, 0f);
        }
        for (int i = -4; i <= 4; i++)
        {
            Vector3 blade = center + side * (i * 0.42f);
            blade.y = (WaterHeight + center.y - 0.92f) * 0.5f;
            Transform vane = Block("Sluice vane", blade,
                new Vector3(0.18f, center.y - WaterHeight - 0.92f, 0.40f), stone);
            vane.rotation = rotation;
            movingGates.Add(new MovingGate(vane, vane.localPosition, LayoutMarks[segment - 1], i));
        }
        Vector3 crosspiece = center - Vector3.up * 0.99f;
        Block("Sluice crossbeam", crosspiece, new Vector3(4.4f, 0.21f, 0.38f), frame).rotation = rotation;
        BuildTidalWheel(segment, center, axis, side, stone, frame);
    }
}
