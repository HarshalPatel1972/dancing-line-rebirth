using UnityEngine;

public sealed partial class LanternRelay
{
    private static readonly Color PhoneBackground = new Color(.036f, .043f, .074f);
    private static readonly Color PhoneSurface = new Color(.081f, .099f, .150f);
    private static readonly Color PhoneRaised = new Color(.128f, .158f, .228f);
    private static readonly Color PhoneText = new Color(.951f, .963f, .995f);
    private static readonly Color PhoneMuted = new Color(.68f, .73f, .83f);
    private static readonly Color PhoneMint = new Color(.65f, .98f, .84f);
    private static readonly Color PhoneOnMint = new Color(.067f, .17f, .15f);
    private static readonly int PhoneVolumeHint = "TurnToTheBeat.PhoneVolume".GetHashCode();

    private GUIStyle phoneTitle, phoneHeadline, phoneBody, phoneDetail, phoneAction, phonePrimary;
    private GUIStyle phoneTab, phoneSelectedTab, phoneSkinLabel;
    private Vector2 phoneCatalogScroll;
    private LevelInfo[] phoneLevels;
    private Vector2 phoneDragOrigin;
    private bool phoneScrollTracking, phoneDragging;

    private void PreparePhoneStyles()
    {
        if (phoneTitle != null)
            return;
        phoneTitle = LabelStyle(34, PhoneText, true);
        phoneHeadline = LabelStyle(23, PhoneText, true);
        phoneBody = LabelStyle(17, PhoneText, false);
        phoneDetail = LabelStyle(15, PhoneMuted, false);
        phoneAction = PhoneCenteredStyle(17, PhoneText);
        phonePrimary = PhoneCenteredStyle(17, PhoneOnMint);
        phoneTab = PhoneCenteredStyle(14, PhoneMuted);
        phoneSelectedTab = PhoneCenteredStyle(14, PhoneMint);
        phoneSkinLabel = PhoneCenteredStyle(13, PhoneText);
    }

    private static GUIStyle PhoneCenteredStyle(int size, Color color)
    {
        GUIStyle style = LabelStyle(size, color, true);
        style.alignment = TextAnchor.MiddleCenter;
        return style;
    }

    private static Rect PhoneColumn(float width, float y, float height)
    {
        float available = Mathf.Min(520f, width - 32f);
        return new Rect((width - available) * .5f, y, available, height);
    }

    private static void PhoneRound(Rect box, Color color, float radius = 16f)
    {
        GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);
    }

    private bool PhoneButton(Rect box, string label, bool primary = false)
    {
        PhoneRound(box, primary ? PhoneMint : PhoneRaised, 18f);
        return GUI.Button(box, label, primary ? phonePrimary : phoneAction);
    }

    private void PhoneArtwork(Rect box, LevelInfo level, float brightness = 1f)
    {
        Texture2D art = VenueArtwork(level.Id);
        PhoneRound(box, PhoneRaised);
        if (art != null)
            GUI.DrawTexture(box, art, ScaleMode.ScaleAndCrop, false, 0f,
                new Color(brightness, brightness, brightness), 0f, 16f);
        else
            DrawRouteMark(box, level.Accent, .85f);
    }

    private void DrawPhoneMenu(float width, float height)
    {
        PreparePhoneStyles();
        const float tabBarHeight = 76f;
        Rect area = PhoneColumn(width, 0f, height - tabBarHeight);
        switch (menuPage)
        {
            case MenuPage.Home:
                DrawPhoneHome(area);
                break;
            case MenuPage.Levels:
                DrawPhoneCatalog(area);
                break;
            case MenuPage.Settings:
                DrawPhoneSettings(area);
                break;
        }
        var footer = new Rect(0f, height - tabBarHeight, width, tabBarHeight);
        Fill(footer, PhoneSurface);
        Fill(new Rect(0f, footer.y, width, 1f), PhoneRaised);
        float tabWidth = area.width / 3f;
        DrawPhoneTab(new Rect(area.x, footer.y + 5f, tabWidth, 62f), MenuPage.Home, "Home");
        DrawPhoneTab(new Rect(area.x + tabWidth, footer.y + 5f, tabWidth, 62f), MenuPage.Levels, "Levels");
        DrawPhoneTab(new Rect(area.x + 2f * tabWidth, footer.y + 5f, tabWidth, 62f), MenuPage.Settings, "Settings");
    }

    private void DrawPhoneTab(Rect target, MenuPage page, string label)
    {
        bool selected = menuPage == page;
        float x = target.center.x, y = target.y + 16f;
        if (selected)
            PhoneRound(new Rect(x - 26f, y - 11f, 52f, 27f), new Color(.16f, .28f, .31f), 12f);
        Color ink = selected ? PhoneMint : PhoneMuted;
        switch (page)
        {
            case MenuPage.Home:
                GuiLine(new Vector2(x - 8f, y + 2f), new Vector2(x, y - 5f), 2f, ink);
                GuiLine(new Vector2(x, y - 5f), new Vector2(x + 8f, y + 2f), 2f, ink);
                Fill(new Rect(x - 5f, y + 1f, 10f, 7f), ink);
                break;
            case MenuPage.Levels:
                for (int cell = 0; cell < 4; cell++)
                    PhoneRound(new Rect(x - 7f + cell % 2 * 8f, y - 5f + cell / 2 * 8f, 6f, 6f), ink, 1.5f);
                break;
            case MenuPage.Settings:
                Fill(new Rect(x - 8f, y - 3f, 16f, 2f), ink);
                Fill(new Rect(x - 8f, y + 5f, 16f, 2f), ink);
                PhoneRound(new Rect(x - 5f, y - 5f, 5f, 6f), ink, 1f);
                PhoneRound(new Rect(x + 2f, y + 3f, 5f, 6f), ink, 1f);
                break;
        }
        GUI.Label(new Rect(target.x, target.y + 33f, target.width, 22f), label, selected ? phoneSelectedTab : phoneTab);
        if (GUI.Button(target, GUIContent.none, GUIStyle.none))
        {
            if (menuPage == MenuPage.Settings)
                PlayerPrefs.Save();
            menuPage = page;
        }
    }

    private void DrawPhoneHome(Rect area)
    {
        GUI.Label(new Rect(area.x, 22f, area.width, 54f), GameTitle, phoneTitle);
        GUI.Label(new Rect(area.x + 1f, 75f, area.width, 28f), "Tap to turn with the beat", phoneDetail);
        float imageHeight = Mathf.Clamp(area.height - 303f, 226f, 410f);
        var cover = new Rect(area.x, 120f, area.width, imageHeight);
        PhoneArtwork(cover, Metro, .88f);
        var caption = new Rect(cover.x + 12f, cover.yMax - 61f, cover.width - 24f, 49f);
        PhoneRound(caption, new Color(.05f, .059f, .091f, .96f), 13f);
        GUI.Label(new Rect(caption.x + 13f, caption.y + 5f, caption.width - 92f, 39f), Metro.Name, phoneHeadline);
        GUI.Label(new Rect(caption.xMax - 55f, caption.y + 13f, 45f, 25f), Metro.Difficulty, phoneDetail);
        if (PhoneButton(new Rect(area.x, cover.yMax + 14f, area.width, 57f), "Play Redline Metro", true))
            OpenLevel(Metro.Id);
        if (PhoneButton(new Rect(area.x, cover.yMax + 82f, area.width, 54f), "Browse all levels"))
            menuPage = MenuPage.Levels;
    }

    private void DrawPhoneCatalog(Rect area)
    {
        phoneLevels ??= new[] { Metro, Aurora, Forge, Coast };
        GUI.Label(new Rect(area.x, 19f, area.width - 108f, 56f), "Levels", phoneTitle);
        int completed = 0;
        foreach (LevelInfo level in phoneLevels)
            if (ReadLevelBest(level.Id) >= 1f)
                completed++;
        DrawCrown(new Rect(area.xMax - 81f, 41f, 21f, 15f), CrownGold);
        GUI.Label(new Rect(area.xMax - 52f, 33f, 53f, 30f), $"{completed} / {phoneLevels.Length}", phoneBody);
        var viewport = new Rect(area.x, 88f, area.width, area.height - 96f);
        const float row = 111f;
        float contentHeight = row * phoneLevels.Length;
        HandlePhoneScroll(viewport, contentHeight);
        phoneCatalogScroll = GUI.BeginScrollView(viewport, phoneCatalogScroll, new Rect(0f, 0f, area.width - 14f, contentHeight),
            false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
        for (int i = 0; i < phoneLevels.Length; i++)
            DrawPhoneLevelCard(new Rect(0f, i * row, area.width - 14f, row - 10f), phoneLevels[i]);
        GUI.EndScrollView();
    }

    private void HandlePhoneScroll(Rect viewport, float contentHeight)
    {
        Event evt = Event.current;
        if (evt.type == EventType.MouseDown)
        {
            phoneScrollTracking = viewport.Contains(evt.mousePosition);
            phoneDragOrigin = evt.mousePosition;
            phoneDragging = false;
        }
        else if (evt.type == EventType.MouseDrag && phoneScrollTracking && contentHeight > viewport.height)
        {
            if (!phoneDragging && Mathf.Abs(evt.mousePosition.y - phoneDragOrigin.y) > 7f)
            {
                phoneDragging = true;
                GUIUtility.hotControl = 0;
            }
            if (phoneDragging)
            {
                phoneCatalogScroll.y = Mathf.Clamp(phoneCatalogScroll.y - evt.delta.y, 0f, contentHeight - viewport.height);
                evt.Use();
            }
        }
        else if (evt.type == EventType.MouseUp)
        {
            phoneScrollTracking = false;
            if (phoneDragging)
            {
                phoneDragging = false;
                evt.Use();
            }
        }
    }

    private void DrawPhoneLevelCard(Rect box, LevelInfo level)
    {
        PhoneRound(box, PhoneSurface);
        PhoneArtwork(new Rect(box.x + 9f, box.y + 9f, 84f, box.height - 18f), level);
        float x = box.x + 105f;
        GUI.Label(new Rect(x, box.y + 8f, box.xMax - x - 18f, 31f), level.Name, phoneBody);
        GUI.Label(new Rect(x, box.y + 40f, box.xMax - x - 29f, 26f),
            $"{level.Difficulty}  ·  Best {FormatProgress(ReadLevelBest(level.Id))}", phoneDetail);
        float best = ReadLevelBest(level.Id);
        var rail = new Rect(x + 3f, box.y + 77f, box.xMax - x - 47f, 4f);
        PhoneRound(rail, PhoneRaised, 2f);
        if (best > 0f)
            PhoneRound(new Rect(rail.x, rail.y, rail.width * best, rail.height), level.Accent, 2f);
        if (best >= 1f)
            DrawCrown(new Rect(box.xMax - 30f, box.y + 68f, 18f, 13f), CrownGold);
        else
            GUI.Label(new Rect(box.xMax - 25f, box.y + 62f, 17f, 24f), "›", phoneBody);
        if (GUI.Button(box, GUIContent.none, GUIStyle.none))
            OpenLevel(level.Id);
    }

    private void DrawPhoneSettings(Rect area)
    {
        GUI.Label(new Rect(area.x, 19f, area.width, 56f), "Settings", phoneTitle);
        var volume = new Rect(area.x, 89f, area.width, 118f);
        PhoneRound(volume, PhoneSurface);
        GUI.Label(new Rect(volume.x + 15f, volume.y + 8f, 190f, 32f), "Master volume", phoneBody);
        GUI.Label(new Rect(volume.xMax - 66f, volume.y + 8f, 58f, 32f), $"{Mathf.RoundToInt(masterVolume * 100f)}%", phoneDetail);
        DrawPhoneVolume(new Rect(volume.x + 22f, volume.y + 48f, volume.width - 44f, 54f));
        var timing = new Rect(area.x, 221f, area.width, 63f);
        PhoneRound(timing, PhoneSurface);
        GUI.Label(new Rect(timing.x + 14f, timing.y + 17f, 200f, 30f), "Timing feedback", phoneBody);
        var status = new Rect(timing.xMax - 75f, timing.y + 13f, 62f, 37f);
        PhoneRound(status, timingGradesEnabled ? PhoneMint : PhoneRaised, 17f);
        GUI.Label(status, timingGradesEnabled ? "On" : "Off", timingGradesEnabled ? phonePrimary : phoneTab);
        if (GUI.Button(timing, GUIContent.none, GUIStyle.none))
        {
            timingGradesEnabled = !timingGradesEnabled;
            PlayerPrefs.SetInt(TimingPref, timingGradesEnabled ? 1 : 0);
            PlayerPrefs.Save();
        }
        if (PhoneButton(new Rect(area.x, 307f, area.width, 54f), "Exit game"))
            Application.Quit();
    }

    private void DrawPhoneVolume(Rect control)
    {
        int id = GUIUtility.GetControlID(PhoneVolumeHint, FocusType.Passive, control);
        Event evt = Event.current;
        EventType type = evt.GetTypeForControl(id);
        if (type == EventType.MouseDown && control.Contains(evt.mousePosition))
            GUIUtility.hotControl = id;
        if (GUIUtility.hotControl == id &&
            (type == EventType.MouseDown || type == EventType.MouseDrag || type == EventType.MouseUp))
        {
            masterVolume = Mathf.InverseLerp(control.x, control.xMax, evt.mousePosition.x);
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(VolumePref, masterVolume);
            if (type == EventType.MouseUp)
            {
                GUIUtility.hotControl = 0;
                PlayerPrefs.Save();
            }
            evt.Use();
        }
        float x = Mathf.Lerp(control.x, control.xMax, masterVolume);
        PhoneRound(new Rect(control.x, control.center.y - 3f, control.width, 6f), PhoneRaised, 3f);
        if (masterVolume > 0f)
            PhoneRound(new Rect(control.x, control.center.y - 3f, x - control.x, 6f), PhoneMint, 3f);
        PhoneRound(new Rect(x - 10f, control.center.y - 10f, 20f, 20f), PhoneMint, 10f);
    }

    private void DrawPhoneRunPanel(float width, float height)
    {
        PreparePhoneStyles();
        bool ready = state == RunState.Ready;
        bool cleared = state == RunState.Finished;
        bool canContinue = checkpointIndex >= 0 && !cleared;
        Rect panel = PhoneColumn(width, height - (ready ? 378f : 302f), ready ? 362f : 286f);
        PhoneRound(panel, PhoneBackground, 22f);
        float x = panel.x + 16f, w = panel.width - 32f;
        if (ready)
        {
            Rect back = PhoneColumn(width, 14f, 54f);
            if (PhoneButton(new Rect(back.x, back.y, 101f, 54f), "‹ Levels"))
            {
                menuPage = MenuPage.Levels;
                return;
            }
            GUI.Label(new Rect(x, panel.y + 12f, w, 49f), LevelName, phoneTitle);
            GUI.Label(new Rect(x, panel.y + 62f, w, 24f),
                $"{LevelDifficulty}  ·  {runLength:F0} sec  ·  Best {FormatProgress(bestProgress)}", phoneDetail);
            if (IsMetro)
                GUI.Label(new Rect(x, panel.y + 88f, w, 24f), "Station 1 to Station 2", phoneDetail);
            DrawPhoneLineChoices(new Rect(x, panel.y + 121f, w, 89f));
            float actionY = panel.yMax - (canContinue ? 124f : 65f);
            if (canContinue && PhoneButton(new Rect(x, actionY, w, 52f), CheckpointButtonText(), true))
                StartRun(checkpointIndex);
            if (PhoneButton(new Rect(x, actionY + (canContinue ? 58f : 0f), w, 52f),
                IsMetro ? "Board at Station 1" : "Start level", !canContinue))
                StartRun(cinematic: true);
            return;
        }

        GUI.Label(new Rect(x, panel.y + 11f, w, 47f),
            cleared ? (IsMetro ? "Station 2" : "Level cleared") : "Game over", phoneTitle);
        GUI.Label(new Rect(x, panel.y + 60f, w, 72f), FormatProgress(runProgress), scoreNumber);
        if (cleared)
            DrawCrown(new Rect(panel.xMax - 58f, panel.y + 81f, 32f, 23f), CrownGold);
        GUI.Label(new Rect(x, panel.y + 136f, w, 25f),
            cleared ? $"Crown earned  ·  Best {FormatProgress(bestProgress)}" : missMessage, phoneDetail);
        float y = panel.yMax - (canContinue ? 117f : 61f);
        if (canContinue)
        {
            if (PhoneButton(new Rect(x, y, w, 53f), CheckpointButtonText(), true))
                StartRun(checkpointIndex);
            y += 57f;
        }
        float half = (w - 8f) * .5f;
        if (PhoneButton(new Rect(x, y, half, 53f), cleared ? "Play again" : canContinue ? "Restart" : "Retry", !canContinue))
            StartRun();
        if (PhoneButton(new Rect(x + half + 8f, y, half, 53f), "Levels"))
            ReturnToLevelSelect();
    }

    private void DrawPhoneLineChoices(Rect area)
    {
        GUI.Label(new Rect(area.x, area.y, area.width, 22f), "Signal line", phoneDetail);
        const float gap = 6f;
        float size = (area.width - (SignalStyles.Length - 1) * gap) / SignalStyles.Length;
        for (int i = 0; i < SignalStyles.Length; i++)
        {
            var card = new Rect(area.x + i * (size + gap), area.y + 25f, size, 61f);
            PhoneRound(card, i == selectedLine ? PhoneRaised : PhoneSurface, 12f);
            if (skinPreviews[i] != null)
                GUI.DrawTexture(new Rect(card.x + 4f, card.y + 2f, card.width - 8f, 35f), skinPreviews[i], ScaleMode.ScaleToFit);
            if (i == selectedLine)
                PhoneRound(new Rect(card.center.x - 11f, card.yMax - 4f, 22f, 2f), SignalStyles[i].Color, 1f);
            GUI.Label(new Rect(card.x, card.y + 36f, card.width, 20f), SignalStyles[i].Name, phoneSkinLabel);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none))
                SelectLine(i);
        }
    }

    private void DrawPhoneHud(float width)
    {
        PreparePhoneStyles();
        Rect panel = PhoneColumn(width, 10f, IsMetro ? 92f : 70f);
        PhoneRound(panel, PhoneBackground, 17f);
        GUI.Label(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 96f, 26f), LevelName, phoneBody);
        GUI.Label(new Rect(panel.xMax - 62f, panel.y + 8f, 56f, 26f), FormatProgress(runProgress), phoneBody);
        var bar = new Rect(panel.x + 16f, panel.y + 44f, panel.width - 32f, 7f);
        PhoneRound(bar, PhoneRaised, 3f);
        if (runProgress > 0f)
            PhoneRound(new Rect(bar.x, bar.y, bar.width * runProgress, 7f), CurrentLevel.Accent, 3f);
        for (int i = 0; i < RouteCheckpoints.Length; i++)
        {
            float x = bar.x + bar.width * (float)(RouteCheckpoints[i] / runLength);
            PhoneRound(new Rect(x - 2f, bar.y - 3f, 4f, 13f), i <= checkpointIndex ? PhoneText : PhoneMuted, 1f);
        }
        if (IsMetro)
        {
            GUI.Label(new Rect(bar.x - 2f, panel.y + 61f, 105f, 21f), "Station 1", phoneDetail);
            GUI.Label(new Rect(bar.xMax - 66f, panel.y + 61f, 100f, 21f), "Station 2", phoneDetail);
        }
        bool pickup = CheckpointPickup > 0d && runOffset > 0d && AudioSettings.dspTime < motionDspStart;
        bool checkpoint = Time.unscaledTimeAsDouble < checkpointNoticeUntil;
        bool grade = Time.unscaledTimeAsDouble < turnFeedbackUntil;
        if (!pickup && !checkpoint && !grade)
            return;
        var badge = new Rect(panel.center.x - 81f, panel.yMax + 8f, 162f, 33f);
        PhoneRound(badge, PhoneSurface);
        Color before = GUI.color;
        GUI.color = pickup || checkpoint ? PhoneMint : TurnGradeColors[(int)turnGrade];
        GUI.Label(badge, pickup ? "Get ready" : checkpoint ? "Checkpoint reached" : TurnGradeLabels[(int)turnGrade], phoneAction);
        GUI.color = before;
    }
}
