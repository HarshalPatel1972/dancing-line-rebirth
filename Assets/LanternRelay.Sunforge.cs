using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay
{
    private const float ForgeFloor = -0.54f;
    private const float ForgeTransferRadius = 1.82f;
    private const int ForgeTunnelEntranceNode = 84;
    private const float ForgeTunnelLength = 32f;
    private static readonly Vector3 ForgeTunnelAxis = new Vector3(1f, 0f, 1f).normalized;
    private static readonly int[] ForgeTransferNodes = { 7, 23, 42, 58, 84, 112, 129, 142 };
    private Material forgeHeat;
    private Material forgeCoolant;
    private Transform forgeReceiver;
    private readonly List<Transform> forgePresses = new List<Transform>();
    private readonly List<Transform> forgeOptics = new List<Transform>();
    private readonly List<Transform> forgeBlades = new List<Transform>();
    private readonly List<Transform> forgeTurntables = new List<Transform>();
    private readonly List<Material> forgeTunnelLights = new List<Material>();
    private bool forgeTunnelProjection;

    private Vector3 ForgeTunnelEntrance => points[ForgeTunnelEntranceNode];

    private bool InForgeTunnelFootprint(Vector3 position, float clearance)
    {
        Vector3 delta = position - ForgeTunnelEntrance;
        float depth = Vector3.Dot(delta, ForgeTunnelAxis);
        float lateral = Vector3.Dot(delta, Vector3.Cross(Vector3.up, ForgeTunnelAxis));
        return depth > -clearance && depth < ForgeTunnelLength + clearance &&
            Mathf.Abs(lateral) < 8.6f + clearance;
    }

    private static bool IsForgeTransfer(int node) => System.Array.IndexOf(ForgeTransferNodes, node) >= 0;

    private bool OnForgeTransfer()
    {
        foreach (int index in ForgeTransferNodes)
        {
            Vector3 delta = points[index] - roadPosition;
            if (delta.x * delta.x + delta.z * delta.z < ForgeTransferRadius * ForgeTransferRadius)
                return true;
        }
        return false;
    }

    private float ForgeNodeWidth(int index)
    {
        if (index == 0)
            return 2.6f;
        if (index == points.Length - 1)
            return 7.0f;
        if (IsForgeTransfer(index))
            return ForgeTransferRadius * 2f;
        return Mathf.Max(RouteWidth(index - 1), RouteWidth(index)) + 0.035f;
    }

    private void BuildSunforgeDeck()
    {
        Material porcelain = MakeMaterial(new Color(0.84f, 0.74f, 0.55f));
        Material roseGlass = MakeMaterial(new Color(0.69f, 0.22f, 0.30f));
        Material mintGlass = MakeMaterial(new Color(0.30f, 0.73f, 0.67f));
        Material grout = MakeMaterial(new Color(0.20f, 0.13f, 0.20f));
        Material conductor = MakeMaterial(new Color(1f, 0.67f, 0.28f), true);

        for (int i = 0; i < points.Length; i++)
        {
            geometryParent = courseGroups[i];
            Vector3 node = points[i];
            float width = ForgeNodeWidth(i);
            double time = i == 0 ? 0d : LayoutMarks[Mathf.Min(i - 1, LayoutMarks.Length - 1)];
            Material surface = time < SunforgeChart.IntakeEnd ? porcelain : time < SunforgeChart.ReactorStart ? roseGlass : mintGlass;
            bool transfer = IsForgeTransfer(i);
            if (transfer)
            {
                ForgeCylinder("Circular transfer table", node - Vector3.up * .084f, ForgeTransferRadius, .174f, surface);
                Transform dial = MakePropRoot("Indexed transfer plate", geometryParent);
                dial.position = node + Vector3.up * .022f;
                for (int mark = 0; mark < 8; mark++)
                {
                    Quaternion radial = Quaternion.Euler(0f, mark * 45f, 0f);
                    SkinBlock("Index marking", dial, radial * (Vector3.forward * 1.52f), new Vector3(.046f, .010f, .22f),
                        mark % 2 == 0 ? grout : conductor).localRotation = radial;
                }
                forgeTurntables.Add(dial);
            }
            else
                Block("Inlaid junction", node - Vector3.up * 0.07f, new Vector3(width, 0.14f, width), surface);
            road.Add(new RoadSurface(Footprint(node, width, width), node, node, i, transfer ? ForgeTransferRadius : 0f));
            if (i == points.Length - 1)
                continue;

            Vector3 axis = Directions[RouteHeadings[i]];
            float startInset = width * .5f - (transfer ? .16f : 0f);
            float endInset = ForgeNodeWidth(i + 1) * .5f - (IsForgeTransfer(i + 1) ? .16f : 0f);
            Vector3 start = node + axis * startInset;
            Vector3 end = points[i + 1] - axis * endInset;
            float lane = RouteWidth(i);
            float length = Vector3.Dot(end - start, axis);
            Vector3 middle = (start + end) * 0.5f;
            Slab("Ceramic floor lane", start, end, lane, 0.15f, surface);
            road.Add(new RoadSurface(axis.x == 0f ? Footprint(middle, lane, length) : Footprint(middle, length, lane), start, end, i));

            Vector3 side = Vector3.Cross(Vector3.up, axis) * (lane * 0.5f - .082f);
            Vector3 lift = Vector3.up * .012f;
            Slab("Copper conductor", start + side + lift, end + side + lift, .043f, .015f, conductor);
            Slab("Copper conductor", start - side + lift, end - side + lift, .043f, .015f, conductor);
            BuildForgeGrout(start, end, axis, lane, length, grout);
        }
        geometryParent = null;
    }

    private void BuildForgeGrout(Vector3 start, Vector3 end, Vector3 axis, float width, float length, Material grout)
    {
        int count = Mathf.FloorToInt(length / 0.82f);
        if (count == 0)
            return;
        var vertices = new Vector3[count * 4];
        var faces = new int[count * 6];
        Vector3 side = Vector3.Cross(Vector3.up, axis) * (width * .5f - .095f);
        for (int i = 0; i < count; i++)
        {
            Vector3 center = Vector3.Lerp(start, end, (i + .5f) / count) + Vector3.up * .010f;
            int v = i * 4;
            vertices[v] = center - side - axis * .013f;
            vertices[v + 1] = center - side + axis * .013f;
            vertices[v + 2] = center + side + axis * .013f;
            vertices[v + 3] = center + side - axis * .013f;
            int f = i * 6;
            faces[f] = v; faces[f + 1] = v + 1; faces[f + 2] = v + 2;
            faces[f + 3] = v; faces[f + 4] = v + 2; faces[f + 5] = v + 3;
        }
        SkinMesh("Porcelain grout marks", geometryParent, Facets("Floor grout", vertices, faces), grout);
    }

    private void BuildSunforgeVenue()
    {
        Material ceramic = MakeMaterial(new Color(0.16f, 0.12f, 0.20f));
        Material graphite = MakeMaterial(new Color(0.085f, 0.085f, 0.13f));
        Material vent = MakeMaterial(new Color(0.28f, 0.19f, 0.27f));
        Material brass = MakeMaterial(new Color(0.71f, 0.41f, 0.22f));
        forgeHeat = MakeMaterial(new Color(1f, 0.55f, 0.18f), true);
        forgeCoolant = MakeMaterial(new Color(0.18f, 0.81f, 0.86f), true);

        Vector3 minimum = points[0], maximum = points[0];
        foreach (Vector3 point in points)
        {
            minimum = Vector3.Min(minimum, point);
            maximum = Vector3.Max(maximum, point);
        }
        Vector3 facility = (minimum + maximum) * .5f;
        facility.y = ForgeFloor - .73f;
        Block("Enclosed factory foundations", facility, new Vector3(maximum.x - minimum.x + 37f, 1.0f, maximum.z - minimum.z + 37f), graphite);
        BuildForgeRooms(ceramic, vent, brass, graphite);
        BuildForgeTunnel();

        foreach (double cue in new[] { 2.1d, 8.2d, 15.8d, 21.4d, 27.5d, 34d, 39.2d, 44.2d, 49.6d, 54.2d, 57.1d })
        {
            int segment = RouteSegmentAt(cue);
            Vector3 axis = Directions[RouteHeadings[segment]];
            Vector3 side = Vector3.Cross(Vector3.up, axis);
            Vector3 center = (points[segment] + points[segment + 1]) * .5f;
            center.y = ForgeFloor + .24f;
            Vector3 place = FindForgeFixture(center, side, cue < SunforgeChart.IntakeEnd ? 3.2f : 3.8f);
            if (InForgeTunnelFootprint(place, 2.8f))
                continue;
            geometryParent = courseGroups[segment];
            if (cue < SunforgeChart.IntakeEnd)
                BuildOpticsBank(place, axis, graphite, brass);
            else if (cue < SunforgeChart.ReactorStart)
                BuildPressMachine(place, axis, graphite, vent, brass);
            else
                BuildReactor(place, axis, graphite, vent);
        }

        geometryParent = courseGroups[0];
        Vector3 launch = points[0];
        launchRing = WaterRing("Ignition dial", forgeHeat, launch + Vector3.up * .036f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 column = launch + new Vector3(side * 1.80f, .40f, -.63f);
            Block("Entry light bank", column, new Vector3(.25f, 1.9f, 1.15f), graphite);
            Block("Entry charge strip", column + Vector3.up * .94f, new Vector3(.22f, .08f, 1.04f), forgeCoolant);
        }

        geometryParent = courseGroups[points.Length - 1];
        Vector3 finish = points[points.Length - 1];
        Vector3 forward = Directions[RouteHeadings[RouteHeadings.Length - 1]];
        arrivalSocket = finish + forward * 1.52f;
        ForgeCylinder("Annealing chamber base", arrivalSocket - Vector3.up * .035f, 2.65f, .10f, vent);
        forgeReceiver = MakePropRoot("Annealing iris", geometryParent);
        forgeReceiver.position = arrivalSocket + Vector3.up * 1.45f + forward * .85f;
        BuildForgeIris(forgeReceiver, 1.58f, brass, forgeCoolant);
        arrivalBeam = ForgeCylinder("Fused core", arrivalSocket, .26f, .22f, forgeHeat);
        arrivalRing = WaterRing("Annealing field", forgeCoolant, arrivalSocket + Vector3.up * .052f);
        geometryParent = null;
        splashRing = WaterRing("Discharge across the grate", gold, Vector3.zero);
        BuildTurnGuides();
    }

    private void BuildForgeTunnel()
    {
        var tunnel = MakePropRoot("Furnace exhaust tunnel", courseGroups[ForgeTunnelEntranceNode]);
        tunnel.SetPositionAndRotation(ForgeTunnelEntrance, Quaternion.LookRotation(ForgeTunnelAxis));
        Material shell = MakeMaterial(new Color(.116f, .143f, .206f));
        Material panels = MakeMaterial(new Color(.175f, .210f, .286f));
        Material ribs = MakeMaterial(new Color(.32f, .25f, .24f));
        Material sill = MakeMaterial(new Color(.108f, .111f, .164f));
        Material duct = MakeMaterial(new Color(.21f, .25f, .32f));
        Material trench = MakeMaterial(new Color(.069f, .080f, .119f));
        var profile = new[]
        {
            new Vector2(-8.6f, -.54f), new Vector2(-8.6f, 3.85f),
            new Vector2(-5.85f, 6.65f), new Vector2(5.85f, 6.65f),
            new Vector2(8.6f, 3.85f), new Vector2(8.6f, -.54f)
        };
        const int bays = 8;
        float spacing = ForgeTunnelLength / bays;
        for (int bay = 0; bay < bays; bay++)
        {
            float start = bay * spacing;
            SkinBlock("Tunnel floor panel", tunnel, new Vector3(0f, ForgeFloor - .08f, start + spacing * .5f),
                new Vector3(17.2f, .16f, spacing - .045f), bay % 2 == 0 ? sill : shell);
            for (int face = 0; face < profile.Length - 1; face++)
            {
                Material skin = (bay + face) % 3 == 0 ? panels : shell;
                ForgeTunnelPanel(tunnel, profile[face], profile[face + 1], start, start + spacing, skin);
            }
        }

        for (int gate = 0; gate <= bays; gate++)
        {
            float depth = gate * spacing;
            Material lamp = MakeMaterial(new Color(.25f, .66f, .74f), true);
            forgeTunnelLights.Add(lamp);
            for (int face = 0; face < profile.Length - 1; face++)
            {
                Vector2 a = profile[face];
                Vector2 b = profile[face + 1];
                Vector2 inset = new Vector2(b.y - a.y, a.x - b.x).normalized;
                ForgeTunnelPanel(tunnel, a + inset * .08f, b + inset * .08f,
                    depth - .23f, depth + .23f, ribs);
                ForgeTunnelPanel(tunnel, Vector2.Lerp(a, b, .18f) + inset * .11f,
                    Vector2.Lerp(a, b, .82f) + inset * .11f, depth - .045f, depth + .045f, lamp);
            }

            if (gate > 0 && gate < bays)
            {
                // The lower soffits give the camera recurring landmarks inside the chamber.
                ForgeTunnelPanel(tunnel, new Vector2(-5.9f, 5.78f), new Vector2(5.9f, 5.78f),
                    depth - .35f, depth + .35f, duct);
                ForgeTunnelPanel(tunnel, new Vector2(-5.4f, 5.76f), new Vector2(5.4f, 5.76f),
                    depth - .075f, depth + .075f, lamp);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                if (gate == bays)
                    continue;
                float center = depth + spacing * .5f;
                SkinBlock("Cable trench", tunnel, new Vector3(side * 7.75f, -.49f, center),
                    new Vector3(1.38f, .12f, spacing - .06f), trench);
                SkinBlock("Conduit cover", tunnel, new Vector3(side * 8.19f, -.31f, center),
                    new Vector3(.27f, .32f, spacing - .09f), duct);
                SkinBlock("Tunnel service lamp", tunnel, new Vector3(side * 7.20f, -.42f, depth + .62f),
                    new Vector3(.09f, .04f, .89f), lamp);
            }
        }
    }

    private void ForgeTunnelPanel(Transform tunnel, Vector2 a, Vector2 b, float start, float end, Material material)
    {
        // Inward faces let the overhead approach see the lane through the roof.
        var vertices = new[]
        {
            new Vector3(a.x, a.y, start), new Vector3(b.x, b.y, start),
            new Vector3(b.x, b.y, end), new Vector3(a.x, a.y, end)
        };
        SkinMesh("Tunnel lining", tunnel, Facets("Tunnel panel", vertices, new[] { 0, 1, 2, 0, 2, 3 }), material);
    }

    private bool TryFrameForgeTunnel(double scoreTime)
    {
        float time = (float)scoreTime;
        float enter = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34.95f, 37.15f, time));
        float leave = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(40.4f, 42.5f, time));
        float blend = enter * (1f - leave);
        float tunnelZoom = mobileLayout ? Mathf.Max(6.2f, 5.15f / Mathf.Max(.1f, followCamera.aspect)) : 4.7f;
        followCamera.orthographicSize = Mathf.Lerp(TideglassPlayZoom, tunnelZoom, blend);
        if (blend <= 0f)
            return false;

        // The view follows the tunnel axis, so turns never rotate the camera.
        Quaternion inside = Quaternion.LookRotation(ForgeTunnelAxis + Vector3.down * .28f);
        Quaternion rotation = Quaternion.Slerp(TideglassCameraRotation, inside, blend);
        const float insideDistance = 7.5f;
        float distance = Mathf.Lerp(TideglassCameraOffset.magnitude, insideDistance, blend);
        float lift = Mathf.Lerp(mobileLayout ? 1.25f : 1.12f, .66f, blend);
        float station = (time - (float)LayoutMarks[ForgeTunnelEntranceNode - 1]) * 5.55f;
        float lateral = Mathf.SmoothStep(-2.5f, 2f, Mathf.InverseLerp(36.8f, 40.5f, time));
        Vector3 railFocus = ForgeTunnelEntrance + ForgeTunnelAxis * station +
            Vector3.Cross(Vector3.up, ForgeTunnelAxis) * lateral + Vector3.up * HeadHeight;
        Vector3 focus = Vector3.Lerp(cameraAnchor, railFocus, blend);
        followCamera.transform.SetPositionAndRotation(focus + rotation * new Vector3(0f, lift, -distance), rotation);

        // Match both projections at the line's depth so the switch never jumps in size.
        float halfHeight = followCamera.orthographicSize;
        float halfWidth = halfHeight * followCamera.aspect;
        float near = followCamera.nearClipPlane;
        float far = followCamera.farClipPlane;
        Matrix4x4 overhead = Matrix4x4.Ortho(-halfWidth, halfWidth, -halfHeight, halfHeight, near, far);
        float fieldOfView = 2f * Mathf.Atan(halfHeight / distance) * Mathf.Rad2Deg;
        Matrix4x4 interior = Matrix4x4.Perspective(fieldOfView, followCamera.aspect, near, far);
        for (int i = 0; i < 16; i++)
            overhead[i] = Mathf.Lerp(overhead[i], interior[i] / distance, blend);
        followCamera.projectionMatrix = overhead;
        forgeTunnelProjection = true;
        return true;
    }

    private void BuildForgeRooms(Material plate, Material vent, Material brass, Material charcoal)
    {
        var random = new System.Random(542);
        int[] boundaries = { 0, RouteSegmentAt(SunforgeChart.IntakeEnd), RouteSegmentAt(SunforgeChart.ReactorStart), points.Length - 1 };
        for (int room = 0; room < 3; room++)
        {
            int first = boundaries[room], final = boundaries[room + 1];
            Vector3 low = points[first], high = points[first];
            for (int i = first; i <= final; i++)
            {
                low = Vector3.Min(low, points[i]);
                high = Vector3.Max(high, points[i]);
            }

            float bed = ForgeFloor - .05f + .016f * room;
            Vector3 position = (low + high) * .5f;
            position.y = bed - .13f;
            float width = high.x - low.x + 14f;
            float length = high.z - low.z + 14f;
            geometryParent = courseGroups[first];
            Block("Factory chamber deck", position, new Vector3(width, .22f, length), room == 1 ? charcoal : plate);
            for (float x = low.x - 4f; x < high.x + 5.5f; x += 4.75f)
            for (float z = low.z - 4f; z < high.z + 5.5f; z += 4.75f)
            {
                Vector3 cell = new Vector3(x, bed, z);
                if (InForgeTunnelFootprint(cell, 2.6f))
                    continue;
                float clearance = ForgeRoadDistance(cell);
                if (clearance > 9f || random.NextDouble() > .56d)
                    continue;
                bool grounded = clearance > 2.85f;
                if (room == 0)
                {
                    Block("Ceramic tessera", cell - Vector3.up * .02f, new Vector3(4.5f, .14f, 4.5f), random.Next(4) == 0 ? vent : plate);
                    if (grounded)
                        BuildForgeGrate(cell + Vector3.up * .09f, charcoal, brass);
                }
                else if (room == 1)
                {
                    Block("Foundry bed vent", cell, new Vector3(4.51f, .14f, 4.51f), vent);
                    if (grounded)
                        BuildForgeGrate(cell + Vector3.up * .09f, charcoal, forgeHeat);
                }
                else if (grounded)
                {
                    Block("Reactor inset", cell + Vector3.up * .05f, new Vector3(3.98f, .22f, 3.98f), vent).Rotate(0f, 45f, 0f);
                    Block("Reactor collector", cell + Vector3.up * .18f, new Vector3(2.8f, .05f, .055f), forgeCoolant).Rotate(0f, 45f, 0f);
                }
            }

            // Tall machinery and perimeter ribs frame each room without crossing the lane.
            for (int i = first + 4; i < final; i += 7)
            {
                Vector3 axis = Directions[RouteHeadings[i]];
                Vector3 side = Vector3.Cross(Vector3.up, axis);
                Vector3 center = points[i];
                center.y = ForgeFloor;
                Vector3 wall = FindForgeFixture(center, side, 4.2f);
                if (InForgeTunnelFootprint(wall, 1.9f))
                    continue;
                Quaternion facing = Quaternion.LookRotation(axis);
                Block("Chamber divider", wall + Vector3.up * .68f, new Vector3(.28f, 1.48f, 3.70f), charcoal).rotation = facing;
                Block("Divider cap", wall + Vector3.up * 1.48f, new Vector3(.34f, .09f, 3.83f), room == 2 ? forgeCoolant : brass).rotation = facing;
            }
        }
        geometryParent = null;
    }

    private void BuildForgeGrate(Vector3 position, Material frame, Material strip)
    {
        Block("Inset ventilation grate", position, new Vector3(2.98f, .04f, 2.25f), frame);
        for (int i = -1; i <= 1; i++)
            Block("Vent filament", position + new Vector3(i * .61f, .029f, 0f), new Vector3(.09f, .014f, 1.87f), strip);
    }

    private Vector3 FindForgeFixture(Vector3 center, Vector3 side, float margin)
    {
        for (float offset = margin; offset < 9.8f; offset += .65f)
        {
            Vector3 right = center + side * offset;
            if (ForgeRoadDistance(right) >= margin)
                return right;
            Vector3 left = center - side * offset;
            if (ForgeRoadDistance(left) >= margin)
                return left;
        }
        return center + side * 10f;
    }

    private float ForgeRoadDistance(Vector3 position)
    {
        Vector2 origin = new Vector2(position.x, position.z);
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 a = new Vector2(points[i].x, points[i].z);
            Vector2 b = new Vector2(points[i + 1].x, points[i + 1].z);
            Vector2 axis = b - a;
            float step = Mathf.Clamp01(Vector2.Dot(origin - a, axis) / axis.sqrMagnitude);
            nearest = Mathf.Min(nearest, (origin - a - axis * step).sqrMagnitude);
        }
        return Mathf.Sqrt(nearest);
    }

    private void BuildOpticsBank(Vector3 place, Vector3 axis, Material baseMaterial, Material brass)
    {
        var bench = MakePropRoot("Optic focuser", geometryParent);
        bench.SetPositionAndRotation(place, Quaternion.LookRotation(axis));
        SkinBlock("Lens bench", bench, Vector3.zero, new Vector3(4.8f, .42f, 3.2f), baseMaterial);
        for (int i = -1; i <= 1; i++)
        {
            Transform optic = MakePropRoot("Tilted Fresnel mirror", bench);
            optic.localPosition = new Vector3(i * 1.25f, .92f, 0f);
            SkinBlock("Brass mirror bezel", optic, Vector3.zero, new Vector3(1.08f, 1.55f, .14f), brass);
            SkinBlock("Frosted mirror glass", optic, new Vector3(0f, .03f, -.09f), new Vector3(.88f, 1.32f, .055f), forgeCoolant);
            forgeOptics.Add(optic);
        }
    }

    private void BuildPressMachine(Vector3 place, Vector3 axis, Material baseMaterial, Material casing, Material brass)
    {
        var stand = MakePropRoot("Hydraulic press assembly", geometryParent);
        stand.SetPositionAndRotation(place, Quaternion.LookRotation(axis));
        SkinBlock("Press table", stand, new Vector3(0f, -.05f, 0f), new Vector3(4.9f, .45f, 4.5f), baseMaterial);
        for (int i = -1; i <= 1; i += 2)
            SkinBlock("Press guide", stand, new Vector3(i * 1.7f, 1.24f, 0f), new Vector3(.49f, 2.9f, 1.28f), casing);
        SkinBlock("Press yoke", stand, new Vector3(0f, 2.75f, 0f), new Vector3(3.8f, .34f, 1.6f), brass);
        Transform platen = MakePropRoot("Rhythm piston", stand);
        SkinBlock("Platen", platen, Vector3.zero, new Vector3(2.76f, .36f, 2.15f), brass);
        SkinBlock("Heated die", platen, Vector3.down * .22f, new Vector3(2.05f, .18f, 1.5f), forgeHeat);
        forgePresses.Add(platen);
    }

    private void BuildReactor(Vector3 place, Vector3 axis, Material baseMaterial, Material casing)
    {
        ForgeCylinder("Reactor socket", place - Vector3.up * .13f, 2.9f, .35f, baseMaterial);
        var hub = MakePropRoot("Magnetic stator", geometryParent);
        hub.SetPositionAndRotation(place + Vector3.up * 1.0f, Quaternion.LookRotation(axis));
        BuildForgeIris(hub, 1.89f, casing, forgeCoolant);
        forgeBlades.Add(hub);
    }

    private Transform ForgeCylinder(string label, Vector3 center, float radius, float height, Material material)
    {
        GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        piece.name = label;
        piece.transform.SetParent(geometryParent != null ? geometryParent : transform, false);
        piece.transform.position = center;
        piece.transform.localScale = new Vector3(radius * 2f, height * .5f, radius * 2f);
        piece.GetComponent<MeshRenderer>().sharedMaterial = material;
        Destroy(piece.GetComponent<Collider>());
        return piece.transform;
    }

    private static void BuildForgeIris(Transform rotor, float radius, Material blades, Material light)
    {
        for (int i = 0; i < 8; i++)
        {
            Quaternion turn = Quaternion.Euler(0f, 0f, i * 45f);
            Transform leaf = SkinBlock("Iris blade", rotor, turn * new Vector3(radius, 0f, 0f),
                new Vector3(.31f, radius * .85f, .30f), i % 2 == 0 ? light : blades);
            leaf.localRotation = turn * Quaternion.Euler(0f, 0f, 24f);
        }
        SkinBlock("Collector crystal", rotor, Vector3.zero, Vector3.one * (radius * .47f), light).localRotation =
            Quaternion.Euler(22f, 35f, 45f);
    }

    private void AnimateSunforge()
    {
        float time = (float)(audioSource.isPlaying && music != null ? (double)audioSource.timeSamples / music.frequency - scoreLead : runOffset);
        float quarter = (time - .985f) / .65734f;
        float kick = Mathf.Pow(.5f + .5f * Mathf.Cos(quarter * Mathf.PI * 2f), 6f);
        float offbeat = Mathf.Pow(.5f + .5f * Mathf.Sin(quarter * Mathf.PI * 2f), 5f);
        forgeHeat.color = Color.Lerp(new Color(.82f, .26f, .20f), new Color(1f, .84f, .45f), kick);
        forgeCoolant.color = Color.Lerp(new Color(.16f, .53f, .60f), new Color(.53f, 1f, .89f), offbeat);
        for (int i = 0; i < forgeTunnelLights.Count; i++)
        {
            float pulse = Mathf.Pow(.5f + .5f * Mathf.Cos((quarter - i * .20f) * Mathf.PI * 2f), 4f);
            forgeTunnelLights[i].color = Color.Lerp(new Color(.22f, .51f, .60f), new Color(.62f, .94f, 1f), pulse);
        }
        for (int i = 0; i < forgeOptics.Count; i++)
            forgeOptics[i].localRotation = Quaternion.Euler(18f + 21f * Mathf.Sin(time * 1.4f + i * .56f), -12f + (i % 3) * 12f, 0f);
        for (int i = 0; i < forgePresses.Count; i++)
            forgePresses[i].localPosition = Vector3.up * (2.30f - (i % 2 == 0 ? kick : offbeat) * 1.71f);
        for (int i = 0; i < forgeBlades.Count; i++)
        {
            forgeBlades[i].localRotation = Quaternion.Euler(27f, i * 48f, time * (i % 2 == 0 ? 37f : -43f));
            forgeBlades[i].localScale = Vector3.one * (.92f + .17f * offbeat);
        }
        float indexed = Mathf.Floor(quarter);
        float sweep = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((quarter - indexed) * 4f));
        for (int i = 0; i < forgeTurntables.Count; i++)
            forgeTurntables[i].localRotation = Quaternion.Euler(0f, (indexed + sweep) * (i % 2 == 0 ? 22.5f : -22.5f), 0f);
        float opening = state == RunState.Ending || state == RunState.Finished
            ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.68f, 3.1f, (float)(Time.unscaledTimeAsDouble - sequenceStart))) : 0f;
        forgeReceiver.localRotation = Quaternion.Euler(56f - 56f * opening, -18f, time * 28f);
        forgeReceiver.localScale = Vector3.one * (1f + .45f * opening);
        ExpireTurnFeedback();
    }
}
