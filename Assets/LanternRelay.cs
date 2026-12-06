using System.Collections.Generic;
using UnityEngine;

public sealed partial class LanternRelay : MonoBehaviour
{
    private const double LegacyHitWindow = 0.12;
    // Times are relative to the 52-second cut in Ahora-Excerpt.wav.
    private static readonly double[] TestOneTurns =
    {
        1.99, 3.27, 4.55, 5.83, 7.11, 7.75, 9.03, 10.31,
        10.95, 12.23, 13.51, 14.15, 14.79, 16.07, 17.35,
        17.99, 19.27, 20.55, 21.19
    };
    private static readonly Vector3[] Directions =
    {
        Vector3.forward, Vector3.right, Vector3.back, Vector3.left
    };
    private const float HeadHeight = 0.21f;
    private const float MaxRoadStep = 0.10f;
    private const string BestProgressKey = "Tideglass.Test3.Track.BestProgress";

    private enum RunState { Ready, Intro, Playing, Crashing, Missed, Ending, Finished }

    [SerializeField] private AudioClip music = null;
    [SerializeField] private bool testTwo = false;
    private double[] LayoutMarks => !testTwo ? TestOneTurns : activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.Marks,
        LevelId.AuroraObservatory => AuroraChart.Marks,
        LevelId.Sunforge => SunforgeChart.Marks,
        _ => TideglassChart.LayoutMarks
    };
    private int[] RouteHeadings => activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.Headings,
        LevelId.AuroraObservatory => AuroraChart.Headings,
        LevelId.Sunforge => SunforgeChart.Headings,
        _ => TideglassChart.Headings
    };
    private double[] RouteCheckpoints => activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.Checkpoints,
        LevelId.AuroraObservatory => AuroraChart.Checkpoints,
        LevelId.Sunforge => SunforgeChart.Checkpoints,
        _ => TideglassChart.CheckpointLayoutMarks
    };
    private float Speed => !testTwo ? 7f : activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.Speed,
        LevelId.AuroraObservatory => AuroraChart.Speed,
        LevelId.Sunforge => SunforgeChart.Speed,
        _ => TideglassChart.Speed
    };
    private float RouteWidth(int segment) => activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.WidthForSegment(segment),
        LevelId.AuroraObservatory => AuroraChart.WidthForSegment(segment),
        LevelId.Sunforge => SunforgeChart.WidthForSegment(segment),
        _ => TideglassChart.WidthForSegment(segment)
    };
    private double CheckpointPickup => activeLevel switch
    {
        LevelId.RedlineMetro => MetroChart.CheckpointLeadIn,
        LevelId.AuroraObservatory => AuroraChart.CheckpointLeadIn,
        LevelId.Sunforge => SunforgeChart.CheckpointLeadIn,
        _ => 0d
    };
    private Vector3[] points;
    private MeshRenderer[] markers;
    private MeshRenderer[] checkpointLights;
    private readonly List<RoadSurface> road = new List<RoadSurface>();
    private readonly List<Vector3> tailCorners = new List<Vector3>();
    private Vector3[] checkpointPositions;
    private int[] checkpointSegments;
    private Vector3 roadPosition;
    private int heading;
    private double moveFrom;
    private Rect finishZone;
    private AudioSource audioSource;
    private Camera followCamera;
    private Transform player;
    private LineRenderer trail;
    private Material gold;
    private Material teal;
    private Material ivory;
    private Material coral;
    private Shader surfaceShader;
    private RunState state;
    private double songStart;
    private double motionDspStart;
    private double motionBufferTime;
    private double motionClockFrame;
    private double lastMotionSample;
    private double lastAudioCue;
    private double audioCueObservedAt;
    private int nextTurn;
    private bool queued;
    private string missMessage;
    private double runLength;
    private double runOffset;
    private int checkpointIndex = -1;
    private double checkpointNoticeUntil;
    private bool tracePlaytest;
    private bool autoPlaying;
    private int autoCorner;
    private int autoSavedCheckpoint;
    private float runProgress;
    private float bestProgress;
    private GUIStyle menuTitle;
    private GUIStyle menuBody;
    private GUIStyle hudText;
    private GUIStyle menuButton;
    private static readonly Color PanelColor = new Color(0.031f, 0.079f, 0.098f, 0.97f);
    private static readonly Color SignalColor = new Color(0.45f, 0.94f, 0.81f);
    private static readonly Color TextColor = new Color(0.92f, 0.97f, 0.96f);
    private static readonly Color MutedTextColor = new Color(0.67f, 0.80f, 0.81f);
    private Vector3 cameraAnchor;
    private bool mobileLayout;

    private void Awake()
    {
        if (testTwo)
            InitializeGameMenu();
        points = new Vector3[LayoutMarks.Length + 2];
        markers = new MeshRenderer[TestOneTurns.Length];
        if (IsMetro)
            LoadLevelScore("MetroScore", MetroChart.LeadIn);
        else if (IsAurora)
            LoadLevelScore("AuroraScore", AuroraChart.LeadIn);
        else if (IsSunforge)
            LoadSunforgeScore();
        else if (testTwo)
            LoadTideglassScore();
        runLength = IsMetro ? MetroChart.Duration : IsAurora ? AuroraChart.Duration : IsSunforge ? SunforgeChart.Duration :
            scoreLead > 0d ? 61.04 : music != null ? music.length : (testTwo ? 60 : 23);
        if (testTwo)
        {
            int count = RouteCheckpoints.Length;
            checkpointLights = new MeshRenderer[count];
            checkpointPositions = new Vector3[count];
            checkpointSegments = new int[count];
            bestProgress = ReadLevelBest(activeLevel);
            mobileLayout = Application.isMobilePlatform;
            tracePlaytest = !mobileLayout && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-tideglass-playtest") >= 0;
            Application.targetFrameRate = mobileLayout ? 60 : 120;
            if (mobileLayout)
                Input.simulateMouseWithTouches = true;
        }
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.clip = music;
        audioSource.playOnAwake = false;

        var cameraObject = new GameObject("Follow camera");
        followCamera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        followCamera.orthographic = true;
        followCamera.orthographicSize = testTwo ? 8.1f : 9f;
        followCamera.clearFlags = CameraClearFlags.SolidColor;
        followCamera.backgroundColor = IsMetro ? new Color(.029f, .047f, .095f) : IsAurora ? new Color(.27f, .21f, .39f) :
            IsSunforge ? new Color(0.18f, 0.058f, 0.075f) : new Color(0.037f, 0.071f, 0.103f);
        surfaceShader = Resources.Load<Shader>("RelaySurface");
        BuildRoute();
        if (testTwo && IsLanternCoast)
            PrepareFinaleReveal();
        ResetVisuals();
    }

    private void BuildRoute()
    {
        var bridge = MakeMaterial(testTwo ? new Color(0.16f, 0.30f, 0.35f) : new Color(0.13f, 0.25f, 0.31f));
        var edge = MakeMaterial(testTwo ? new Color(0.32f, 0.54f, 0.55f) : new Color(0.25f, 0.45f, 0.48f));
        var rocks = MakeMaterial(new Color(0.075f, 0.128f, 0.17f));
        gold = MakeMaterial(new Color(1f, 0.7f, 0.25f), true);
        teal = MakeMaterial(testTwo ? new Color(0.38f, 0.94f, 0.81f) : new Color(0.31f, 0.89f, 0.78f), true);
        ivory = MakeMaterial(new Color(0.94f, 1f, 0.95f), true);
        coral = MakeMaterial(new Color(0.92f, 0.28f, 0.25f), true);
        double previous = 0;
        for (int i = 0; i < points.Length - 1; i++)
        {
            double time = i < LayoutMarks.Length ? LayoutMarks[i] : runLength;
            Vector3 direction = Directions[testTwo ? RouteHeadings[i] : i % 2];
            float length = (float)(time - previous) * Speed;
            points[i + 1] = points[i] + direction * length;
            if (testTwo)
            {
                points[i + 1].y = IsMetro ? MetroChart.HeightAt(time) :
                    IsAurora ? AuroraChart.HeightAt(time) : IsSunforge ? 0f : TideglassChart.HeightAt(time);
                previous = time;
                continue;
            }
            Vector3 center = (points[i] + points[i + 1]) * 0.5f;
            var rotation = Quaternion.LookRotation(direction);
            var deck = Block("Bridge section", center - Vector3.up * 0.3f,
                new Vector3(1.8f, 0.55f, length + 1.8f), bridge);
            deck.rotation = rotation;
            var trim = Block("Bridge trim", center - Vector3.up * 0.64f,
                new Vector3(1.94f, 0.16f, length + 1.94f), edge);
            trim.rotation = rotation;
            if (i < LayoutMarks.Length)
            {
                Vector3 corner = points[i + 1];
                markers[i] = Block("Turn marker", corner + Vector3.up * 0.01f,
                    new Vector3(0.85f, 0.04f, 0.85f), gold).GetComponent<MeshRenderer>();
                Vector3 pylon = corner - (Vector3.right + Vector3.forward) * 2.5f;
                Block("Relay tower", pylon - Vector3.up * 2.4f, new Vector3(0.58f, 4.2f, 0.58f), rocks);
                Block("Tower lantern", pylon - Vector3.up * 0.22f, Vector3.one * 0.42f, gold);
            }
            previous = time;
        }

        if (testTwo)
        {
            CreateCourseGroups();
            if (IsMetro)
                BuildMetroDeck();
            else if (IsAurora)
                BuildAuroraDeck();
            else if (IsSunforge)
                BuildSunforgeDeck();
            else
                BuildTideglassDeck();
            Vector3 finish = points[points.Length - 1];
            int finalHeading = RouteHeadings[RouteHeadings.Length - 1];
            finishZone = Directions[finalHeading].x == 0
                ? Footprint(finish, 3.2f, 0.46f)
                : Footprint(finish, 0.46f, 3.2f);
            if (IsMetro)
                BuildMetroVenue();
            else if (IsAurora)
                BuildAuroraVenue();
            else if (IsSunforge)
                BuildSunforgeVenue();
            else
                BuildEstuary();
            for (int i = 0; i < checkpointPositions.Length; i++)
            {
                double checkpoint = RouteCheckpoints[i];
                int segment = RouteSegmentAt(checkpoint);
                double start = segment == 0 ? 0 : LayoutMarks[segment - 1];
                Vector3 direction = Directions[RouteHeadings[segment]];
                Vector3 pad = points[segment] + direction * ((float)(checkpoint - start) * Speed);
                if (TryRoadHeight(pad, out float padHeight))
                    pad.y = padHeight;
                checkpointPositions[i] = pad;
                checkpointSegments[i] = segment;
                float width = RouteWidth(segment);
                geometryParent = courseGroups[segment];
                Quaternion rotation = Quaternion.LookRotation(direction);
                Vector3 stripStart = pad - direction * 0.12f;
                Vector3 stripEnd = pad + direction * 0.12f;
                if (TryRoadHeight(stripStart, out float stripStartHeight))
                    stripStart.y = stripStartHeight + 0.018f;
                if (TryRoadHeight(stripEnd, out float stripEndHeight))
                    stripEnd.y = stripEndHeight + 0.018f;
                checkpointLights[i] = Slab("Checkpoint strip", stripStart, stripEnd, width, 0.045f, IsSunforge ? gold : ivory);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 sidePost = pad + rotation * Vector3.right * (side * (width / 2f + 0.17f));
                    Block("Checkpoint post", sidePost + Vector3.up * 0.47f, new Vector3(0.20f, 0.95f, 0.20f), edge);
                    Block("Checkpoint lamp", sidePost + Vector3.up * 1.02f, new Vector3(0.18f, 0.16f, 0.18f), IsSunforge ? gold : teal);
                }
            }
            geometryParent = null;
            if (IsLanternCoast)
                BuildCreditBillboard();
        }
        else
        {
            Block("Arrival platform", points[points.Length - 1] - Vector3.up * 0.3f,
                new Vector3(4f, 0.55f, 4f), edge);
            BuildValley(rocks);
        }

        player = Block("Signal", Vector3.zero, Vector3.one * (testTwo ? 0.28f : 0.48f), testTwo ? ivory : teal);
        trail = gameObject.AddComponent<LineRenderer>();
        trail.sharedMaterial = teal;
        trail.widthMultiplier = testTwo ? 0.42f : 0.24f;
        trail.alignment = LineAlignment.View;
        trail.numCornerVertices = testTwo ? 4 : 2;
        trail.numCapVertices = testTwo ? 6 : 0;
        trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (testTwo)
        {
            trail.widthCurve = new AnimationCurve(new Keyframe(0, 0.04f), new Keyframe(0.55f, 0.56f), new Keyframe(1, 1));
            trail.positionCount = 2;
            PrepareLineStyles();
        }
    }

    private static Rect Footprint(Vector3 center, float width, float length) =>
        new Rect(center.x - width / 2f, center.z - length / 2f, width, length);

    private void BuildValley(Material rocks)
    {
        var random = new System.Random(94);
        for (int i = 0; i < 95; i++)
        {
            float x = (float)random.NextDouble() * 108f - 19f;
            float z = (float)random.NextDouble() * 108f - 19f;
            float height = 2f + (float)random.NextDouble() * 13f;
            float width = 1.7f + (float)random.NextDouble() * 4f;
            var column = Block("Valley rock", new Vector3(x, -4.5f - height * 0.5f, z),
                new Vector3(width, height, width), rocks);
            column.Rotate(0, random.Next(90), 0);
        }

    }

    private Material MakeMaterial(Color color, bool luminous = false)
    {
        var material = new Material(surfaceShader);
        material.color = color;
        material.SetFloat("_Glow", luminous ? 1f : 0f);
        return material;
    }

    private Transform Block(string label, Vector3 position, Vector3 size, Material material)
    {
        var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = label;
        block.transform.SetParent(geometryParent != null ? geometryParent : transform);
        block.transform.position = position;
        block.transform.localScale = size;
        block.GetComponent<MeshRenderer>().sharedMaterial = material;
        Destroy(block.GetComponent<Collider>());
        return block.transform;
    }

    private void Update()
    {
        bool space = Input.GetKeyDown(KeyCode.Space);
        bool touchStarted = Application.isMobilePlatform && Input.touchCount > 0 &&
            Input.GetTouch(0).phase == TouchPhase.Began;
        bool pressed = space || Input.GetMouseButtonDown(0) || touchStarted;
        if (testTwo)
        {
            UpdateTideglass(space, pressed);
            return;
        }
        if (state != RunState.Playing)
        {
            if (pressed && music != null)
                StartRun();
            return;
        }

        double time = AudioSettings.dspTime - songStart;
        if (time < 0)
            return;
        if (nextTurn < LayoutMarks.Length)
        {
            double error = time - LayoutMarks[nextTurn];
            if ((pressed && error < -LegacyHitWindow) || (pressed && queued) || (!queued && error > LegacyHitWindow))
            {
                Miss(error > LegacyHitWindow ? "Missed the turn" : "Turned too early");
                return;
            }

            if (pressed)
                queued = true;
            if (queued && error >= 0)
            {
                markers[nextTurn].sharedMaterial = teal;
                nextTurn++;
                queued = false;
            }
        }

        double segmentStart = nextTurn == 0 ? 0 : LayoutMarks[nextTurn - 1];
        double segmentEnd = nextTurn < LayoutMarks.Length ? LayoutMarks[nextTurn] : music.length;
        float progress = (float)((time - segmentStart) / (segmentEnd - segmentStart));
        SetPosition(Vector3.Lerp(points[nextTurn], points[nextTurn + 1], progress));
        if (time >= music.length)
            state = RunState.Finished;
    }

    private void UpdateTideglass(bool space, bool pressed)
    {
        if (state != RunState.Ready && (state != RunState.Ending || autoPlaying) && Input.GetKeyDown(KeyCode.Escape))
        {
            ReturnToMenu();
            return;
        }
        switch (state)
        {
            case RunState.Ready:
                if (space)
                {
                    if (menuPage == MenuPage.Level)
                        StartRun(cinematic: true);
                    else if (menuPage == MenuPage.Home)
                        menuPage = MenuPage.Levels;
                }
                else if (Input.GetKeyDown(KeyCode.Escape))
                    BackFromMenu();
                return;
            case RunState.Intro:
                UpdateIntro();
                return;
            case RunState.Missed:
                if (Input.GetKeyDown(KeyCode.R))
                    RestartFromResult();
                else if (space)
                    RetryCurrentRun();
                return;
            case RunState.Finished:
                if (space || Input.GetKeyDown(KeyCode.R))
                    RestartFromResult();
                return;
            case RunState.Crashing:
                if ((mobileLayout ? pressed : space) && Time.unscaledTimeAsDouble - sequenceStart >= 0.85d)
                    RetryCurrentRun();
                else
                    UpdateCrash();
                return;
            case RunState.Ending:
                UpdateEnding();
                return;
        }

        double now = Time.unscaledTimeAsDouble;
        double elapsed = ReadMotionTime(now);
        if (elapsed < 0d)
            return;
        double previous = lastMotionSample;
        lastMotionSample = elapsed;

        if (autoPlaying)
            AdvanceAutomatic(previous, elapsed);
        else
        {
            float distance = (float)(elapsed - previous) * Speed;
            if (pressed)
            {
                double tapTime = (previous + elapsed) * 0.5d + runOffset;
                TracePlaytest("tap", tapTime);
                AdvanceOnRoad(distance * 0.5f, previous + runOffset);
                if (state != RunState.Playing)
                    return;
                if (timingGradesEnabled)
                    GradeTurn(tapTime);
                previous = tapTime - runOffset;
                distance *= 0.5f;
                tailCorners.Add(roadPosition);
                heading = (heading + RoadTurn() + Directions.Length) % Directions.Length;
            }
            AdvanceOnRoad(distance, previous + runOffset);
        }
        if (state != RunState.Playing)
            return;

        runProgress = Mathf.Max(runProgress, ProgressAt(roadPosition));
        UpdateCourseReveal(runProgress * runLength, false);
        player.position = roadPosition + Vector3.up * HeadHeight;
        if ((roadPosition - tailCorners[tailCorners.Count - 1]).sqrMagnitude >= 0.09f)
            tailCorners.Add(roadPosition);
        DrawRoadTrail();
    }

    private void AdvanceAutomatic(double previous, double elapsed)
    {
        while (autoCorner < LayoutMarks.Length && elapsed >= LayoutMarks[autoCorner])
        {
            double cue = LayoutMarks[autoCorner];
            AdvanceOnRoad((float)(cue - previous) * Speed, previous + runOffset);
            if (state != RunState.Playing)
                return;
            GradeTurn(cue);
            tailCorners.Add(roadPosition);
            heading = RouteHeadings[++autoCorner];
            UpdateCourseReveal(cue, false);
            previous = cue;
        }
        AdvanceOnRoad((float)(elapsed - previous) * Speed, previous + runOffset);
    }

    private double ReadMotionTime(double now)
    {
        double frame = System.Math.Max(0d, now - motionClockFrame);
        motionClockFrame = now;
        double cue = (double)audioSource.timeSamples / music.frequency - scoreLead - runOffset;
        if (audioSource.isPlaying && AudioSettings.dspTime >= motionDspStart && cue > 0.0001d)
        {
            if (lastAudioCue < 0d)
            {
                lastAudioCue = cue;
                audioCueObservedAt = now;
                return cue;
            }
            if (cue > lastAudioCue + 0.0001d)
            {
                lastAudioCue = cue;
                audioCueObservedAt = now;
            }
            // Unity reports audio samples in blocks. Keep moving at render
            // cadence and correct the clock gradually at each new block.
            double withinBlock = System.Math.Min(now - audioCueObservedAt, motionBufferTime);
            double projected = lastMotionSample + frame;
            double error = lastAudioCue + withinBlock - projected;
            double correction = System.Math.Max(-frame * 0.12d, System.Math.Min(frame * 0.12d,
                error * (1d - System.Math.Exp(-8d * frame))));
            double furthest = lastAudioCue + System.Math.Max(0.045d, motionBufferTime * 2d);
            return System.Math.Max(lastMotionSample, System.Math.Min(furthest, projected + correction));
        }
        if (lastAudioCue < 0d)
            return -1d;
        // A player can still reach the finish after the recording ends,
        // for example after taking a longer path around a landing.
        double finalCue = music.length - scoreLead - runOffset;
        return !audioSource.isPlaying && lastAudioCue >= finalCue - 0.25d
            ? lastMotionSample + frame : lastMotionSample;
    }

    // A single tap picks the side with more continuous paved road.
    private int RoadTurn()
    {
        int left = (heading + 3) % Directions.Length;
        int right = (heading + 1) % Directions.Length;
        int samples = IsSunforge && OnForgeTransfer() ? 28 : 14;
        return RoadDistance(Directions[left], samples) > RoadDistance(Directions[right], samples) ? -1 : 1;
    }

    private float RoadDistance(Vector3 direction, int samples)
    {
        const float increment = 0.12f;
        for (int i = 1; i <= samples; i++)
        {
            if (!IsOnRoad(roadPosition + direction * (increment * i)))
                return increment * (i - 1);
        }
        return increment * samples;
    }

    private bool IsOnRoad(Vector3 position) => TryRoadHeight(position, out _, visibleOnly: true);

    private void AdvanceOnRoad(float distance, double scoreTime)
    {
        Vector3 direction = Directions[heading];
        while (distance > 0f)
        {
            float step = Mathf.Min(MaxRoadStep, distance);
            distance -= step;
            scoreTime += step / Speed;
            Vector3 destination = roadPosition + direction * step;
            if (!TryRoadHeight(destination, out float height, visibleOnly: true))
            {
                // Freeze progress at the last supported position, then let the
                // head follow its existing heading down into the water.
                runProgress = Mathf.Max(runProgress, ProgressAt(roadPosition));
                if (IsClassicLine)
                {
                    Vector3 edge = roadPosition;
                    Vector3 outside = destination;
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 middle = (edge + outside) * 0.5f;
                        if (TryRoadHeight(middle, out float edgeHeight, visibleOnly: true))
                        {
                            edge = middle;
                            edge.y = edgeHeight;
                        }
                        else
                            outside = middle;
                    }
                    DrawClassicLine(edge);
                }
                player.position = destination + Vector3.up * HeadHeight;
                if (!IsClassicLine)
                    DrawRoadTrail();
                BeginFall(direction);
                return;
            }
            destination.y = height;
            if (IsMetro && HitsMetroGate(destination, scoreTime))
            {
                BeginFall(direction * .18f, "Hit a crossing gate");
                return;
            }
            roadPosition = destination;
            ActivateCheckpoint();
            if (finishZone.Contains(new Vector2(destination.x, destination.z)))
            {
                player.position = destination + Vector3.up * HeadHeight;
                DrawRoadTrail();
                BeginEnding();
                return;
            }
        }
    }

    private float ProgressAt(Vector3 position)
    {
        float closest = float.PositiveInfinity;
        float distanceAlong = 0f;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector3 direction = Directions[RouteHeadings[i]];
            float length = Vector3.Dot(points[i + 1] - points[i], direction);
            float along = Mathf.Clamp(Vector3.Dot(position - points[i], direction), 0f, length);
            Vector3 offset = position - (points[i] + direction * along);
            float distance = offset.x * offset.x + offset.z * offset.z;
            if (distance >= closest)
                continue;

            closest = distance;
            float start = i == 0 ? 0f : (float)LayoutMarks[i - 1];
            distanceAlong = start + along / Speed;
        }
        return Mathf.Min(0.999f, distanceAlong / (float)runLength);
    }

    private void ActivateCheckpoint()
    {
        if (autoPlaying)
            return;
        int next = checkpointIndex + 1;
        if (next >= checkpointPositions.Length)
            return;
        Vector3 delta = roadPosition - checkpointPositions[next];
        Vector3 axis = Directions[RouteHeadings[checkpointSegments[next]]];
        if (Mathf.Abs(Vector3.Dot(delta, axis)) > 0.18f ||
            Mathf.Abs(Vector3.Dot(delta, Vector3.Cross(Vector3.up, axis))) >
                RouteWidth(checkpointSegments[next]) * 0.5f)
            return;

        checkpointIndex = next;
        checkpointLights[next].sharedMaterial = IsSunforge ? gold : teal;
        checkpointNoticeUntil = Time.unscaledTimeAsDouble + 1.4;
    }

    private void FinishCrash(string message)
    {
        styleHeads[selectedLine].color = coral.color;
        Miss(message);
        SaveBest();
    }

    private void SaveBest()
    {
        if (autoPlaying || runProgress <= bestProgress)
            return;
        bestProgress = runProgress;
        try
        {
            PlayerPrefs.SetFloat(LevelBestKey(activeLevel), bestProgress);
            PlayerPrefs.Save();
        }
        catch (PlayerPrefsException)
        {
            Debug.LogWarning("Tideglass could not save the best score. It remains available for this session.");
        }
    }

    private void ReturnToMenu()
    {
        audioSource.Stop();
        audioSource.volume = 1f;
        SaveBest();
        if (autoPlaying)
            checkpointIndex = autoSavedCheckpoint;
        autoPlaying = false;
        runOffset = checkpointIndex >= 0 ? RouteCheckpoints[checkpointIndex] : 0d;
        state = RunState.Ready;
        menuPage = MenuPage.Level;
        ResetVisuals();
    }

    private void TracePlaytest(string action, double scoreTime)
    {
        if (tracePlaytest)
            Debug.Log(System.FormattableString.Invariant($"TIDEGLASS_PLAYTEST,{action},{scoreTime:F3},{runProgress:F4},{checkpointIndex + 1}"));
    }

    private void LateUpdate()
    {
        if (!testTwo)
            return;
        if (IsMetro)
            AnimateMetro();
        else if (IsAurora)
            AnimateAurora();
        else if (IsSunforge)
            AnimateSunforge();
        else
            AnimateEstuary();
        AnimateCourseReveal();
        if (IsLanternCoast)
            AnimateFinaleReveal(state == RunState.Ending || state == RunState.Finished ? runLength : runOffset + lastMotionSample);
        AnimateLineModel();
        if (state == RunState.Playing)
            FollowTideglassCamera(Time.unscaledDeltaTime);
    }

    private void FollowTideglassCamera(float deltaTime)
    {
        Vector3 head = roadPosition + Vector3.up * HeadHeight;
        Vector3 focus = TideglassCameraFocus(head);
        Quaternion viewInverse = Quaternion.Inverse(TideglassCameraRotation);
        Vector3 offset = viewInverse * (focus - cameraAnchor);
        float depth = (viewInverse * (head - cameraAnchor)).z;
        float easing = 1f - Mathf.Exp(-(mobileLayout ? 13f : 15f) * deltaTime);
        Vector3 movement = mobileLayout
            ? new Vector3(CameraCorrection(offset.x, 0.58f, 1.14f, easing),
                CameraCorrection(offset.y, 0.48f, 0.98f, easing), depth)
            : new Vector3(CameraCorrection(offset.x, 0.28f, 1.08f, easing),
                CameraCorrection(offset.y, 0.23f, 0.88f, easing), depth);
        // Depth tracking keeps the clip planes near the road. With an
        // orthographic camera this does not shift the screen position.
        cameraAnchor += TideglassCameraRotation * movement;
        if (!IsSunforge || !TryFrameForgeTunnel(runOffset + lastMotionSample))
            PlaceTideglassCamera();
    }

    private Vector3 TideglassCameraFocus(Vector3 head)
    {
        // Look a short distance along the road so a tap never swings the view.
        double ahead = System.Math.Min(runLength, runProgress * runLength + 0.24d);
        int segment = RouteSegmentAt(ahead);
        double start = segment == 0 ? 0d : LayoutMarks[segment - 1];
        double end = segment == LayoutMarks.Length ? runLength : LayoutMarks[segment];
        Vector3 next = Vector3.Lerp(points[segment], points[segment + 1], (float)((ahead - start) / (end - start)));
        Vector3 lead = next - roadPosition;
        lead.y = 0f;
        return head + Vector3.ClampMagnitude(lead * 0.42f, 0.90f);
    }

    private int RouteSegmentAt(double time)
    {
        int corner = System.Array.BinarySearch(LayoutMarks, time);
        return corner >= 0 ? corner + 1 : ~corner;
    }

    private static float CameraCorrection(float offset, float deadZone, float limit, float easing)
    {
        float amount = Mathf.Abs(offset);
        float correction = Mathf.Max(0f, Mathf.Max((amount - deadZone) * easing, amount - limit));
        return Mathf.Sign(offset) * correction;
    }

    private void PlaceTideglassCamera(float menuFraming = 0f)
    {
        if (forgeTunnelProjection)
        {
            followCamera.ResetProjectionMatrix();
            forgeTunnelProjection = false;
        }
        float verticalOffset = mobileLayout ? Mathf.Lerp(1.25f, 2.5f, menuFraming) : 1.12f;
        Vector3 position = cameraAnchor + TideglassCameraOffset + TideglassCameraRotation * Vector3.up * verticalOffset;
        followCamera.transform.SetPositionAndRotation(position, TideglassCameraRotation);
    }

    private float TideglassPlayZoom => mobileLayout
        ? Mathf.Max(9.8f, 5.0f / Mathf.Max(0.1f, followCamera.aspect))
        : 6.65f;
    private const float PortraitMenuZoom = 4.6f;

    private void DrawRoadTrail()
    {
        Vector3 head = player.position;
        if (IsClassicLine)
        {
            DrawClassicLine(head - Vector3.up * HeadHeight);
            return;
        }
        Vector3 end = head - Vector3.up * HeadHeight;
        float remaining = SignalStyles[selectedLine].Length;
        int first = tailCorners.Count - 1;
        Vector3 start = tailCorners[first];
        for (; first >= 0; first--)
        {
            Vector3 corner = tailCorners[first];
            float length = Vector3.Distance(end, corner);
            if (length >= remaining)
            {
                start = Vector3.MoveTowards(end, corner, remaining);
                break;
            }
            remaining -= length;
            start = end = corner;
        }
        if (first > 0)
            tailCorners.RemoveRange(0, first);
        // When the whole trail is shorter than the selected length, its first point
        // already is the start and only needs to be written once.
        int count = tailCorners.Count;
        trail.positionCount = count + 1;
        trail.SetPosition(0, start + Vector3.up * (HeadHeight - 0.02f));
        for (int i = 1; i < count; i++)
            trail.SetPosition(i, tailCorners[i] + Vector3.up * (HeadHeight - 0.02f));
        trail.SetPosition(count, head - Vector3.up * 0.02f);
        UpdateLineWake();
    }

    private void RetryCurrentRun()
    {
        SaveBest();
        if (autoPlaying)
            StartAutoWatch();
        else
            StartRun(checkpointIndex);
    }

    private void RestartFromResult()
    {
        if (autoPlaying)
            StartAutoWatch();
        else
            StartRun();
    }

    private void StartAutoWatch() => StartRun(cinematic: true, auto: true);

    private void StartRun(int checkpoint = -1, bool cinematic = false, bool auto = false)
    {
        if (music == null)
            return;
        if (auto && !autoPlaying)
            autoSavedCheckpoint = checkpointIndex;
        autoPlaying = auto;
        autoCorner = 0;
        checkpointIndex = checkpoint;
        runOffset = checkpoint >= 0 ? RouteCheckpoints[checkpoint] : 0;
        runProgress = (float)(runOffset / runLength);
        checkpointNoticeUntil = 0;
        ResetVisuals();
        audioSource.Stop();
        audioSource.volume = 1f;
        bool intro = testTwo && (cinematic || IsMetro) && checkpoint < 0;
        double introTime = intro ? (scoreLead > 0 ? scoreLead : 2.52) : 0d;
        double checkpointLeadIn = checkpoint >= 0 ? CheckpointPickup : 0d;
        double sampleOffset = intro ? 0d : scoreLead + runOffset - checkpointLeadIn;
        int sample = Mathf.RoundToInt((float)(sampleOffset * music.frequency));
        audioSource.timeSamples = sample;
        double frameNow = Time.unscaledTimeAsDouble;
        double dspNow = AudioSettings.dspTime;
        sequenceStart = frameNow + 0.20;
        moveFrom = sequenceStart + introTime;
        double playAt = dspNow + 0.20 + (intro && scoreLead == 0 ? introTime : 0d);
        songStart = playAt - (double)sample / music.frequency;
        motionDspStart = dspNow + 0.20 + introTime + checkpointLeadIn;
        motionClockFrame = frameNow;
        AudioSettings.GetDSPBufferSize(out int framesPerBuffer, out _);
        motionBufferTime = System.Math.Min(0.026, (double)framesPerBuffer / AudioSettings.outputSampleRate);
        lastMotionSample = 0d;
        lastAudioCue = -1d;
        audioCueObservedAt = frameNow;
        audioSource.PlayScheduled(playAt);
        if (!autoPlaying)
            TracePlaytest("start", runOffset);
        state = intro ? RunState.Intro : RunState.Playing;
        if (intro)
            UpdateIntro();
        else if (testTwo)
        {
            followCamera.orthographicSize = TideglassPlayZoom;
            PlaceTideglassCamera();
        }
    }

    private void Miss(string message)
    {
        audioSource.Stop();
        state = RunState.Missed;
        missMessage = message;
    }

    private void ResetVisuals()
    {
        if (testTwo)
        {
            ResetSequenceVisuals();
            ResetTurnFeedback();
            for (int i = 0; i < checkpointLights.Length; i++)
                checkpointLights[i].sharedMaterial = i <= checkpointIndex ? (IsSunforge ? gold : teal) : ivory;
            ApplySelectedLine();
            int segment = checkpointIndex >= 0 ? checkpointSegments[checkpointIndex] : 0;
            heading = RouteHeadings[segment];
            roadPosition = checkpointIndex >= 0 ? checkpointPositions[checkpointIndex] : points[0];
            player.gameObject.SetActive(true);
            player.position = roadPosition + Vector3.up * HeadHeight;
            tailCorners.Clear();
            tailCorners.Add(roadPosition);
            DrawRoadTrail();
            cameraAnchor = player.position;
            bool frameMenu = mobileLayout && state == RunState.Ready;
            followCamera.orthographicSize = frameMenu ? PortraitMenuZoom : TideglassPlayZoom;
            UpdateCourseReveal(runOffset, true);
            if (IsLanternCoast)
                ResetFinaleReveal(runOffset);
            PlaceTideglassCamera(frameMenu ? 1f : 0f);
        }
        else
        {
            nextTurn = 0;
            queued = false;
            foreach (MeshRenderer marker in markers)
                marker.sharedMaterial = gold;
            SetPosition(points[0]);
        }
    }

    private void SetPosition(Vector3 position)
    {
        player.position = position + Vector3.up * 0.28f;
        trail.positionCount = nextTurn + 2;
        for (int i = 0; i <= nextTurn; i++)
            trail.SetPosition(i, points[i] + Vector3.up * 0.12f);
        trail.SetPosition(nextTurn + 1, position + Vector3.up * 0.12f);
        AimCamera(position + new Vector3(2.2f, 0, 2.2f));
    }

    private void AimCamera(Vector3 focus)
    {
        followCamera.transform.position = focus + new Vector3(9f, 14f, -11f);
        followCamera.transform.LookAt(focus);
    }

    private void OnGUI()
    {
        if (testTwo)
        {
            DrawTideglassUI();
            return;
        }
        GUI.color = new Color(0.89f, 0.96f, 0.95f);
        var title = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
        var detail = new GUIStyle(GUI.skin.label) { fontSize = 15 };
        GUI.Label(new Rect(24, 18, 500, 35), "Lantern Relay", title);
        string status;
        switch (state)
        {
            case RunState.Ready:
                status = music != null ? "Space or click to start · Tap at each gold corner" : "Audio clip is missing";
                break;
            case RunState.Missed: status = missMessage + " · Space or click to retry"; break;
            case RunState.Finished: status = "Signal delivered · Space or click to replay"; break;
            default: status = $"Turns  {nextTurn} / {LayoutMarks.Length}"; break;
        }
        GUI.Label(new Rect(25, 54, 600, 26), status, detail);
    }

    private void DrawTideglassUI()
    {
        if (menuTitle == null)
        {
            menuTitle = LabelStyle(49, TextColor, true);
            menuBody = LabelStyle(17, MutedTextColor, false);
            hudText = LabelStyle(15, TextColor, true);
            menuButton = LabelStyle(17, TextColor, true);
            menuButton.alignment = TextAnchor.MiddleLeft;
            menuButton.padding.left = 16;
            scoreNumber = LabelStyle(64, MenuAccent, true);
        }
        Matrix4x4 previousMatrix = GUI.matrix;
        if (mobileLayout && state == RunState.Ready && menuPage != MenuPage.Level)
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), PhoneBackground);
        Rect safeArea = Screen.safeArea;
        float scale = mobileLayout
            ? Mathf.Min(safeArea.width / 400f, safeArea.height / 650f)
            : Mathf.Min(safeArea.width / 1280f, safeArea.height / 720f);
        if (scale <= 0f)
            return;
        Vector3 offset = new Vector3(safeArea.xMin, Screen.height - safeArea.yMax, 0f);
        GUI.matrix = Matrix4x4.TRS(offset, Quaternion.identity, new Vector3(scale, scale, 1f));
        float width = safeArea.width / scale;
        float height = safeArea.height / scale;

        if (mobileLayout && state == RunState.Ready && menuPage != MenuPage.Level)
            DrawPhoneMenu(width, height);
        else if (state == RunState.Ready && menuPage != MenuPage.Level)
            DrawGameMenu(width, height);
        else if (mobileLayout && state == RunState.Playing)
            DrawPhoneHud(width);
        else if (state == RunState.Playing)
            DrawRunHud(width);
        else if (state == RunState.Intro || state == RunState.Ending)
            DrawCinematic(width, height);
        else if (state == RunState.Crashing)
            DrawFallOverlay(width, height);
        else
            DrawRunPanel(width, height);

        GUI.matrix = previousMatrix;
    }

    private void DrawRunHud(float width)
    {
        float panelWidth = mobileLayout ? Mathf.Min(width - 32f, 440f) : 440f;
        var panel = new Rect((width - panelWidth) * 0.5f, mobileLayout ? 12f : 24f, panelWidth, IsMetro ? 82f : 64f);
        Fill(panel, PanelColor);
        GUI.Label(new Rect(panel.x + 16, panel.y + 7, 210, 23), autoPlaying ? "AUTO WATCH" : LevelName.ToUpperInvariant(), hudText);
        GUI.Label(new Rect(panel.xMax - 58, panel.y + 7, 44, 23), FormatProgress(runProgress), hudText);
        Rect bar = new Rect(panel.x + 16, panel.y + 40, panel.width - 32, 7);
        Fill(bar, new Color(0.18f, 0.28f, 0.31f));
        Fill(new Rect(bar.x, bar.y, bar.width * runProgress, bar.height), SignalColor);
        for (int i = 0; i < RouteCheckpoints.Length; i++)
        {
            float x = bar.x + bar.width * (float)(RouteCheckpoints[i] / runLength);
            Fill(new Rect(x - 1, bar.y - 3, 3, bar.height + 6), i <= checkpointIndex ? TextColor : MutedTextColor);
        }
        if (IsMetro)
        {
            GUI.Label(new Rect(bar.x, panel.y + 53f, 114f, 22f), "Station 1", hudText);
            GUI.Label(new Rect(bar.xMax - 66f, panel.y + 53f, 80f, 22f), "Station 2", hudText);
        }
        if (Time.unscaledTimeAsDouble < turnFeedbackUntil)
            DrawTurnFeedback(panel);
        bool resuming = CheckpointPickup > 0d && runOffset > 0d && AudioSettings.dspTime < motionDspStart;
        if (resuming || Time.unscaledTimeAsDouble < checkpointNoticeUntil)
        {
            var notice = new Rect(panel.x, panel.yMax + 8, 180, 30);
            Fill(notice, PanelColor);
            GUI.Label(new Rect(notice.x + 12, notice.y + 3, 155, 24), resuming ? "Get ready" : "Checkpoint reached", hudText);
        }
    }

    private void DrawRunPanel(float width, float height)
    {
        if (mobileLayout)
        {
            DrawPhoneRunPanel(width, height);
            return;
        }
        Fill(new Rect(0, 0, width, height), new Color(0.024f, 0.042f, 0.078f, 0.32f));
        float panelHeight = creatorAutoEnabled && state == RunState.Ready ? 524f : 490f;
        var panel = new Rect(52f, (height - panelHeight) * 0.5f, 448f, panelHeight);
        Fill(panel, MenuSurface);
        Fill(new Rect(panel.x, panel.y, panel.width, 3f), MenuAccent);
        float x = panel.x + 30f;
        float y = panel.y + 24f;
        if (state == RunState.Ready)
        {
            if (DrawButton(new Rect(x, y, 100, 26), "‹ Levels", false))
                menuPage = MenuPage.Levels;
            if (IsMetro)
                GUI.Label(new Rect(x + 115f, y, 255f, 26f), "Station 1 to Station 2", hudText);
            GUI.Label(new Rect(x, y + 27, 385, 72), LevelName, menuTitle);
            GUI.Label(new Rect(x, y + 130, 388, 25), $"{LevelDifficulty}   ·   {runLength:F0} sec   ·   Best {FormatProgress(bestProgress)}", hudText);
            DrawLineChoices(x, y + 173f);
            if (DrawButton(new Rect(x, y + 299, 384, 47), IsMetro ? "Board at Station 1" : "Start level", true))
                StartRun(cinematic: true);
            if (checkpointIndex >= 0 &&
                DrawButton(new Rect(x, y + 353, 384, 43), CheckpointButtonText(), false))
                StartRun(checkpointIndex);
            if (creatorAutoEnabled && DrawButton(new Rect(x, y + (checkpointIndex >= 0 ? 403 : 353), 384, 43), "Auto Watch", false))
                StartAutoWatch();
            GUI.Label(new Rect(x, y + (creatorAutoEnabled ? 452 : 417), 388, 24),
                Application.isMobilePlatform ? "Tap to turn" : "Space or left click to turn", menuBody);
            return;
        }

        bool cleared = state == RunState.Finished;
        GUI.Label(new Rect(x, y, 385, 24), LevelName.ToUpperInvariant(), hudText);
        GUI.Label(new Rect(x, y + 24, 385, 63),
            cleared ? (IsMetro ? "Station 2" : autoPlaying ? "Auto Watch" : "Level cleared") : "Game over", menuTitle);
        if (cleared && !autoPlaying)
            DrawCrown(new Rect(x + 315, y + 41, 36, 25), CrownGold);
        GUI.Label(new Rect(x, y + 94, 384, 85), FormatProgress(runProgress), scoreNumber);
        GUI.Label(new Rect(x, y + 184, 388, 26), cleared ? (autoPlaying ? "Preview complete" : "Crown earned") : missMessage, menuBody);
        GUI.Label(new Rect(x, y + 220, 390, 26), $"Best  {FormatProgress(bestProgress)}", hudText);
        float buttonsY = y + 270;
        if (!cleared && checkpointIndex >= 0)
        {
            if (DrawButton(new Rect(x, buttonsY, 389, 47), CheckpointButtonText(), true))
                StartRun(checkpointIndex);
            if (DrawButton(new Rect(x, buttonsY + 55, 389, 45), "Restart level", false))
                StartRun();
        }
        else if (DrawButton(new Rect(x, buttonsY, 389, 47), autoPlaying ? "Watch again" : cleared ? "Play again" : "Retry", true))
        {
            RestartFromResult();
        }
        if (DrawButton(new Rect(x, buttonsY + (cleared || checkpointIndex < 0 ? 55 : 108), 389, 44), "Level select", false))
            ReturnToLevelSelect();
    }

    private string CheckpointButtonText()
    {
        float progress = (float)(RouteCheckpoints[checkpointIndex] / runLength);
        return $"Continue from checkpoint  ·  {FormatProgress(progress)}";
    }

    private bool DrawButton(Rect rect, string label, bool primary)
    {
        bool hover = rect.Contains(Event.current.mousePosition);
        Fill(rect, primary ? new Color(0.13f, hover ? 0.43f : 0.35f, 0.52f)
            : new Color(0.10f, hover ? 0.26f : 0.18f, 0.31f));
        return GUI.Button(rect, label, menuButton);
    }

    private static GUIStyle LabelStyle(int fontSize, Color color, bool bold)
    {
        var style = new GUIStyle(GUI.skin.label)
        {
            fontSize = fontSize,
            fontStyle = bold ? FontStyle.Bold : FontStyle.Normal
        };
        style.normal.textColor = color;
        style.hover.textColor = color;
        style.active.textColor = color;
        return style;
    }

    private static string FormatProgress(float value) => $"{Mathf.FloorToInt(value * 100f)}%";

    private static void Fill(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
