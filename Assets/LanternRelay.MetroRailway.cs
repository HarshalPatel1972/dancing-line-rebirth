using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay
{
    private const float MetroRailStart = -82f;
    private const float MetroRailEnd = 430f;
    private const float MetroTrafficStart = -68f;
    private const float MetroTrafficEnd = 412f;
    private const float MetroTrackOffset = 1.05f;
    private const float MetroCarSpacing = 4.10f;
    private const float MetroWestboundSpeed = 12.5f;
    private const float MetroBoardingStation = 6.3f;
    private const float MetroDispatchProgress = .78f;
    private const float MetroServiceSpacing = 150f;

    // X is the distance along the railway profile beneath the service walk.
    private static readonly Vector3[] MetroRailProfile =
    {
        new Vector3(MetroRailStart, -2.65f, 3f), new Vector3(0f, -2.65f, 7f),
        new Vector3(28f, -2.30f, 23f), new Vector3(58f, -.15f, 35f),
        new Vector3(88f, -.24f, 31f), new Vector3(111f, -3.80f, 36f),
        new Vector3(133f, -4.55f, 31f), new Vector3(157f, -4.55f, 27f),
        new Vector3(180f, -2.90f, 35f), new Vector3(209f, -1.45f, 42f),
        new Vector3(229f, -1.55f, 35f), new Vector3(252f, -.78f, 46f),
        new Vector3(274f, 1.05f, 51f), new Vector3(298f, 2.65f, 46f),
        new Vector3(325f, 1.0f, 49f), new Vector3(350f, .92f, 47f),
        new Vector3(MetroRailEnd, .92f, 57f)
    };

    private readonly List<Transform[]> metroWestbound = new List<Transform[]>();
    private readonly List<Transform> metroPassengerDoors = new List<Transform>();
    private readonly List<MetroPassenger> metroBoarding = new List<MetroPassenger>();
    private readonly List<MetroPassenger> metroAlighting = new List<MetroPassenger>();
    private Transform[] metroJourneyTrain;
    private Transform[] metroEastboundAhead;
    private Transform[] metroEastboundBehind;
    private float metroArrivalStation;
    private Vector3 metroBoardingFocus;
    private Vector3 metroArrivalFocus;

    private sealed class MetroPassenger
    {
        public Transform Model;
        public Vector3 Wait;
        public Vector3 Door;
        public Vector3 Inside;
        public float Stagger;
    }

    private static Vector3 MetroRailPoint(float station)
    {
        station = Mathf.Clamp(station, MetroRailStart, MetroRailEnd);
        int i = 0;
        while (i < MetroRailProfile.Length - 2 && station > MetroRailProfile[i + 1].x)
            i++;
        Vector3 a = MetroRailProfile[i];
        Vector3 b = MetroRailProfile[i + 1];
        float t = Mathf.InverseLerp(a.x, b.x, station);
        Vector3 prev = MetroRailProfile[Mathf.Max(0, i - 1)];
        Vector3 next = MetroRailProfile[Mathf.Min(MetroRailProfile.Length - 1, i + 2)];
        float span = b.x - a.x;
        float dzA = span * (b.z - prev.z) / (b.x - prev.x);
        float dzB = span * (next.z - a.z) / (next.x - a.x);
        float z = Mathf.Lerp(a.z, b.z, t * t * (3f - 2f * t)) +
            t * (1f - t) * ((1f - t) * dzA - t * dzB);
        return new Vector3(station, Mathf.SmoothStep(a.y, b.y, t), z);
    }

    private static Vector3 MetroRailTangent(float station) =>
        (MetroRailPoint(station + .20f) - MetroRailPoint(station - .20f)).normalized;

    private static Vector3 MetroRailOffset(float station, float lateral, float height)
    {
        Vector3 side = Vector3.Cross(Vector3.up, MetroRailTangent(station)).normalized;
        return MetroRailPoint(station) + side * lateral + Vector3.up * height;
    }

    private static bool NearMetroRails(Vector3 position, float margin) =>
        Mathf.Abs(position.z - MetroRailPoint(position.x).z) < 2.42f + margin;

    private void BuildMetroRailway(Material concrete, Material trainShell, Material dark, Material livery, Material glass)
    {
        Transform line = MakePropRoot("Redline metro railway", transform);
        Material ballast = MakeMaterial(new Color(.205f, .22f, .285f));
        Material sleepers = MakeMaterial(new Color(.36f, .34f, .39f));
        Material steel = MakeMaterial(new Color(.65f, .72f, .79f), true);
        Material safetyEdge = MakeMaterial(new Color(.70f, .52f, .31f));

        BuildMetroRailStrip(line, "Viaduct deck", 0f, 4.54f, -.10f, concrete);
        BuildMetroRailStrip(line, "Track ballast", 0f, 3.90f, .02f, ballast);
        foreach (int side in new[] { -1, 1 })
        {
            BuildMetroRailStrip(line, "Viaduct parapet", side * 2.20f, .15f, .15f, safetyEdge);
            float center = side * MetroTrackOffset;
            BuildMetroRailStrip(line, "Running rail", center - .46f, .075f, .15f, steel);
            BuildMetroRailStrip(line, "Running rail", center + .46f, .075f, .15f, steel);
            BuildMetroSleepers(line, center, sleepers);
        }

        for (float station = MetroRailStart + 5f; station < MetroRailEnd; station += 9f)
        {
            Vector3 p = MetroRailPoint(station);
            float pedestalHeight = p.y + 5.28f;
            Quaternion facing = Quaternion.LookRotation(MetroRailTangent(station));
            Transform cap = SkinBlock("Rail viaduct crosshead", line, p - Vector3.up * .27f,
                new Vector3(4.45f, .34f, .68f), concrete);
            cap.rotation = facing;
            SkinBlock("Rail viaduct pier", line, p - Vector3.up * (.43f + pedestalHeight * .5f),
                new Vector3(.95f, pedestalHeight, .84f), concrete).rotation = facing;
        }

        foreach (float station in new[] { 92f, 151f, 210f, 268f })
        {
            Vector3 p = MetroRailOffset(station, 2.84f, .06f);
            Transform platform = MakePropRoot("Service platform", line);
            platform.SetPositionAndRotation(p, Quaternion.LookRotation(MetroRailTangent(station)));
            SkinBlock("Station platform", platform, Vector3.zero, new Vector3(1.3f, .38f, 6.5f), concrete);
            SkinBlock("Platform safety line", platform, new Vector3(-.54f, .21f, 0f),
                new Vector3(.09f, .035f, 6.29f), safetyEdge);
            for (int post = -1; post <= 1; post += 2)
                SkinBlock("Platform lamp", platform, new Vector3(.44f, .43f, post * 2.04f),
                    new Vector3(.14f, .54f, .19f), glass);
        }

        for (int i = 0; i < 3; i++)
            metroWestbound.Add(CreateMetroTrain(line, "Westbound service", dark, trainShell, livery, glass));
        metroEastboundAhead = CreateMetroTrain(line, "Leading eastbound service", dark, trainShell, livery, glass);
        metroEastboundBehind = CreateMetroTrain(line, "Following eastbound service", dark, trainShell, livery, glass);
        metroJourneyTrain = CreateMetroTrain(line, "Station 1 to Station 2", dark, trainShell, livery, glass, metroPassengerDoors);
        metroArrivalStation = points[points.Length - 1].x + 4.5f;
        metroBoardingFocus = BuildMetroStation(line, MetroBoardingStation, "STATION 1", concrete, safetyEdge, glass);
        metroArrivalFocus = BuildMetroStation(line, metroArrivalStation, "STATION 2", concrete, safetyEdge, glass);
        BuildMetroPassengers(line, MetroBoardingStation, metroBoarding);
        BuildMetroPassengers(line, metroArrivalStation, metroAlighting);
        UpdateMetroRailway(Time.unscaledTimeAsDouble);
    }

    private Vector3 BuildMetroStation(Transform line, float stop, string name, Material structure, Material safety, Material light)
    {
        float middle = stop - MetroCarSpacing;
        Vector3 position = MetroRailOffset(middle, 2.77f, .075f);
        Transform platform = MakePropRoot(name, line);
        platform.SetPositionAndRotation(position, Quaternion.LookRotation(MetroRailTangent(middle)));
        SkinBlock("Passenger platform", platform, Vector3.zero, new Vector3(1.87f, .39f, 13.50f), structure);
        SkinBlock("Tactile strip", platform, new Vector3(-.77f, .204f, 0f),
            new Vector3(.16f, .024f, 13.30f), safety);
        for (int i = -2; i <= 2; i++)
        {
            float along = i * 2.8f;
            SkinBlock("Platform lamp stand", platform, new Vector3(.79f, .51f, along),
                new Vector3(.19f, .67f, .21f), structure);
            SkinBlock("Platform lamp", platform, new Vector3(.78f, .865f, along),
                new Vector3(.25f, .10f, .28f), light);
        }
        Transform board = SkinBlock("Station sign", platform, new Vector3(.86f, .68f, -4.75f),
            new Vector3(.14f, .68f, 2.95f), structure);
        Transform letter = MakePropRoot("Station number", platform);
        letter.position = board.position;
        letter.rotation = Quaternion.LookRotation(TideglassCameraRotation * Vector3.forward, Vector3.up);
        letter.position -= letter.forward * .28f;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var text = letter.gameObject.AddComponent<TextMesh>();
        text.font = font;
        text.text = name;
        text.anchor = TextAnchor.MiddleCenter;
        text.fontStyle = FontStyle.Bold;
        text.fontSize = 76;
        text.characterSize = .045f;
        text.color = new Color(.82f, .93f, 1f);
        letter.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        return position;
    }

    private void BuildMetroPassengers(Transform line, float stop, List<MetroPassenger> passengers)
    {
        Material[] clothing =
        {
            MakeMaterial(new Color(.30f, .71f, .81f)), MakeMaterial(new Color(.96f, .55f, .31f)),
            MakeMaterial(new Color(.67f, .46f, .87f)), MakeMaterial(new Color(.58f, .76f, .46f))
        };
        Material face = MakeMaterial(new Color(.88f, .72f, .58f));
        for (int car = 0; car < metroJourneyTrain.Length; car++)
        {
            float station = stop - car * MetroCarSpacing;
            Vector3 forward = MetroRailTangent(station);
            Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
            Vector3 berth = MetroRailOffset(station, MetroTrackOffset, 0f);
            for (int rank = 0; rank < 3; rank++)
            {
                Transform model = MakePropRoot("Cube passenger", line);
                Material jacket = clothing[(car * 3 + rank) % clothing.Length];
                SkinBlock("Passenger coat", model, Vector3.up * .136f, new Vector3(.24f, .27f, .21f), jacket);
                SkinBlock("Passenger head", model, Vector3.up * .339f, Vector3.one * .156f, face);
                passengers.Add(new MetroPassenger
                {
                    Model = model,
                    Wait = berth + side * (1.10f + rank * .22f) + forward * ((rank - 1) * .44f) + Vector3.up * .28f,
                    Door = berth + side * .755f + forward * ((rank - 1) * .16f) + Vector3.up * .35f,
                    Inside = berth + side * .15f + forward * ((rank - 1) * .16f) + Vector3.up * .39f,
                    Stagger = rank + car * .24f
                });
            }
        }
    }

    private static void PoseMetroPassengers(List<MetroPassenger> passengers, float time, bool alighting)
    {
        foreach (MetroPassenger passenger in passengers)
        {
            float first = alighting ? 1.32f + passenger.Stagger * .21f : .075f + passenger.Stagger * .067f;
            float progress = Mathf.Clamp01((time - first) / (alighting ? .88f : .241f));
            bool visible = alighting ? time >= first : progress < 1f;
            if (passenger.Model.gameObject.activeSelf != visible)
                passenger.Model.gameObject.SetActive(visible);
            if (!visible)
                continue;
            Vector3 from = alighting ? passenger.Inside : passenger.Wait;
            Vector3 to = alighting ? passenger.Wait : passenger.Inside;
            Vector3 position = progress < .54f
                ? Vector3.Lerp(from, passenger.Door, Mathf.SmoothStep(0f, 1f, progress / .54f))
                : Vector3.Lerp(passenger.Door, to, Mathf.SmoothStep(0f, 1f, (progress - .54f) / .46f));
            Vector3 heading = to - from;
            heading.y = 0f;
            position.y += .025f * Mathf.Abs(Mathf.Sin(progress * Mathf.PI * 4f)) * Mathf.Sin(progress * Mathf.PI);
            passenger.Model.SetPositionAndRotation(position, Quaternion.LookRotation(heading));
        }
    }

    private void BuildMetroRailStrip(Transform parent, string label, float lateral, float width, float height, Material material)
    {
        int sections = Mathf.CeilToInt(MetroRailEnd - MetroRailStart);
        var vertices = new Vector3[(sections + 1) * 2];
        var faces = new int[sections * 6];
        for (int i = 0; i <= sections; i++)
        {
            float station = Mathf.Lerp(MetroRailStart, MetroRailEnd, i / (float)sections);
            vertices[2 * i] = MetroRailOffset(station, lateral - width * .5f, height);
            vertices[2 * i + 1] = MetroRailOffset(station, lateral + width * .5f, height);
            if (i < sections)
                WriteMetroQuad(faces, i * 6, i * 2, i * 2 + 2, i * 2 + 3, i * 2 + 1);
        }
        SkinMesh(label, parent, Facets(label, vertices, faces), material);
    }

    private void BuildMetroSleepers(Transform parent, float lateral, Material material)
    {
        const float spacing = .82f;
        int count = Mathf.FloorToInt((MetroRailEnd - MetroRailStart) / spacing);
        var vertices = new Vector3[count * 4];
        var faces = new int[count * 6];
        for (int i = 0; i < count; i++)
        {
            float center = MetroRailStart + (i + .5f) * spacing;
            int v = i * 4;
            vertices[v] = MetroRailOffset(center - .11f, lateral - .74f, .085f);
            vertices[v + 1] = MetroRailOffset(center + .11f, lateral - .74f, .085f);
            vertices[v + 2] = MetroRailOffset(center + .11f, lateral + .74f, .085f);
            vertices[v + 3] = MetroRailOffset(center - .11f, lateral + .74f, .085f);
            WriteMetroQuad(faces, i * 6, v, v + 1, v + 2, v + 3);
        }
        SkinMesh("Track sleepers", parent, Facets("Track sleepers", vertices, faces), material);
    }

    private static void WriteMetroQuad(int[] indices, int at, int a, int b, int c, int d)
    {
        indices[at] = a; indices[at + 1] = b; indices[at + 2] = c;
        indices[at + 3] = a; indices[at + 4] = c; indices[at + 5] = d;
    }

    private Transform[] CreateMetroTrain(Transform parent, string label, Material underbody, Material shell, Material stripe,
        Material glass, List<Transform> doors = null)
    {
        Transform set = MakePropRoot(label, parent);
        var cars = new Transform[3];
        for (int i = 0; i < cars.Length; i++)
        {
            cars[i] = MakePropRoot(i == 0 ? "Cab car" : "Passenger car", set);
            BuildMetroCar(cars[i], underbody, shell, stripe, glass, i == 0, doors);
        }
        return cars;
    }

    private static void PlaceMetroTrain(Transform[] cars, float station, float lateral, int direction = 1)
    {
        for (int i = 0; i < cars.Length; i++)
        {
            float carStation = station - direction * i * MetroCarSpacing;
            cars[i].SetPositionAndRotation(MetroRailOffset(carStation, lateral, .11f),
                Quaternion.LookRotation(MetroRailTangent(carStation) * direction));
        }
    }

    private void UpdateMetroRailway(double clock)
    {
        const float range = MetroTrafficEnd - MetroTrafficStart;
        float phase = (float)(clock * MetroWestboundSpeed % range);
        float separation = range / metroWestbound.Count;
        for (int i = 0; i < metroWestbound.Count; i++)
        {
            float station = MetroTrafficEnd - Mathf.Repeat(phase + i * separation, range);
            PlaceMetroTrain(metroWestbound[i], station, -MetroTrackOffset, -1);
        }

        bool arriving = state == RunState.Ending || state == RunState.Finished;
        float intro = state == RunState.Intro ? IntroProgress() : state == RunState.Ready ? 0f : 1f;
        float arrivalAge = arriving ? Mathf.Max(0f, (float)(clock - sequenceStart)) : 0f;
        double score = arriving ? runLength : state == RunState.Ready || state == RunState.Intro
            ? (intro - 1d) * MetroChart.LeadIn : runOffset + lastMotionSample;
        float stationOnTrip = MetroJourneyStation(score);
        PlaceMetroTrain(metroJourneyTrain, stationOnTrip, MetroTrackOffset);
        PlaceMetroThroughService(metroEastboundAhead, stationOnTrip + MetroServiceSpacing);
        PlaceMetroThroughService(metroEastboundBehind, stationOnTrip - MetroServiceSpacing);

        float doorOpening = arriving ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.65f, 1.25f, arrivalAge)) :
            1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, .74f, intro));
        for (int i = 0; i < metroPassengerDoors.Count; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f;
            metroPassengerDoors[i].localPosition = new Vector3(.688f, .57f, side * (.223f + .46f * doorOpening));
        }

        PoseMetroPassengers(metroBoarding, intro, false);
        PoseMetroPassengers(metroAlighting, arrivalAge, true);
    }

    private static void PlaceMetroThroughService(Transform[] cars, float station)
    {
        bool onScene = station >= MetroTrafficStart && station <= MetroTrafficEnd;
        GameObject train = cars[0].parent.gameObject;
        if (train.activeSelf != onScene)
            train.SetActive(onScene);
        if (onScene)
            PlaceMetroTrain(cars, station, MetroTrackOffset);
    }

    private float MetroJourneyStation(double score)
    {
        const float acceleration = 2.25f;
        const float braking = 3.75f;
        float lead = (float)MetroChart.LeadIn * (1f - MetroDispatchProgress);
        float duration = (float)MetroChart.Duration + lead;
        float t = Mathf.Clamp((float)score + lead, 0f, duration);
        float runningDistance = duration - (acceleration + braking) * .5f;
        float remaining = duration - t;
        float distance = t < acceleration ? .5f * t * t / acceleration :
            remaining < braking ? runningDistance - .5f * remaining * remaining / braking : t - acceleration * .5f;
        return Mathf.Lerp(MetroBoardingStation, metroArrivalStation, distance / runningDistance);
    }
}
