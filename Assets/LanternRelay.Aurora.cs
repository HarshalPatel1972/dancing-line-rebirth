using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay
{
    private static readonly Vector3 AuroraCameraOffset = new Vector3(-9f, 14f, -12.5f);
    private static readonly Quaternion AuroraCameraRotation = Quaternion.LookRotation(-AuroraCameraOffset);
    private readonly List<Transform> auroraCloudBanks = new List<Transform>();
    private readonly List<Transform> auroraDishes = new List<Transform>();
    private readonly List<Transform> auroraOrbits = new List<Transform>();
    private readonly List<Transform> auroraCurtains = new List<Transform>();
    private Material auroraSignal;
    private Material auroraCurtainLight;
    private Mesh auroraStoneMesh;

    private void BuildAuroraDeck()
    {
        Material trailStone = MakeMaterial(new Color(.32f, .28f, .47f));
        Material glacierStone = MakeMaterial(new Color(.22f, .34f, .49f));
        Material summitStone = MakeMaterial(new Color(.42f, .35f, .55f));
        Material brass = MakeMaterial(new Color(.93f, .69f, .48f), true);
        Material fascia = MakeMaterial(new Color(.19f, .17f, .33f));
        float WidthAt(int i) => i == 0 ? 3.2f : i == points.Length - 1 ? 8.8f :
            Mathf.Max(RouteWidth(i - 1), RouteWidth(i));

        for (int i = 0; i < points.Length; i++)
        {
            geometryParent = courseGroups[i];
            Vector3 p = points[i];
            float width = WidthAt(i);
            double time = i == 0 ? 0d : i == points.Length - 1 ? runLength : LayoutMarks[i - 1];
            Material surface = time < 12d ? trailStone : time < 36d ? glacierStone : summitStone;
            Block("Summit landing", p - Vector3.up * .14f, new Vector3(width, .28f, width), surface);
            road.Add(new RoadSurface(Footprint(p, width, width), p, p, i));
            if (i == points.Length - 1)
                break;
            Vector3 axis = Directions[RouteHeadings[i]];
            Vector3 a = p + axis * width * .5f;
            Vector3 b = points[i + 1] - axis * WidthAt(i + 1) * .5f;
            float length = Vector3.Dot(b - a, axis);
            float lane = RouteWidth(i);
            Vector3 center = (a + b) * .5f;
            Slab("Carved ridge path", a, b, lane, .28f, surface);
            Slab("Undercut ridge stone", a - Vector3.up * .27f, b - Vector3.up * .27f, lane * .77f, .32f, fascia);
            road.Add(new RoadSurface(axis.x == 0f ? Footprint(center, lane, length) :
                Footprint(center, length, lane), a, b, i));
            Vector3 side = Vector3.Cross(Vector3.up, axis) * (lane * .5f - .08f);
            Slab("Survey inlay", a + side + Vector3.up * .013f, b + side + Vector3.up * .013f, .039f, .012f, brass);
            if (length > 2.2f)
                Slab("Survey inlay", Vector3.Lerp(a, b, .20f) - side + Vector3.up * .013f,
                    Vector3.Lerp(a, b, .80f) - side + Vector3.up * .013f, .039f, .012f, brass);
        }
        geometryParent = null;
    }

    private void BuildAuroraVenue()
    {
        Material stone = MakeMaterial(new Color(.19f, .15f, .30f));
        Material ice = MakeMaterial(new Color(.42f, .52f, .69f));
        Material frost = MakeMaterial(new Color(.71f, .65f, .85f));
        Material cloudLight = MakeMaterial(new Color(.40f, .35f, .57f), true);
        Material farCloud = MakeMaterial(new Color(.45f, .37f, .57f), true);
        Material metal = MakeMaterial(new Color(.30f, .22f, .39f));
        Material trim = MakeMaterial(new Color(.90f, .59f, .39f));
        auroraSignal = MakeMaterial(new Color(.69f, .91f, 1f), true);
        auroraCurtainLight = MakeMaterial(new Color(.32f, .63f, .68f), true);
        auroraStoneMesh = BuildAuroraStoneMesh();
        var random = new System.Random(376);

        for (int i = 0; i < points.Length; i += 3)
        {
            Vector3 summit = points[i];
            geometryParent = courseGroups[i];
            Vector3 forward = Directions[RouteHeadings[Mathf.Min(i, RouteHeadings.Length - 1)]];
            for (int j = -1; j <= 1; j++)
            {
                Vector3 offset = Quaternion.Euler(0f, j * 77f, 0f) * forward;
                Vector3 p = summit + offset * (1.35f + Mathf.Abs(j) * 2.75f);
                p.y = summit.y - 3.65f - Mathf.Abs(j) * 1.05f;
                DecorateAuroraStone("Fractured alpine crag", p,
                    new Vector3(4.3f + (float)random.NextDouble() * 2.3f, 3.05f, 3.5f),
                    j == 0 ? stone : ice, random.Next(360));
            }
            if (i % 9 != 0)
                continue;
            Transform bank = MakePropRoot("Cloud bank", transform);
            bank.position = new Vector3(summit.x, -12.5f, summit.z);
            auroraCloudBanks.Add(bank);
            for (int j = -3; j <= 3; j++)
            {
                Transform cloud = SkinMesh("Cloud facet", bank, auroraStoneMesh, j % 2 == 0 ? cloudLight : farCloud);
                cloud.localPosition = new Vector3(j * 9.1f + (float)random.NextDouble() * 3f,
                    -1.5f + (float)random.NextDouble() * 2f, (float)random.NextDouble() * 21f - 10.5f);
                cloud.localScale = new Vector3(8f + (float)random.NextDouble() * 4f,
                    1.6f + (float)random.NextDouble() * 1.5f, 7f + (float)random.NextDouble() * 3f);
                cloud.localRotation = Quaternion.Euler(0f, random.Next(360), 0f);
            }
        }

        foreach (double cue in new[] { 15.5d, 24.5d, 33d, 43.5d, 52.5d })
        {
            Vector3 center = points[RouteSegmentAt(cue)];
            Vector3 screenRight = AuroraCameraRotation * Vector3.right;
            Vector3 edge = center + screenRight * (cue < 34d ? 12f : -12f) - Vector3.up * 4.45f;
            BuildAuroraCurtain(edge, ice, auroraCurtainLight, (float)cue);
        }

        foreach (double cue in new[] { 3.8d, 11.4d, 16.8d, 23.4d, 29.7d, 35.8d, 41.5d, 48.3d, 52.8d })
        {
            int segment = RouteSegmentAt(cue);
            Vector3 axis = Directions[RouteHeadings[segment]];
            geometryParent = courseGroups[segment];
            Vector3 center = points[segment];
            Vector3 shelf = FindForgeFixture(center, Vector3.Cross(Vector3.up, axis), 4.5f);
            DecorateAuroraStone("Survey station peak", shelf - Vector3.up * 2.25f,
                new Vector3(3.1f, 2.5f, 3.1f), frost, (float)cue * 8f);
            BuildAuroraTelescope(shelf, metal, trim);
        }

        geometryParent = courseGroups[0];
        launchRing = WaterRing("Survey dial", auroraSignal, points[0] + Vector3.up * .028f);
        geometryParent = courseGroups[points.Length - 1];
        Vector3 finish = points[points.Length - 1];
        Vector3 heading = Directions[RouteHeadings[RouteHeadings.Length - 1]];
        arrivalSocket = finish + heading * 1.72f;
        ForgeCylinder("Observatory dais", finish - Vector3.up * .24f, 4.8f, .43f, metal);
        ForgeCylinder("Meridian dial", arrivalSocket - Vector3.up * .025f, 2.4f, .062f, trim);
        Vector3 hub = arrivalSocket + Vector3.up * 2.65f + heading * 1.45f;
        for (int i = 0; i < 3; i++)
        {
            LineRenderer orbit = WaterRing("Armillary circle", i == 1 ? auroraSignal : trim, hub);
            orbit.transform.localScale = Vector3.one * (2f + i * .37f);
            orbit.widthMultiplier = .068f;
            orbit.enabled = true;
            auroraOrbits.Add(orbit.transform);
        }
        arrivalBeam = DecorateAuroraStone("Observatory lodestar", hub, Vector3.one * .40f, auroraSignal, 0f);
        arrivalRing = WaterRing("Observatory sweep", auroraSignal, arrivalSocket + Vector3.up * .055f);
        geometryParent = null;
        splashRing = WaterRing("Cloud wake", frost, Vector3.zero);
        BuildTurnGuides();
    }

    private void BuildAuroraTelescope(Vector3 basePoint, Material body, Material trim)
    {
        ForgeCylinder("Telescope pier", basePoint + Vector3.up * .24f, .63f, .93f, body);
        Transform mount = MakePropRoot("Tracking telescope", geometryParent);
        mount.position = basePoint + Vector3.up * 1.22f;
        SkinBlock("Telescope fork", mount, Vector3.down * .05f, new Vector3(1.18f, .22f, .81f), trim);
        Transform barrel = ForgeCylinder("Optical tube", mount.position, .43f, 2.12f, body);
        barrel.SetParent(mount, true);
        barrel.localRotation = Quaternion.Euler(90f, 0f, 0f);
        Transform lens = ForgeCylinder("Quartz objective", mount.position, .36f, .10f, auroraSignal);
        lens.SetParent(barrel, false);
        lens.SetLocalPositionAndRotation(Vector3.up * 1.02f, Quaternion.identity);
        lens.localScale = new Vector3(.87f, .028f, .87f);
        auroraDishes.Add(mount);
    }

    private void BuildAuroraCurtain(Vector3 position, Material dark, Material light, float phase)
    {
        var curtain = MakePropRoot("Aurora ribbons", transform);
        curtain.position = position;
        for (int strip = 0; strip < 3; strip++)
        {
            const int sections = 18;
            var vertices = new Vector3[(sections + 1) * 2];
            var faces = new int[sections * 12];
            for (int i = 0; i <= sections; i++)
            {
                float t = i / (float)sections;
                float width = Mathf.Sin(t * Mathf.PI) * (strip == 1 ? .8f : .36f);
                float x = 2.35f * Mathf.Sin(t * 7.8f + phase) + strip * .81f;
                float y = .78f * Mathf.Cos(t * 8.6f + phase + strip * .45f) + strip * .37f;
                vertices[i * 2] = new Vector3(x, y, (t - .5f) * 26f);
                vertices[i * 2 + 1] = vertices[i * 2] + new Vector3(width, width, 0f);
                if (i == sections)
                    continue;
                int v = i * 2, f = i * 12;
                faces[f] = v; faces[f + 1] = v + 1; faces[f + 2] = v + 2;
                faces[f + 3] = v + 1; faces[f + 4] = v + 3; faces[f + 5] = v + 2;
                faces[f + 6] = v; faces[f + 7] = v + 2; faces[f + 8] = v + 1;
                faces[f + 9] = v + 1; faces[f + 10] = v + 2; faces[f + 11] = v + 3;
            }
            SkinMesh("Aurora streamer", curtain, Facets("Sky ribbon", vertices, faces), strip == 1 ? light : dark);
        }
        auroraCurtains.Add(curtain);
    }

    private Transform DecorateAuroraStone(string label, Vector3 position, Vector3 size, Material material, float yaw)
    {
        Transform stone = SkinMesh(label, geometryParent != null ? geometryParent : transform, auroraStoneMesh, material);
        stone.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
        stone.localScale = size;
        return stone;
    }

    private static Mesh BuildAuroraStoneMesh()
    {
        var vertices = new Vector3[14];
        var faces = new int[72];
        vertices[12] = Vector3.up * .90f;
        vertices[13] = Vector3.down;
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            vertices[i] = radial + Vector3.up * (.11f + .13f * Mathf.Sin(i * 3.1f));
            vertices[i + 6] = radial * .62f - Vector3.up * .73f;
            int next = (i + 1) % 6;
            int f = i * 12;
            faces[f] = i; faces[f + 1] = 12; faces[f + 2] = next;
            faces[f + 3] = i; faces[f + 4] = next; faces[f + 5] = i + 6;
            faces[f + 6] = next; faces[f + 7] = next + 6; faces[f + 8] = i + 6;
            faces[f + 9] = i + 6; faces[f + 10] = next + 6; faces[f + 11] = 13;
        }
        return Facets("Fractured summit stone", vertices, faces);
    }

    private void AnimateAurora()
    {
        float time = Time.unscaledTime;
        float score = (float)(runOffset + lastMotionSample);
        float pulse = Mathf.Pow(.5f + .5f * Mathf.Cos(score * (2f * Mathf.PI / .743f)), 4f);
        auroraSignal.color = Color.Lerp(new Color(.50f, .47f, .87f), new Color(.78f, .96f, 1f), pulse);
        auroraCurtainLight.color = Color.Lerp(new Color(.30f, .55f, .65f), new Color(.52f, .85f, .82f), pulse);
        for (int i = 0; i < auroraCurtains.Count; i++)
            auroraCurtains[i].localRotation = Quaternion.Euler(0f, 5f * Mathf.Sin(time * .48f + i), 0f);
        for (int i = 0; i < auroraCloudBanks.Count; i++)
        {
            Transform bank = auroraCloudBanks[i];
            Vector3 p = points[i * 9];
            bank.position = new Vector3(p.x + 3.2f * Mathf.Sin(time * .16f + i), -12.5f, p.z);
        }
        for (int i = 0; i < auroraDishes.Count; i++)
            auroraDishes[i].localRotation = Quaternion.Euler(-27f - 14f * pulse, i * 71f + time * 17f, 0f);
        float alignment = state == RunState.Ending || state == RunState.Finished
            ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - sequenceStart) / 3.1f)) : 0f;
        for (int i = 0; i < auroraOrbits.Count; i++)
            auroraOrbits[i].localRotation = Quaternion.Euler(24f + 22f * i * (1f - alignment),
                45f * i + time * (9f + 7f * i), 31f * i * alignment);
        ExpireTurnFeedback();
    }
}
