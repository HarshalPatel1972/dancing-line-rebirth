using System;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay
{
    private const string SignalStyleKey = "Tideglass.LineStyle";
    private const double CreditStart = 19.60d;
    private const double CreditEnd = 23.00d;
    private Transform geometryParent;
    private Transform[] courseGroups;
    private float[] revealStarts;
    private int revealedThrough = -1;
    private const float FinaleRevealLead = 0.50f;
    private const float FinaleSettleLead = 0.38f;
    private int firstFinaleSpan;
    private Transform[] finaleRoadRoots;
    private Renderer[][] finaleRenderers;
    private Vector3[] finaleSlideOffsets;
    private bool[] finaleVisible;
    private readonly System.Random finaleRandom = new System.Random();
    private Transform waterCurrent;
    private Transform creditBoard;
    private TextMesh[] creditText;
    private readonly List<MovingFin> movingFins = new List<MovingFin>();
    private readonly List<MovingGate> movingGates = new List<MovingGate>();
    private readonly List<TidalFerry> tidalFerries = new List<TidalFerry>();
    private readonly List<TidalWheel> tidalWheels = new List<TidalWheel>();
    private enum TurnGrade { Bad, Good, Perfect }
    private static readonly Color[] TurnGradeColors =
    {
        new Color(1f, 0.37f, 0.31f), new Color(1f, 0.72f, 0.22f), new Color(0.38f, 1f, 0.56f)
    };
    private static readonly string[] TurnGradeLabels = { "Bad timing", "Good", "Perfect" };
    private MeshRenderer[] turnGuides;
    private double[] turnGuideExpires;
    private Mesh leftTurnDots;
    private Mesh rightTurnDots;
    private MaterialPropertyBlock turnGuideColor;
    private TurnGrade turnGrade;
    private double turnFeedbackUntil;

    private Material[] styleHeads;
    private Material[] styleTrails;
    private int selectedLine;
    private GUIStyle scoreNumber;
    private static readonly Color MenuAccent = new Color(0.46f, 0.82f, 0.97f);
    private static readonly Color MenuSurface = new Color(0.045f, 0.082f, 0.132f, 0.97f);
    private static readonly SignalStyle[] SignalStyles =
    {
        new SignalStyle("Lantern", new Color(1f, 0.73f, 0.36f), 0.22f, 4.7f),
        new SignalStyle("Manta", new Color(0.36f, 0.91f, 0.97f), 0.12f, 5.5f),
        new SignalStyle("Prism", new Color(0.74f, 0.59f, 1f), 0.25f, 5.2f),
        new SignalStyle("Classic", new Color(0.75f, 0.93f, 0.88f), 0.28f, float.PositiveInfinity)
    };

    private readonly struct SignalStyle
    {
        public readonly string Name;
        public readonly Color Color;
        public readonly float Width;
        public readonly float Length;
        public SignalStyle(string name, Color color, float width, float length)
        {
            Name = name;
            Color = color;
            Width = width;
            Length = length;
        }
    }

    private readonly struct MovingFin
    {
        public readonly Transform Prop;
        public readonly Quaternion Rest;
        public readonly float Phase;

        public MovingFin(Transform prop, Quaternion rest, float phase)
        {
            Prop = prop;
            Rest = rest;
            Phase = phase;
        }
    }

    private readonly struct MovingGate
    {
        public readonly Transform Vane;
        public readonly Vector3 Rest;
        public readonly double Cue;
        public readonly int Index;

        public MovingGate(Transform vane, Vector3 rest, double cue, int index)
        {
            Vane = vane;
            Rest = rest;
            Cue = cue;
            Index = index;
        }
    }

    private readonly struct TidalFerry
    {
        public readonly Transform Boat;
        public readonly Vector3 Center;
        public readonly Vector3 Axis;
        public readonly float Phase;

        public TidalFerry(Transform boat, Vector3 center, Vector3 axis, float phase)
        {
            Boat = boat;
            Center = center;
            Axis = axis;
            Phase = phase;
        }
    }

    private readonly struct TidalWheel
    {
        public readonly Transform Rotor;
        public readonly Quaternion Rest;
        public readonly double Marker;

        public TidalWheel(Transform rotor, Quaternion rest, double marker)
        {
            Rotor = rotor;
            Rest = rest;
            Marker = marker;
        }
    }

    private Transform MakePropRoot(string label, Transform parent)
    {
        var root = new GameObject(label).transform;
        root.SetParent(parent, false);
        return root;
    }

    private void BuildTurnGuides()
    {
        leftTurnDots = IsSunforge ? CreateForgeGuide(-1f) : CreateTurnDots(-1f);
        rightTurnDots = IsSunforge ? CreateForgeGuide(1f) : CreateTurnDots(1f);
        turnGuides = new MeshRenderer[LayoutMarks.Length];
        turnGuideExpires = new double[turnGuides.Length];
        turnGuideColor = new MaterialPropertyBlock();
        Material muted = MakeMaterial(IsSunforge ? new Color(0.20f, 0.16f, 0.25f) : new Color(0.47f, 0.60f, 0.66f), true);
        for (int i = 0; i < turnGuides.Length; i++)
        {
            Vector3 incoming = Directions[RouteHeadings[i]];
            Vector3 outgoing = Directions[RouteHeadings[i + 1]];
            bool right = Vector3.Dot(outgoing, Vector3.Cross(Vector3.up, incoming)) > 0f;
            Transform dots = SkinMesh("Dotted turn guide", CourseRoadParent(i + 1), right ? rightTurnDots : leftTurnDots, muted);
            dots.SetPositionAndRotation(points[i + 1] + Vector3.up * 0.021f, Quaternion.LookRotation(incoming));
            turnGuides[i] = dots.GetComponent<MeshRenderer>();
        }
    }

    private static Mesh CreateForgeGuide(float side)
    {
        var vertices = new Vector3[12];
        var faces = new int[18];
        for (int i = 0; i < 3; i++)
        {
            float x = .08f + .125f * i;
            int v = i * 4;
            vertices[v] = new Vector3(side * x, 0f, -.33f);
            vertices[v + 1] = new Vector3(side * x, 0f, -.155f);
            vertices[v + 2] = new Vector3(side * (x + .075f), 0f, -.205f);
            vertices[v + 3] = new Vector3(side * (x + .075f), 0f, -.28f);
            int f = i * 6;
            faces[f] = v;
            faces[f + 1] = v + (side > 0f ? 1 : 2);
            faces[f + 2] = v + (side > 0f ? 2 : 1);
            faces[f + 3] = v;
            faces[f + 4] = v + (side > 0f ? 2 : 3);
            faces[f + 5] = v + (side > 0f ? 3 : 2);
        }
        return Facets("Furnace exit chevrons", vertices, faces);
    }

    private static Mesh CreateTurnDots(float side)
    {
        const int dots = 5;
        const int sides = 8;
        var vertices = new Vector3[dots * (sides + 1)];
        var triangles = new int[dots * sides * 3];
        Vector3 start = new Vector3(side * 0.15f, 0f, -0.54f);
        Vector3 control = new Vector3(side * 0.15f, 0f, -0.15f);
        Vector3 end = new Vector3(side * 0.54f, 0f, -0.15f);
        for (int dot = 0; dot < dots; dot++)
        {
            float t = dot / (dots - 1f);
            Vector3 center = Vector3.Lerp(Vector3.Lerp(start, control, t), Vector3.Lerp(control, end, t), t);
            int first = dot * (sides + 1);
            vertices[first] = center;
            for (int edge = 0; edge < sides; edge++)
            {
                float angle = edge * (2f * Mathf.PI / sides);
                vertices[first + edge + 1] = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.052f;
                int index = (dot * sides + edge) * 3;
                triangles[index] = first;
                triangles[index + 1] = first + (edge + 1) % sides + 1;
                triangles[index + 2] = first + edge + 1;
            }
        }
        var mesh = new Mesh { name = "Five inset turn dots", vertices = vertices, triangles = triangles };
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    private void GradeTurn(double tapTime)
    {
        int closest = -1;
        float nearest = 1.30f * 1.30f;
        for (int i = 0; i < turnGuides.Length; i++)
        {
            if (RouteHeadings[i] != heading || !courseGroups[i + 1].gameObject.activeInHierarchy)
                continue;
            float distance = (points[i + 1] - roadPosition).sqrMagnitude;
            if (distance >= nearest)
                continue;
            nearest = distance;
            closest = i;
        }

        double error = closest >= 0 ? Math.Abs(tapTime - LayoutMarks[closest]) : double.PositiveInfinity;
        turnGrade = error <= 0.045d ? TurnGrade.Perfect : error <= 0.095d ? TurnGrade.Good : TurnGrade.Bad;
        turnFeedbackUntil = Time.unscaledTimeAsDouble + 0.48d;
        if (closest < 0)
            return;
        turnGuideColor.SetColor("_Color", TurnGradeColors[(int)turnGrade]);
        turnGuides[closest].SetPropertyBlock(turnGuideColor);
        turnGuideExpires[closest] = turnFeedbackUntil;
    }

    private void ExpireTurnFeedback()
    {
        double now = Time.unscaledTimeAsDouble;
        for (int i = 0; i < turnGuides.Length; i++)
        {
            if (turnGuideExpires[i] == 0d || now < turnGuideExpires[i])
                continue;
            turnGuides[i].SetPropertyBlock(null);
            turnGuideExpires[i] = 0d;
        }
    }

    private void ResetTurnFeedback()
    {
        turnFeedbackUntil = 0d;
        for (int i = 0; i < turnGuides.Length; i++)
        {
            if (turnGuideExpires[i] == 0d)
                continue;
            turnGuides[i].SetPropertyBlock(null);
            turnGuideExpires[i] = 0d;
        }
    }

    private void DrawTurnFeedback(Rect panel)
    {
        Color previous = GUI.color;
        GUI.color = TurnGradeColors[(int)turnGrade];
        GUI.Label(new Rect(panel.center.x - 39f, panel.y + 7f, 130f, 23f), TurnGradeLabels[(int)turnGrade], hudText);
        GUI.color = previous;
    }

    private void CreateCourseGroups()
    {
        Transform root = MakePropRoot("Tideglass course sections", transform);
        courseGroups = new Transform[points.Length];
        revealStarts = new float[points.Length];
        for (int i = 0; i < points.Length; i++)
            courseGroups[i] = MakePropRoot($"Course section {i + 1}", root);
        if (IsLanternCoast)
        {
            firstFinaleSpan = TideglassChart.SegmentAt(DropCue);
            finaleRoadRoots = new Transform[LayoutMarks.Length - firstFinaleSpan + 1];
            for (int i = 0; i < finaleRoadRoots.Length; i++)
                finaleRoadRoots[i] = MakePropRoot("Sliding road section", courseGroups[firstFinaleSpan + i]);
        }
    }

    private Transform CourseRoadParent(int segment)
    {
        int timed = segment - firstFinaleSpan;
        return finaleRoadRoots != null && timed >= 0 && timed < finaleRoadRoots.Length
            ? finaleRoadRoots[timed] : courseGroups[segment];
    }

    private void UpdateCourseReveal(double distanceTime, bool reset)
    {
        if (!IsLanternCoast)
            return;
        int current = Array.BinarySearch(LayoutMarks, distanceTime);
        current = current < 0 ? ~current : current + 1;
        int ahead = Array.BinarySearch(LayoutMarks, distanceTime + 2.05d);
        ahead = ahead < 0 ? ~ahead : ahead + 1;
        int target = Mathf.Min(courseGroups.Length - 1, Mathf.Max(ahead + 1, current + 3));
        if (reset)
        {
            int first = Mathf.Max(0, current - 5);
            for (int i = 0; i < courseGroups.Length; i++)
            {
                courseGroups[i].localPosition = Vector3.zero;
                courseGroups[i].gameObject.SetActive(i >= first && i <= target);
                revealStarts[i] = -1f;
            }
            revealedThrough = target;
            return;
        }
        for (int i = revealedThrough + 1; i <= target; i++)
        {
            if (finaleRenderers == null || i < firstFinaleSpan || i >= firstFinaleSpan + finaleRenderers.Length)
            {
                courseGroups[i].localPosition = Vector3.down * 0.44f;
                revealStarts[i] = Time.unscaledTime;
            }
            courseGroups[i].gameObject.SetActive(true);
        }
        revealedThrough = Mathf.Max(revealedThrough, target);
    }

    private void PrepareFinaleReveal()
    {
        int count = finaleRoadRoots.Length;
        finaleRenderers = new Renderer[count][];
        finaleSlideOffsets = new Vector3[count];
        finaleVisible = new bool[count];
        for (int i = 0; i < count; i++)
        {
            finaleRenderers[i] = finaleRoadRoots[i].GetComponentsInChildren<Renderer>(true);
            finaleVisible[i] = true;
        }
    }

    private void ResetFinaleReveal(double scoreTime)
    {
        int[] sides = { 0, 1, 2, 3 };
        for (int i = 0; i < finaleSlideOffsets.Length; i += sides.Length)
        {
            for (int j = sides.Length - 1; j > 0; j--)
            {
                int swap = finaleRandom.Next(j + 1);
                int side = sides[swap];
                sides[swap] = sides[j];
                sides[j] = side;
            }
            for (int j = 0; j < sides.Length && i + j < finaleSlideOffsets.Length; j++)
                finaleSlideOffsets[i + j] = Directions[sides[j]] * (1.70f + (float)finaleRandom.NextDouble() * 0.52f);
        }
        AnimateFinaleReveal(scoreTime);
    }

    private void AnimateFinaleReveal(double scoreTime)
    {
        for (int i = 0; i < finaleRenderers.Length; i++)
        {
            int segment = firstFinaleSpan + i;
            float relative = (float)(scoreTime - LayoutMarks[segment - 1]);
            bool visible = relative >= -FinaleRevealLead;
            if (visible != finaleVisible[i])
            {
                // The authored road stays walkable regardless of its visual reveal.
                foreach (Renderer renderer in finaleRenderers[i])
                    renderer.forceRenderingOff = !visible;
                finaleVisible[i] = visible;
            }
            if (!visible)
                continue;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-FinaleRevealLead, -FinaleSettleLead, relative));
            Vector3 position = finaleSlideOffsets[i] * (1f - progress);
            if (finaleRoadRoots[i].localPosition != position)
                finaleRoadRoots[i].localPosition = position;
        }
    }

    private void AnimateCourseReveal()
    {
        for (int i = 0; i <= revealedThrough; i++)
        {
            if (revealStarts[i] < 0f)
                continue;
            float progress = Mathf.Clamp01((Time.unscaledTime - revealStarts[i]) / 0.36f);
            courseGroups[i].localPosition = Vector3.down * Mathf.SmoothStep(0.44f, 0f, progress);
            if (progress >= 1f)
                revealStarts[i] = -1f;
        }
    }

    private void BuildCreditBillboard()
    {
        geometryParent = courseGroups[checkpointSegments[0]];
        Vector3 screenRight = TideglassCameraRotation * Vector3.right;
        Vector3 screenUp = TideglassCameraRotation * Vector3.up;
        screenUp.y = 0f;
        screenUp.Normalize();
        Vector3 anchor = checkpointPositions[0] + screenRight * 6.8f + screenUp * 3.74f;
        anchor.y = WaterHeight + 0.045f;
        creditBoard = MakePropRoot("Waterborne song credit", geometryParent);
        creditBoard.position = anchor;
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        creditText = new[]
        {
            WaterCreditText(font, "MONTAGEM AHORA", 1.02f, 8.25f, new Color(0.83f, 0.97f, 1f)),
            WaterCreditText(font, "SLOWED  /  NUEKI & QMIIR", -0.04f, 6.75f, new Color(0.49f, 0.88f, 0.99f)),
            WaterCreditText(font, "℗ 2026 BLACK 17 MEDIA, LLC", -0.90f, 5.75f, new Color(0.66f, 0.82f, 0.90f))
        };
        Vector3 roadAxis = Directions[TideglassChart.Headings[checkpointSegments[0]]];
        if (Vector3.Dot(roadAxis, screenRight) < 0f)
            roadAxis = -roadAxis;
        Vector3 waterUp = Vector3.Cross(Vector3.down, roadAxis);
        creditBoard.rotation = Quaternion.LookRotation(Vector3.down, waterUp);

        var frame = MakeMaterial(new Color(0.15f, 0.43f, 0.58f), true);
        geometryParent = creditBoard;
        foreach (int side in new[] { -1, 1 })
        {
            Vector3 edge = anchor + waterUp * (side * 1.67f);
            Block("Inlaid water line", edge, new Vector3(side > 0 ? 8.75f : 6.4f, 0.034f, 0.024f), frame)
                .rotation = creditBoard.rotation;
        }
        creditBoard.gameObject.SetActive(false);
        geometryParent = null;
    }

    private TextMesh WaterCreditText(Font font, string label, float y, float width, Color color)
    {
        var glyphs = MakePropRoot("Credit lettering", creditBoard);
        glyphs.localPosition = new Vector3(0f, y, -0.035f);
        var text = glyphs.gameObject.AddComponent<TextMesh>();
        text.font = font;
        text.text = label;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 84;
        text.fontStyle = FontStyle.Bold;
        text.characterSize = 0.10f;
        text.color = color;
        var renderer = glyphs.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = font.material;
        float extent = renderer.localBounds.size.x;
        if (extent > 0.001f)
            text.characterSize *= width / extent;
        return text;
    }

    private void AnimateTidalProps()
    {
        float time = Time.unscaledTime;
        waterCurrent.localPosition = new Vector3(Mathf.Sin(time * 0.34f) * 0.75f, 0f, Mathf.Cos(time * 0.42f) * 0.35f);
        foreach (MovingFin fin in movingFins)
        {
            if (!fin.Prop.gameObject.activeInHierarchy)
                continue;
            float sway = Mathf.Sin(time * 1.32f + fin.Phase) * 5.6f;
            fin.Prop.localRotation = fin.Rest * Quaternion.Euler(0f, 0f, sway);
        }
        double position = runProgress * runLength;
        foreach (MovingGate gate in movingGates)
        {
            float spread = 0.055f * Mathf.Abs(gate.Index);
            float move = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((float)((position - gate.Cue + 0.85d - spread) / 1.25d)));
            gate.Vane.localPosition = gate.Rest - Vector3.up * (1.07f * move);
        }
        foreach (TidalFerry ferry in tidalFerries)
        {
            if (!ferry.Boat.gameObject.activeInHierarchy)
                continue;
            float phase = time * 0.71f + ferry.Phase;
            Vector3 direction = ferry.Axis * (Mathf.Cos(phase) >= 0f ? 1f : -1f);
            ferry.Boat.localPosition = ferry.Center + ferry.Axis * (Mathf.Sin(phase) * 3.9f) +
                Vector3.up * (Mathf.Sin(phase * 3f) * 0.10f);
            ferry.Boat.localRotation = Quaternion.Slerp(ferry.Boat.localRotation,
                Quaternion.LookRotation(direction, Vector3.up), 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));
        }
        foreach (TidalWheel wheel in tidalWheels)
        {
            if (!wheel.Rotor.gameObject.activeInHierarchy)
                continue;
            float activeTurns = (float)Math.Max(0d, position - wheel.Marker + 2.3d) * 46f;
            wheel.Rotor.localRotation = wheel.Rest * Quaternion.Euler(0f, 0f, time * 38f + activeTurns);
        }
        bool showCredit = state == RunState.Playing && position >= CreditStart && position <= CreditEnd;
        if (creditBoard.gameObject.activeSelf != showCredit)
            creditBoard.gameObject.SetActive(showCredit);
        if (showCredit)
        {
            float inTime = Mathf.InverseLerp((float)CreditStart, (float)CreditStart + 0.30f, (float)position);
            float outTime = Mathf.InverseLerp((float)CreditEnd, (float)CreditEnd - 0.38f, (float)position);
            foreach (TextMesh line in creditText)
            {
                Color color = line.color;
                color.a = Mathf.Min(inTime, outTime);
                line.color = color;
            }
        }
    }

    private void BuildTidalFerries(Material wood, Material canopy)
    {
        double[] stations = { 3.5, 8.3, 13.1, 17.4, 21.0, 27.7, 35.6, 43.2, 45.5, 48.4, 51.8, 56.1, 58.5 };
        Material wake = MakeMaterial(new Color(0.18f, 0.43f, 0.55f), true);
        for (int i = 0; i < stations.Length; i++)
        {
            int segment = TideglassChart.SegmentAt(stations[i]);
            Vector3 axis = Directions[TideglassChart.Headings[segment]];
            Vector3 side = Vector3.Cross(Vector3.up, axis) * (i % 2 == 0 ? 1f : -1f);
            Vector3 center = points[segment] + side * 4.8f;
            center.y = WaterHeight + .09f;
            Transform boat = MakePropRoot("Lantern ferry", courseGroups[segment]);
            boat.localPosition = center;
            boat.localRotation = Quaternion.LookRotation(axis, Vector3.up);
            SkinBlock("Ferry hull", boat, Vector3.up * .095f, new Vector3(.70f, .22f, 1.93f), wood);
            SkinBlock("Ferry bow", boat, new Vector3(0f, .09f, 1.01f),
                new Vector3(.48f, .18f, .42f), wood).localRotation = Quaternion.Euler(0f, 45f, 0f);
            SkinBlock("Ferry cabin", boat, new Vector3(0f, .25f, .10f), new Vector3(.40f, .24f, .64f), canopy);
            SkinBlock("Ferry lamp", boat, new Vector3(0f, .40f, .30f), new Vector3(.15f, .16f, .15f), gold);
            for (int sideIndex = -1; sideIndex <= 1; sideIndex += 2)
            {
                SkinBlock("Ferry wake", boat, new Vector3(sideIndex * .48f, -.045f, -1.33f),
                    new Vector3(.047f, .013f, 1.16f), wake).localRotation = Quaternion.Euler(0f, -sideIndex * 18f, 0f);
            }
            tidalFerries.Add(new TidalFerry(boat, center, axis, i * .89f));
        }
    }

    private void BuildTidalWheel(int segment, Vector3 gateCenter, Vector3 axis, Vector3 side,
        Material wood, Material bladeColor)
    {
        Transform rotor = MakePropRoot("Tidal lock wheel", courseGroups[segment]);
        rotor.localPosition = gateCenter + side * 3.25f;
        rotor.localPosition = new Vector3(rotor.localPosition.x, WaterHeight + 1.02f, rotor.localPosition.z);
        rotor.localRotation = Quaternion.LookRotation(axis, Vector3.up);
        SkinBlock("Tidal wheel hub", rotor, Vector3.zero, new Vector3(.47f, .47f, .38f), wood);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * 45f;
            Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
            SkinBlock("Wheel spoke", rotor, rotation * Vector3.up * .66f,
                new Vector3(.105f, 1.17f, .12f), wood).localRotation = rotation;
            SkinBlock("Wheel paddle", rotor, rotation * Vector3.up * 1.27f,
                new Vector3(.46f, .18f, .39f), bladeColor).localRotation = rotation;
        }
        tidalWheels.Add(new TidalWheel(rotor, rotor.localRotation, LayoutMarks[segment - 1]));
    }

    private void PrepareLineStyles()
    {
        selectedLine = Mathf.Clamp(PlayerPrefs.GetInt(SignalStyleKey), 0, SignalStyles.Length - 1);
        styleHeads = new Material[SignalStyles.Length];
        styleTrails = new Material[SignalStyles.Length];
        for (int i = 0; i < SignalStyles.Length; i++)
        {
            Color color = SignalStyles[i].Color;
            styleHeads[i] = MakeMaterial(Color.Lerp(color, Color.white, 0.40f), true);
            styleTrails[i] = MakeMaterial(color, true);
        }
        BuildLineModels();
        ApplySelectedLine();
    }

    private void SelectLine(int index)
    {
        if (index == selectedLine)
            return;
        selectedLine = index;
        ApplySelectedLine();
        try
        {
            PlayerPrefs.SetInt(SignalStyleKey, selectedLine);
            PlayerPrefs.Save();
        }
        catch (PlayerPrefsException)
        {
            Debug.LogWarning("The selected line is available for this session.");
        }
    }

    private void ApplySelectedLine()
    {
        SetLineModel();
    }

    private void DrawLineChoices(float x, float y, float width = 384f)
    {
        const float gap = 6f;
        float cardWidth = (width - (SignalStyles.Length - 1) * gap) / SignalStyles.Length;
        GUI.Label(new Rect(x, y, width, 26f), "SIGNAL LINE", hudText);
        for (int i = 0; i < SignalStyles.Length; i++)
        {
            SignalStyle style = SignalStyles[i];
            var card = new Rect(x + i * (cardWidth + gap), y + 32f, cardWidth, 70f);
            bool chosen = i == selectedLine;
            bool hover = card.Contains(Event.current.mousePosition);
            Fill(card, chosen ? new Color(0.17f, 0.30f, 0.39f) :
                hover ? new Color(0.13f, 0.23f, 0.34f) : new Color(0.09f, 0.16f, 0.25f));
            if (chosen)
                Fill(new Rect(card.x, card.y, card.width, 2f), style.Color);
            if (skinPreviews[i] != null)
                GUI.DrawTexture(new Rect(card.x + 5f, card.y + 2f, card.width - 10f, 42f),
                    skinPreviews[i], ScaleMode.ScaleToFit, true);
            else
                Fill(new Rect(card.center.x - 8f, card.y + 16f, 16f, 16f), style.Color);
            GUI.Label(new Rect(card.x + 8f, card.y + 41f, card.width - 8f, 23f), style.Name, hudText);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                SelectLine(i);
        }
    }
}
