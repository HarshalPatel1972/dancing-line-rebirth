using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay
{
    private readonly List<MetroGate> metroGates = new List<MetroGate>();
    private readonly List<Transform> metroSweepBars = new List<Transform>();
    private readonly List<MeshRenderer> metroSequencers = new List<MeshRenderer>();
    private Material metroHeadlamps;
    private Material metroNeon;
    private Material metroWarm;
    private MaterialPropertyBlock metroLampColor;

    private sealed class MetroGate
    {
        public double Cue;
        public Transform Frame;
        public Transform Left;
        public Transform Right;
        public Transform Beam;
        public Transform Cart;
        public Material Signal;
        public float Lane;

        public float Opening(double scoreTime)
        {
            float distance = (float)System.Math.Abs(scoreTime - Cue);
            return 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.19f, .45f, distance));
        }

        public float LeafCenter(float opening) => Lane * (.25f + .65f * opening);
        public float BeamHeight(float opening) => .26f + 1.62f * opening;
        public float CartCenter(float opening) => Lane * 1.30f * opening;
    }

    private float MetroLandingWidth(int point)
    {
        if (point == 0)
            return 3.0f;
        if (point == points.Length - 1)
            return 8.2f;
        return Mathf.Max(RouteWidth(point - 1), RouteWidth(point));
    }

    private void BuildMetroDeck()
    {
        Material[] asphalt =
        {
            MakeMaterial(new Color(.20f, .30f, .38f)),
            MakeMaterial(new Color(.16f, .23f, .36f)),
            MakeMaterial(new Color(.23f, .24f, .41f)),
            MakeMaterial(new Color(.30f, .18f, .31f))
        };
        Material edge = MakeMaterial(new Color(1f, .75f, .43f), true);
        Material railBlue = MakeMaterial(new Color(.36f, .74f, .89f), true);
        Material railViolet = MakeMaterial(new Color(.77f, .48f, .90f), true);
        Material railRed = MakeMaterial(new Color(1f, .47f, .34f), true);
        Material sidewall = MakeMaterial(new Color(.11f, .126f, .21f));
        Material splice = MakeMaterial(new Color(.10f, .14f, .21f));

        for (int i = 0; i < points.Length; i++)
        {
            float width = MetroLandingWidth(i);
            double time = i == 0 ? 0d : i == points.Length - 1 ? runLength : LayoutMarks[i - 1];
            int district = time < 10d ? 0 : time < 22d ? 1 : time < 40d ? 2 : 3;
            Vector3 point = points[i];
            geometryParent = courseGroups[i];
            Block("Switch plate", point - Vector3.up * .11f, new Vector3(width, .22f, width), asphalt[district]);
            road.Add(new RoadSurface(Footprint(point, width, width), point, point, i));
            if (i == points.Length - 1)
                break;

            Vector3 axis = Directions[RouteHeadings[i]];
            Vector3 a = point + axis * (width * .5f);
            Vector3 b = points[i + 1] - axis * (MetroLandingWidth(i + 1) * .5f);
            float length = Vector3.Dot(b - a, axis);
            float lane = RouteWidth(i);
            Vector3 midpoint = (a + b) * .5f;
            Rect bounds = axis.x == 0f ? Footprint(midpoint, lane, length) : Footprint(midpoint, length, lane);
            road.Add(new RoadSurface(bounds, a, b, i));
            Slab("Service walk", a, b, lane, .22f, asphalt[district]);
            Slab("Suspended torsion beam", a - Vector3.up * .24f, b - Vector3.up * .24f, lane * .62f, .43f, sidewall);
            Vector3 side = Vector3.Cross(Vector3.up, axis) * (lane * .5f - .053f);
            Vector3 lift = Vector3.up * .013f;
            Material line = district == 0 ? railBlue : district == 2 ? railViolet : district == 3 ? railRed : edge;
            Slab("Platform warning edge", a + side + lift, b + side + lift, .055f, .014f, line);
            Slab("Platform warning edge", a - side + lift, b - side + lift, .055f, .014f, edge);
            if (length > 1.35f)
            {
                int ties = district >= 2 ? Mathf.FloorToInt(length / .54f) : 1;
                for (int tie = 0; tie < ties; tie++)
                {
                    float t = (tie + .5f) / ties;
                    Vector3 center = Vector3.Lerp(a, b, t) + lift;
                    Slab("Insulated deck joint", center - axis * .039f, center + axis * .039f,
                        lane * .79f, .010f, splice);
                }
            }
        }
        geometryParent = null;
    }

    private void BuildMetroVenue()
    {
        Material pier = MakeMaterial(new Color(.128f, .148f, .223f));
        Material slate = MakeMaterial(new Color(.107f, .166f, .25f));
        Material dark = MakeMaterial(new Color(.057f, .080f, .14f));
        Material signalGold = MakeMaterial(new Color(.89f, .54f, .16f), true);
        Material white = MakeMaterial(new Color(.72f, .92f, 1f), true);
        Material red = MakeMaterial(new Color(1f, .23f, .26f), true);
        metroHeadlamps = MakeMaterial(new Color(.29f, .76f, .99f), true);
        metroNeon = MakeMaterial(new Color(.96f, .21f, .32f), true);
        metroWarm = signalGold;
        metroLampColor = new MaterialPropertyBlock();
        BuildMetroRailway(pier, slate, dark, red, white);
        BuildMetroCity(slate, pier, dark, signalGold);

        var random = new System.Random(762);
        for (int i = 0; i < points.Length; i += 4)
        {
            Vector3 p = points[i];
            geometryParent = courseGroups[i];
            float foundation = -5.2f;
            if (!NearMetroRails(p, .65f))
            {
                float height = p.y - foundation;
                Block("Pier concrete", p - Vector3.up * (height * .5f + .31f),
                    new Vector3(.60f, height, .60f), pier);
                Block("Pier bearing", p - Vector3.up * .42f, new Vector3(.92f, .26f, .92f), slate);
            }
            int span = Mathf.Min(i, RouteHeadings.Length - 1);
            Vector3 axis = Directions[RouteHeadings[span]];
            Vector3 side = Vector3.Cross(Vector3.up, axis);

            if (i % 8 != 0 || i == points.Length - 1)
                continue;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float offset = 5.8f + (float)random.NextDouble() * 4f;
                Vector3 site = p + side * (sign * offset) + axis * (float)(random.NextDouble() * 4.0d - 2.0d);
                if (ForgeRoadDistance(site) < 4.35f || NearMetroRails(site, 2.15f))
                    continue;
                float top = p.y + (i < 40 ? .48f : i < 130 ? 1.25f : .20f);
                BuildMetroBuilding(site, foundation, top, slate, pier, i % 16 == 0 ? metroNeon : metroHeadlamps);
            }
        }

        for (int i = 0; i < MetroChart.Crossings.Length; i++)
            BuildMetroCrossing(MetroChart.Crossings[i], i % 3, pier, red, white);

        foreach (double cue in new[] { 1.7d, 8.9d, 14.2d, 20.5d, 26.1d, 33.5d, 42.3d, 47.1d, 53.4d, 56.5d })
        {
            int segment = RouteSegmentAt(cue);
            Vector3 facing = Directions[RouteHeadings[segment]];
            Vector3 perpendicular = Vector3.Cross(Vector3.up, facing);
            Vector3 where = FindForgeFixture(points[segment], perpendicular, 3.85f);
            if (NearMetroRails(where, 1.4f))
                continue;
            geometryParent = courseGroups[segment];
            if (cue < 23d)
                BuildMetroPlatform(where, facing, pier, white, red);
            else if (cue < 42d)
                BuildMetroSignalBank(where, facing, dark, metroHeadlamps);
            else
                BuildMetroPlatform(where, facing, pier, metroNeon, signalGold);
        }

        geometryParent = courseGroups[0];
        Vector3 launch = points[0];
        launchRing = WaterRing("Station departure lights", red, launch + Vector3.up * .046f);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 plinth = launch + new Vector3(2.6f * side, .36f, -.88f);
            Block("Entrance sign base", plinth, new Vector3(.58f, 1.43f, 2.3f), pier);
            Block("Entrance sign light", plinth + Vector3.up * .74f, new Vector3(.60f, .08f, 2.3f), signalGold);
        }

        geometryParent = courseGroups[points.Length - 1];
        Vector3 finish = points[points.Length - 1];
        Vector3 direction = Directions[RouteHeadings[RouteHeadings.Length - 1]];
        Vector3 transverse = Vector3.Cross(Vector3.up, direction);
        Quaternion rotation = Quaternion.LookRotation(direction);
        arrivalSocket = finish + direction * 1.76f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 rail = finish + transverse * (side * 2.15f);
            Block("Departure rail base", rail + direction * 1.12f, new Vector3(.37f, .16f, 7.1f), dark).rotation = rotation;
            for (int i = 0; i < 7; i++)
            {
                Transform bar = Block("Departure sequencer", rail + direction * (i - 2.0f) + Vector3.up * .10f,
                    new Vector3(.43f, .074f, .66f), white);
                bar.rotation = rotation;
                metroSweepBars.Add(bar);
            }
        }
        arrivalBeam = Block("Departure signal", arrivalSocket + Vector3.up * 1.2f, Vector3.one * .46f, red);
        arrivalRing = WaterRing("Dispatch pulse", signalGold, arrivalSocket + Vector3.up * .045f);
        geometryParent = null;
        splashRing = WaterRing("Electrical discharge", metroHeadlamps, Vector3.zero);
        BuildTurnGuides();
    }

    private void BuildMetroCity(Material blocks, Material stone, Material asphalt, Material lamps)
    {
        Vector3 low = points[0], high = points[0];
        foreach (Vector3 p in points)
        {
            low = Vector3.Min(p, low);
            high = Vector3.Max(p, high);
        }
        Vector3 middle = (low + high) * .5f;
        Block("City street grid", new Vector3(middle.x, -5.61f, middle.z),
            new Vector3(high.x - low.x + 52f, .55f, high.z - low.z + 48f), asphalt);
        const float cell = 9.5f;
        int row = 0;
        for (float x = low.x - 21f; x < high.x + 22f; x += cell, row++)
        {
            int column = 0;
            for (float z = low.z - 21f; z < high.z + 22f; z += cell, column++)
            {
                Vector3 p = new Vector3(x, -5.20f, z);
                float distance = ForgeRoadDistance(p);
                if (distance > 21f)
                    continue;
                Material parcel = (row + column) % 3 == 0 ? stone : blocks;
                Block("City parcel", p, new Vector3(cell - 1.05f, .23f, cell - 1.05f), parcel);
                if (distance > 5.5f && (row * 3 + column) % 4 == 0)
                {
                    Vector3 tower = p + new Vector3((column % 3 - 1) * 1.22f, 0f, (row % 3 - 1) * .93f);
                    if (!NearMetroRails(tower, 2.15f))
                        BuildMetroBuilding(tower, p.y, p.y + 1.55f + ((row * 17 + column * 23) % 5) * .56f,
                            blocks, stone, (row + column) % 2 == 0 ? metroHeadlamps : metroNeon);
                }
                if ((row + column) % 2 == 0)
                {
                    for (int marker = -1; marker <= 1; marker++)
                        Block("Street crossing mark", p + new Vector3(cell * .42f + marker * .21f, .145f, cell * .44f),
                            new Vector3(.097f, .019f, .65f), lamps);
                }
            }
        }
    }

    private void BuildMetroPlatform(Vector3 where, Vector3 axis, Material structure, Material canopy, Material marker)
    {
        Transform depot = MakePropRoot("Express platform", geometryParent);
        depot.SetPositionAndRotation(where - Vector3.up * 1.28f, Quaternion.LookRotation(axis));
        SkinBlock("Loading island", depot, Vector3.zero, new Vector3(2.07f, .36f, 5.25f), structure);
        SkinBlock("Platform sign", depot, new Vector3(.12f, 1.2f, 0f), new Vector3(.23f, .65f, 2.28f), structure);
        SkinBlock("Platform sign lamp", depot, new Vector3(.12f, 1.55f, 0f), new Vector3(.25f, .07f, 2.31f), canopy);
        for (int i = -2; i <= 2; i++)
        {
            SkinBlock("Platform directional mark", depot, new Vector3(-.76f, .19f, i * .82f),
                new Vector3(.054f, .020f, .36f), marker);
            if (i % 2 == 0)
                SkinBlock("Shelter rib", depot, new Vector3(.54f, .83f, i * 1.10f),
                    new Vector3(.10f, 1.31f, .16f), structure);
        }
    }

    private void BuildMetroSignalBank(Vector3 where, Vector3 axis, Material structure, Material lamp)
    {
        Transform signals = MakePropRoot("Interlocking signal bank", geometryParent);
        signals.SetPositionAndRotation(where - Vector3.up * .95f, Quaternion.LookRotation(axis));
        SkinBlock("Signal footing", signals, Vector3.zero, new Vector3(1.7f, .27f, 4.64f), structure);
        for (int i = -3; i <= 3; i++)
        {
            float height = .65f + (3 - Mathf.Abs(i)) * .18f;
            Vector3 point = new Vector3(0f, height * .5f, i * .58f);
            SkinBlock("Interlocking vane", signals, point, new Vector3(.40f, height, .31f), structure);
            Transform head = SkinBlock("Signal bank lamp", signals, point + Vector3.up * (height * .5f),
                new Vector3(.43f, .12f, .32f), lamp);
            metroSequencers.Add(head.GetComponent<MeshRenderer>());
        }
    }

    private void BuildMetroBuilding(Vector3 where, float foundation, float top, Material walls, Material roof, Material lights)
    {
        float height = Mathf.Max(1.2f, top - foundation);
        Vector3 core = new Vector3(where.x, foundation + height * .5f, where.z);
        Block("Service tower", core, new Vector3(3.5f, height, 2.65f), walls);
        Block("Service tower parapet", core + Vector3.up * (height * .5f), new Vector3(3.67f, .19f, 2.82f), roof);
        for (int row = 0; row < Mathf.Min(5, Mathf.CeilToInt(height / 1.22f)); row++)
        {
            Vector3 y = Vector3.up * (row * .76f + .46f + foundation - core.y);
            Block("Platform windows", core + y - Vector3.forward * 1.33f, new Vector3(2.64f, .14f, .033f), lights);
            Block("Platform windows", core + y - Vector3.right * 1.755f, new Vector3(.033f, .14f, 1.82f), lights);
        }
    }

    private static void BuildMetroCar(Transform car, Material underbody, Material shell, Material stripe, Material glass,
        bool leading, List<Transform> doors)
    {
        Vector3 center = Vector3.up * .61f;
        SkinBlock("Express undercarriage", car, center + Vector3.down * .27f, new Vector3(1.23f, .28f, 3.85f), underbody);
        if (doors == null)
            SkinBlock("Express aluminium shell", car, center, new Vector3(1.35f, .70f, 3.76f), shell);
        else
        {
            SkinBlock("Car interior floor", car, new Vector3(0f, .235f, 0f), new Vector3(1.35f, .09f, 3.76f), underbody);
            SkinBlock("Doorway header", car, new Vector3(.622f, .884f, 0f), new Vector3(.109f, .16f, .95f), shell);
            SkinBlock("Cab side", car, new Vector3(-.56f, .61f, 0f), new Vector3(.23f, .72f, 3.76f), shell);
            for (int side = -1; side <= 1; side += 2)
            {
                SkinBlock("Car end section", car, center + Vector3.forward * (side * 1.188f),
                    new Vector3(1.35f, .70f, 1.38f), shell);
                Transform door = MakeMetroDoor(car, side, shell, glass);
                doors.Add(door);
            }
        }
        SkinBlock("Express roof", car, center + Vector3.up * .37f, new Vector3(1.18f, .18f, 3.52f), shell);
        for (int side = -1; side <= 1; side += 2)
        {
            if (side < 0 || doors == null)
                SkinBlock("Express livery", car, center + new Vector3(side * .68f, -.15f, 0f),
                    new Vector3(.034f, .10f, 3.57f), stripe);
            for (int j = -1; j <= 1; j++)
            {
                if (side > 0 && doors != null && j == 0)
                    continue;
                SkinBlock("Express window", car, center + new Vector3(side * .68f, .14f, j * 1.08f),
                    new Vector3(.035f, .24f, .73f), glass);
            }
            for (int bogie = -1; bogie <= 1; bogie += 2)
                SkinBlock("Bogie", car, new Vector3(side * .45f, .16f, bogie * 1.22f),
                    new Vector3(.21f, .22f, .67f), underbody);
        }
        if (leading)
        {
            SkinBlock("Cab windshield", car, center + new Vector3(0f, .17f, 1.89f),
                new Vector3(1.06f, .25f, .035f), underbody);
            SkinBlock("Headlights", car, center + new Vector3(0f, -.16f, 1.92f),
                new Vector3(1.0f, .068f, .045f), glass);
        }
    }

    private static Transform MakeMetroDoor(Transform car, int side, Material shell, Material glass)
    {
        Transform door = new GameObject("Sliding passenger door").transform;
        door.SetParent(car, false);
        door.localPosition = new Vector3(.688f, .57f, side * .223f);
        SkinBlock("Exterior door leaf", door, Vector3.zero, new Vector3(.041f, .61f, .44f), shell);
        SkinBlock("Door window", door, new Vector3(.025f, .14f, 0f),
            new Vector3(.014f, .16f, .23f), glass);
        return door;
    }

    private void BuildMetroCrossing(double cue, int kind, Material structure, Material stripe, Material bolts)
    {
        int segment = RouteSegmentAt(cue);
        double start = segment == 0 ? 0d : LayoutMarks[segment - 1];
        Vector3 axis = Directions[RouteHeadings[segment]];
        Vector3 point = points[segment] + axis * ((float)(cue - start) * Speed);
        TryRoadHeight(point, out point.y);
        float lane = RouteWidth(segment);
        var gate = new MetroGate
        {
            Cue = cue,
            Lane = lane,
            Frame = MakePropRoot(kind == 0 ? "Sliding crossing gate" : kind == 1 ? "Lifting crossing gate" :
                "Inspection cart crossing", courseGroups[segment]),
            Signal = MakeMaterial(new Color(1f, .30f, .22f), true)
        };
        gate.Frame.SetPositionAndRotation(point, Quaternion.LookRotation(axis));
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * (lane * 1.20f);
            SkinBlock("Crossing guide column", gate.Frame, new Vector3(x, .88f, 0f),
                new Vector3(.24f, 2.01f, .39f), structure);
            SkinBlock("Crossing lamp", gate.Frame, new Vector3(x, 1.79f, -.02f),
                new Vector3(.29f, .15f, .43f), gate.Signal);
            SkinBlock("Approach stripe", gate.Frame, new Vector3(side * (lane * .5f - .09f), .045f, -.91f),
                new Vector3(.085f, .036f, 1.2f), gate.Signal);
            if (kind != 0)
                continue;
            Transform leaf = MakePropRoot("Crossing shutter", gate.Frame);
            SkinBlock("Shutter body", leaf, Vector3.zero, new Vector3(lane * .55f, .39f, .30f), stripe);
            SkinBlock("Shutter reflector", leaf, Vector3.up * .09f + Vector3.back * .154f,
                new Vector3(lane * .40f, .035f, .015f), bolts);
            if (side < 0)
                gate.Left = leaf;
            else
                gate.Right = leaf;
        }
        if (kind == 1)
        {
            gate.Beam = MakePropRoot("Lift beam", gate.Frame);
            SkinBlock("Crossing beam", gate.Beam, Vector3.zero, new Vector3(lane * 2.38f, .33f, .30f), stripe);
            for (int i = -2; i <= 2; i++)
                SkinBlock("Crossing reflector", gate.Beam, new Vector3(i * lane * .39f, 0f, -.154f),
                    new Vector3(.06f, .33f, .023f), bolts).localRotation = Quaternion.Euler(0f, 0f, -32f);
        }
        if (kind == 2)
        {
            gate.Cart = MakePropRoot("Inspection cart", gate.Frame);
            SkinBlock("Guide rail", gate.Frame, new Vector3(lane * .47f, -.068f, 0f),
                new Vector3(lane * 2.18f, .13f, .22f), structure);
            SkinBlock("Inspection cart body", gate.Cart, Vector3.zero, new Vector3(lane * .87f, .38f, .46f), stripe);
            SkinBlock("Inspection cart stripe", gate.Cart, Vector3.back * .24f, new Vector3(lane * .73f, .074f, .026f), bolts);
        }
        metroGates.Add(gate);
    }

    private bool HitsMetroGate(Vector3 position, double scoreTime)
    {
        const float headRadius = .11f;
        foreach (MetroGate gate in metroGates)
        {
            if ((position - gate.Frame.position).sqrMagnitude > 2.25f)
                continue;
            Vector3 local = gate.Frame.InverseTransformPoint(position + Vector3.up * HeadHeight);
            float depth = gate.Cart == null ? .15f : .23f;
            if (Mathf.Abs(local.z) > depth + headRadius)
                continue;
            float opening = gate.Opening(scoreTime);
            if (gate.Beam != null)
            {
                if (Mathf.Abs(local.x) < gate.Lane * 1.19f + headRadius &&
                    Mathf.Abs(local.y - gate.BeamHeight(opening)) < .165f + headRadius)
                    return true;
            }
            else if (gate.Cart != null)
            {
                if (Mathf.Abs(local.x - gate.CartCenter(opening)) < gate.Lane * .435f + headRadius &&
                    Mathf.Abs(local.y - .26f) < .19f + headRadius)
                    return true;
            }
            else if (Mathf.Abs(local.y - .27f) < .195f + headRadius &&
                Mathf.Abs(Mathf.Abs(local.x) - gate.LeafCenter(opening)) < gate.Lane * .275f + headRadius)
                return true;
        }
        return false;
    }

    private void AnimateMetro()
    {
        double time = runOffset + lastMotionSample;
        if (state == RunState.Intro || state == RunState.Ending)
            time = (double)audioSource.timeSamples / music.frequency - scoreLead;
        foreach (MetroGate gate in metroGates)
        {
            float opening = gate.Opening(time);
            float urgency = Mathf.InverseLerp(1.08f, .42f, (float)(gate.Cue - time));
            Color warning = Color.Lerp(new Color(.64f, .22f, .17f), new Color(1f, .70f, .24f), urgency);
            gate.Signal.color = Color.Lerp(warning, new Color(.43f, 1f, .79f), opening);
            if (gate.Beam != null)
                gate.Beam.localPosition = Vector3.up * gate.BeamHeight(opening);
            else if (gate.Cart != null)
                gate.Cart.localPosition = new Vector3(gate.CartCenter(opening), .26f, 0f);
            else
            {
                float x = gate.LeafCenter(opening);
                gate.Left.localPosition = new Vector3(-x, .27f, 0f);
                gate.Right.localPosition = new Vector3(x, .27f, 0f);
            }
        }
        float beat = (float)(time / MetroChart.Beat);
        float pulse = Mathf.Pow(.5f + .5f * Mathf.Cos(beat * 2f * Mathf.PI), 5f);
        metroHeadlamps.color = Color.Lerp(new Color(.28f, .66f, .95f), new Color(.62f, .90f, 1f), pulse);
        metroNeon.color = Color.Lerp(new Color(.63f, .13f, .30f), new Color(1f, .29f, .42f), pulse);
        for (int i = 0; i < metroSequencers.Count; i++)
        {
            float wave = Mathf.Pow(.5f + .5f * Mathf.Sin(beat * 2f * Mathf.PI - i * .75f), 4f);
            metroLampColor.SetColor("_Color", Color.Lerp(new Color(.18f, .40f, .70f), metroWarm.color, wave));
            metroSequencers[i].SetPropertyBlock(metroLampColor);
        }
        float ending = state == RunState.Ending || state == RunState.Finished
            ? Mathf.Max(0f, (float)(Time.unscaledTimeAsDouble - sequenceStart - 1.05d)) : 0f;
        UpdateMetroRailway(Time.unscaledTimeAsDouble);
        for (int i = 0; i < metroSweepBars.Count; i++)
        {
            bool lit = ending <= 0f || (i % 7) <= ending * 4f;
            metroSweepBars[i].gameObject.SetActive(lit);
        }
        ExpireTurnFeedback();
    }
}
