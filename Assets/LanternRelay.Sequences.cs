using System;
using System.IO;
using UnityEngine;

public sealed partial class LanternRelay
{
    private const double ScoreIntro = 2.52;
    private const float FallDuration = 1.67f;
    private const float FinishDuration = 5.90f;
    private double scoreLead;
    private AudioClip ownedScore;
    private double sequenceStart;
    private Vector3 sequenceOrigin;
    private Vector3 sequenceDirection;
    private Vector3 sequenceCameraOrigin;
    private Vector3 sequenceArrival;
    private Vector3 arrivalSocket;
    private Transform arrivalBeam;
    private LineRenderer arrivalRing;
    private LineRenderer launchRing;
    private LineRenderer splashRing;
    private double splashAt = -1d;
    private string crashReason;

    private void LoadTideglassScore()
    {
        if (music != null && music.name == "TideglassScore" && music.length >= 65f && music.length <= 70f)
        {
            scoreLead = ScoreIntro;
            return;
        }

        ownedScore = ReadPcmScore("TideglassScore");
        if (ownedScore != null)
        {
            music = ownedScore;
            scoreLead = ScoreIntro;
        }
    }

    private void LoadSunforgeScore() => LoadLevelScore("SunforgeScore", SunforgeChart.LeadIn);

    private void LoadLevelScore(string name, double intro)
    {
        if (!Application.isMobilePlatform)
            ownedScore = ReadPcmScore(name);
        music = ownedScore != null ? ownedScore : Resources.Load<AudioClip>(name);
        scoreLead = intro;
        if (music == null)
            Debug.LogError($"Score {name} is missing.");
    }

    private static AudioClip ReadPcmScore(string name)
    {
        string path = Path.Combine(Application.streamingAssetsPath, name + ".wav");
        if (!File.Exists(path))
            return null;

        try
        {
            using (var reader = new BinaryReader(File.OpenRead(path)))
            {
                Stream stream = reader.BaseStream;
                if (reader.ReadInt32() != 0x46464952)
                    throw new InvalidDataException("Missing RIFF header.");
                reader.ReadInt32();
                if (reader.ReadInt32() != 0x45564157)
                    throw new InvalidDataException("Missing WAVE header.");

                int channels = 0;
                int sampleRate = 0;
                while (stream.Position <= stream.Length - 8)
                {
                    int chunk = reader.ReadInt32();
                    int size = reader.ReadInt32();
                    long next = stream.Position + size + (size & 1);
                    if (size < 0 || next > stream.Length)
                        throw new InvalidDataException("Incomplete WAV chunk.");
                    if (chunk == 0x20746d66 && size >= 16)
                    {
                        int format = reader.ReadUInt16();
                        channels = reader.ReadUInt16();
                        sampleRate = reader.ReadInt32();
                        reader.ReadInt32();
                        reader.ReadUInt16();
                        if (format != 1 || channels != 2 || sampleRate != 44100 || reader.ReadUInt16() != 16)
                            throw new InvalidDataException("Expected stereo PCM16 audio at 44.1 kHz.");
                    }
                    else if (chunk == 0x61746164 && channels != 0)
                    {
                        int frames = size / (channels * 2);
                        if (frames < sampleRate * 65 || frames > sampleRate * 70 || size % 4 != 0)
                            throw new InvalidDataException("Unexpected score length.");
                        byte[] bytes = reader.ReadBytes(size);
                        var samples = new float[frames * channels];
                        for (int i = 0; i < samples.Length; i++)
                        {
                            int offset = i * 2;
                            samples[i] = unchecked((short)(bytes[offset] | bytes[offset + 1] << 8)) / 32768f;
                        }
                        AudioClip score = AudioClip.Create(name, frames, channels, sampleRate, false);
                        if (!score.SetData(samples, 0))
                            throw new InvalidDataException("Unity could not load the score.");
                        return score;
                    }
                    stream.Position = next;
                }
                throw new InvalidDataException("Missing WAV audio data.");
            }
        }
        catch (Exception error) when (error is IOException || error is InvalidDataException || error is UnauthorizedAccessException)
        {
            Debug.LogWarning($"Could not load {name}. {error.Message}");
            return null;
        }
    }

    private void UpdateIntro()
    {
        float t = IntroProgress();
        float glide = Mathf.SmoothStep(1f, 0f, t);
        cameraAnchor = player.position + (Directions[heading] * 3.10f + Vector3.down * 0.93f) * glide;
        if (IsMetro)
        {
            float stationShot = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.60f, .99f, t));
            cameraAnchor = Vector3.Lerp(player.position, metroBoardingFocus + Vector3.up * .85f, stationShot * .78f);
            followCamera.orthographicSize = Mathf.Lerp(TideglassPlayZoom, mobileLayout ? TideglassPlayZoom : 4.9f, stationShot);
        }
        else if (mobileLayout)
            followCamera.orthographicSize = Mathf.Lerp(TideglassPlayZoom, PortraitMenuZoom, glide);
        PlaceTideglassCamera(glide);
        launchRing.enabled = t >= 0.18f && t < 1f;
        launchRing.transform.localScale = Vector3.one * Mathf.Lerp(0.54f, 1.28f, t);
        launchRing.widthMultiplier = Mathf.Sin(t * Mathf.PI) * 0.12f;
        if (t >= 1f)
            state = RunState.Playing;
    }

    private float IntroProgress()
    {
        if (scoreLead > 0d)
            return Mathf.Clamp01((float)(audioSource.timeSamples / (music.frequency * scoreLead)));
        return Mathf.Clamp01((float)((Time.unscaledTimeAsDouble - sequenceStart) / (moveFrom - sequenceStart)));
    }

    private void BeginFall(Vector3 direction, string reason = "Fell off the road")
    {
        TracePlaytest("fall", lastMotionSample + runOffset);
        sequenceStart = Time.unscaledTimeAsDouble;
        sequenceOrigin = player.position;
        sequenceDirection = direction;
        crashReason = reason;
        splashAt = -1d;
        state = RunState.Crashing;
    }

    private void UpdateCrash()
    {
        float age = Mathf.Max(0f, (float)(Time.unscaledTimeAsDouble - sequenceStart));
        float horizontal = Speed * (1f - Mathf.Exp(-2.4f * age)) / 2.4f;
        player.position = sequenceOrigin + sequenceDirection * horizontal + Vector3.down * (13f * age * age);
        if (!IsClassicLine)
        {
            trail.SetPosition(trail.positionCount - 1, player.position);
            UpdateLineWake();
        }
        audioSource.volume = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.52f));
        float floor = IsMetro || IsAurora ? sequenceOrigin.y - 5.1f : IsSunforge ? ForgeFloor : WaterHeight;
        if (splashAt < 0d && player.position.y <= floor)
        {
            splashAt = Time.unscaledTimeAsDouble;
            if (IsSunforge || IsAurora || IsMetro)
                player.gameObject.SetActive(false);
            splashRing.transform.position = new Vector3(player.position.x, floor + 0.024f, player.position.z);
            splashRing.enabled = true;
        }
        if (splashAt >= 0d)
        {
            float splash = Mathf.Clamp01((float)(Time.unscaledTimeAsDouble - splashAt) / 0.48f);
            splashRing.transform.localScale = Vector3.one * Mathf.Lerp(0.22f, 1.5f, splash);
            splashRing.widthMultiplier = Mathf.Lerp(0.12f, 0f, splash);
            splashRing.enabled = splash < 1f;
        }
        if (age >= FallDuration)
            FinishCrash(crashReason);
    }

    private void BeginEnding()
    {
        sequenceStart = Time.unscaledTimeAsDouble;
        sequenceOrigin = player.position;
        Vector3 direction = Directions[heading];
        // Keep the cube on the line it entered on. Centering it on the beacon
        // would pull the last stretch of trail sideways for off-center arrivals.
        float distance = Vector3.Dot(arrivalSocket - sequenceOrigin, direction);
        sequenceArrival = sequenceOrigin + direction * Mathf.Max(0f, distance);
        sequenceCameraOrigin = cameraAnchor;
        runProgress = 1f;
        TracePlaytest("clear", lastMotionSample + runOffset);
        UpdateCourseReveal(runLength, false);
        state = RunState.Ending;
        SaveBest();
    }

    private void UpdateEnding()
    {
        float age = Mathf.Max(0f, (float)(Time.unscaledTimeAsDouble - sequenceStart));
        float travel = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 1.24f));
        Vector3 head = Vector3.Lerp(sequenceOrigin, sequenceArrival, travel);
        player.position = head;
        Vector3 trailEnd = head - Vector3.up * HeadHeight;
        if ((trailEnd - tailCorners[tailCorners.Count - 1]).sqrMagnitude >= 0.12f)
            tailCorners.Add(trailEnd);
        DrawRoadTrail();

        float reveal = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 3.8f));
        Vector3 endFocus = IsMetro ? Vector3.Lerp(arrivalSocket, metroArrivalFocus, .45f) : arrivalSocket;
        cameraAnchor = Vector3.Lerp(sequenceCameraOrigin, endFocus + Vector3.up * 1.18f, reveal);
        float playZoom = TideglassPlayZoom;
        followCamera.orthographicSize = Mathf.Lerp(playZoom, mobileLayout ? playZoom * 1.16f : 10.25f, reveal);
        PlaceTideglassCamera();
        float ignition = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 1.05f) / 1.80f));
        arrivalBeam.gameObject.SetActive(ignition > 0f);
        if (IsMetro)
        {
            arrivalBeam.localScale = new Vector3(.56f, .35f + 2.6f * ignition, .56f);
            arrivalBeam.position = arrivalSocket + Vector3.up * (1.25f + 1.1f * ignition);
        }
        else if (IsAurora)
        {
            arrivalBeam.localScale = Vector3.one * Mathf.Lerp(.18f, .58f, ignition);
            arrivalBeam.rotation = Quaternion.Euler(age * 13f, age * 35f, 25f);
        }
        else if (IsSunforge)
        {
            float lift = Mathf.SmoothStep(0f, 1f, ignition);
            arrivalBeam.localScale = new Vector3(0.28f + 0.68f * ignition, 0.11f, 0.28f + 0.68f * ignition);
            arrivalBeam.position = arrivalSocket + Vector3.up * (0.20f + 2.92f * lift);
            arrivalBeam.rotation = Quaternion.Euler(55f * lift, age * 44f, 0f);
        }
        else
        {
            arrivalBeam.localScale = new Vector3(0.15f, Mathf.Max(0.01f, 4.35f * ignition), 0.15f);
            arrivalBeam.position = arrivalSocket + Vector3.up * (2.08f + arrivalBeam.localScale.y * 0.5f);
        }
        arrivalRing.enabled = ignition > 0f;
        arrivalRing.transform.localScale = Vector3.one * Mathf.Lerp(0.45f, 3.25f, ignition);
        arrivalRing.widthMultiplier = Mathf.Lerp(0.075f, 0.15f, ignition);
        if (age >= FinishDuration)
            state = RunState.Finished;
    }

    private void ResetSequenceVisuals()
    {
        arrivalBeam.gameObject.SetActive(false);
        arrivalRing.enabled = false;
        launchRing.enabled = false;
        splashRing.enabled = false;
        splashAt = -1d;
    }

    private LineRenderer WaterRing(string label, Material material, Vector3 position)
    {
        var ripple = new GameObject(label);
        ripple.transform.SetParent(geometryParent != null ? geometryParent : transform);
        ripple.transform.position = position;
        var ring = ripple.AddComponent<LineRenderer>();
        ring.sharedMaterial = material;
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = 48;
        ring.alignment = LineAlignment.View;
        ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        for (int i = 0; i < ring.positionCount; i++)
        {
            float angle = i * 2f * Mathf.PI / ring.positionCount;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)));
        }
        ring.enabled = false;
        return ring;
    }

    private void DrawCinematic(float width, float height)
    {
        float age = Mathf.Max(0f, (float)(Time.unscaledTimeAsDouble - sequenceStart));
        bool intro = state == RunState.Intro;
        float visibility = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - (intro ? 0.13f : 1.08f)) / 0.58f));
        if (intro)
            visibility *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - IntroProgress()) * 4.6f));
        if (intro)
            Fill(new Rect(0, 0, width, height), new Color(0.018f, 0.056f, 0.066f, 0.78f * (1f - Mathf.Clamp01(age / 0.60f))));
        float letterbox = 29f * visibility;
        Fill(new Rect(0, 0, width, letterbox), PanelColor);
        Fill(new Rect(0, height - letterbox, width, letterbox), PanelColor);
        float labelWidth = mobileLayout ? Mathf.Min(width - 32f, 445f) : 445f;
        float labelHeight = intro ? (IsMetro ? 137f : 114f) : 98f;
        var label = new Rect(mobileLayout ? (width - labelWidth) * 0.5f : 56f, height - labelHeight - 42f, labelWidth, labelHeight);
        Fill(label, new Color(0.031f, 0.079f, 0.098f, 0.84f * visibility));
        Color prior = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, visibility);
        string title = intro ? LevelName : IsAurora ? "Sky aligned" : IsSunforge ? "Sun awakened" : "Beacon lit";
        string caption = intro ? LevelSong : IsAurora ? "The observatory is tracking." :
            IsSunforge ? "The kiln is alight." : "The channel is open.";
        if (IsMetro)
        {
            float progress = intro ? IntroProgress() : 1f;
            title = intro ? "Station 1" : "Station 2";
            caption = intro ? (progress < .55f ? "Boarding for Station 2" :
                progress < MetroDispatchProgress ? "Doors closing" : "Departing for Station 2") : "Arrived from Station 1";
        }
        if (mobileLayout)
            PreparePhoneStyles();
        GUI.Label(new Rect(label.x + 15f, label.y + 2f, labelWidth - 30f, 58f), title, mobileLayout ? phoneTitle : menuTitle);
        GUI.Label(new Rect(label.x + 17f, label.y + 59f, labelWidth - 34f, 24f), caption, menuBody);
        if (intro && IsMetro)
            GUI.Label(new Rect(label.x + 17f, label.y + 82f, labelWidth - 34f, 23f), LevelSong, menuBody);
        if (intro)
            GUI.Label(new Rect(label.x + 17f, label.y + (IsMetro ? 106f : 84f), labelWidth - 34f, 23f), LevelArtists, menuBody);
        GUI.color = prior;
    }

    private void DrawFallOverlay(float width, float height)
    {
        float age = (float)(Time.unscaledTimeAsDouble - sequenceStart);
        float fade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 0.43f) / 1.12f));
        Fill(new Rect(0, 0, width, height), new Color(0.015f, 0.043f, 0.055f, 0.40f * fade));
        if (fade <= 0.12f)
            return;
        var label = new Rect(mobileLayout ? (width - 320f) * 0.5f : 56f, height - 108f, 320f, 60f);
        Fill(label, new Color(0.031f, 0.079f, 0.098f, 0.84f * fade));
        Color prior = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.Label(new Rect(label.x + 14f, label.y + 6f, 280f, 22f), crashReason, hudText);
        GUI.Label(new Rect(label.x + 14f, label.y + 30f, 280f, 24f), $"Reached  {FormatProgress(runProgress)}", menuBody);
        if (age >= 0.85f)
            GUI.Label(new Rect(label.x + 163f, label.y + 30f, 147f, 24f), mobileLayout ? "Tap to retry" : "Space to retry", hudText);
        GUI.color = prior;
    }
}
