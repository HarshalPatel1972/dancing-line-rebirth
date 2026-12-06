using UnityEngine;
using UnityEngine.SceneManagement;
using System.IO;

public sealed partial class LanternRelay
{
    private enum LevelId { LanternCoast, Sunforge, AuroraObservatory, RedlineMetro }
    private enum MenuPage { Home, Levels, Settings, Level }
    public const string GameTitle = "Turn to the Beat";
    private const string VolumePref = "TurnToTheBeat.Volume";
    private const string TimingPref = "TurnToTheBeat.TimingGrades";
    private const string WindowPref = "TurnToTheBeat.FullScreen";
    private static readonly Color CrownGold = new Color(1f, 0.76f, 0.35f);
    private static readonly Color ShellInk = new Color(0.027f, 0.043f, 0.070f, 0.98f);
    private static readonly Color ShellCard = new Color(0.069f, 0.100f, 0.155f);
    private static readonly Color ShellAccent = new Color(0.79f, 0.90f, 1f);
    private static readonly LevelInfo Coast = new LevelInfo(LevelId.LanternCoast, "Lantern Coast", "MONTAGEM AHORA (SLOWED)",
        "NUEKI & QMIIR", "Hard", new Color(0.32f, 0.82f, 0.87f));
    private static readonly LevelInfo Forge = new LevelInfo(LevelId.Sunforge, "Sunforge", "FUNK MANDALA (SUPER SLOWED)",
        "Dj Samir, Zericxxn & Nulteex", "Hard", new Color(1f, 0.66f, 0.36f));
    private static readonly LevelInfo Aurora = new LevelInfo(LevelId.AuroraObservatory, "Aurora Observatory", "RAYELO (SLOWED)",
        "Irokz, TESOROX & DJ Zarek", "Normal", new Color(0.73f, 0.57f, 1f));
    private static readonly LevelInfo Metro = new LevelInfo(LevelId.RedlineMetro, "Redline Metro", "MONTAGEM ZORA (SLOWED)",
        "WUYS & KIT", "Gold", new Color(1f, .79f, .34f));

    private static LevelId requestedLevel;
    private static bool openLevelAfterLoad;
    private LevelId activeLevel;
    private MenuPage menuPage;
    private bool switchingLevel;
    private bool timingGradesEnabled;
    private bool creatorAutoEnabled;
    private bool fullScreenPreference;
    private float masterVolume;
    private GUIStyle shellTitle;
    private GUIStyle shellHero;
    private GUIStyle shellCaption;
    private GUIStyle shellAction;
    private Texture2D crownMark;
    private Texture2D coastArtwork;
    private Texture2D forgeArtwork;
    private Texture2D auroraArtwork;
    private Texture2D metroArtwork;
    private Vector2 levelScroll;

    private bool IsSunforge => activeLevel == LevelId.Sunforge;
    private bool IsAurora => activeLevel == LevelId.AuroraObservatory;
    private bool IsMetro => activeLevel == LevelId.RedlineMetro;
    private bool IsLanternCoast => activeLevel == LevelId.LanternCoast;
    private LevelInfo CurrentLevel => activeLevel switch
    {
        LevelId.RedlineMetro => Metro,
        LevelId.AuroraObservatory => Aurora,
        LevelId.Sunforge => Forge,
        _ => Coast
    };
    private string LevelName => CurrentLevel.Name;
    private string LevelSong => CurrentLevel.Song;
    private string LevelArtists => CurrentLevel.Artists;
    private string LevelDifficulty => CurrentLevel.Difficulty;

    private readonly struct LevelInfo
    {
        public readonly LevelId Id;
        public readonly string Name;
        public readonly string Song;
        public readonly string Artists;
        public readonly string Difficulty;
        public readonly Color Accent;

        public LevelInfo(LevelId id, string name, string song, string artists, string difficulty, Color accent)
        {
            Id = id;
            Name = name;
            Song = song;
            Artists = artists;
            Difficulty = difficulty;
            Accent = accent;
        }
    }

    private void InitializeGameMenu()
    {
        activeLevel = requestedLevel;
        menuPage = openLevelAfterLoad ? MenuPage.Level : MenuPage.Home;
        openLevelAfterLoad = false;
        masterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumePref, 1f));
        timingGradesEnabled = PlayerPrefs.GetInt(TimingPref, 1) != 0;
        fullScreenPreference = PlayerPrefs.GetInt(WindowPref, Screen.fullScreen ? 1 : 0) != 0;
        creatorAutoEnabled = !Application.isMobilePlatform &&
            System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-creator-auto") >= 0;
        AudioListener.volume = masterVolume;
        if (!Application.isMobilePlatform && Screen.fullScreen != fullScreenPreference)
            Screen.fullScreen = fullScreenPreference;
    }

    private static string LevelBestKey(LevelId id) => id switch
    {
        LevelId.Sunforge => "TurnToTheBeat.Sunforge.Furnace.Best",
        LevelId.AuroraObservatory => "TurnToTheBeat.AuroraObservatory.Best",
        LevelId.RedlineMetro => "TurnToTheBeat.RedlineMetro.Best",
        _ => BestProgressKey
    };

    private static float ReadLevelBest(LevelId id) => Mathf.Clamp01(PlayerPrefs.GetFloat(LevelBestKey(id)));

    private void OpenLevel(LevelId level)
    {
        if (level == activeLevel)
        {
            menuPage = MenuPage.Level;
            return;
        }
        if (switchingLevel)
            return;
        switchingLevel = true;
        requestedLevel = level;
        openLevelAfterLoad = true;
        SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);
    }

    private void BackFromMenu()
    {
        if (menuPage == MenuPage.Settings)
            PlayerPrefs.Save();
        menuPage = menuPage == MenuPage.Level ? MenuPage.Levels : MenuPage.Home;
    }

    private void ReturnToLevelSelect()
    {
        ReturnToMenu();
        menuPage = MenuPage.Levels;
    }

    private void DrawGameMenu(float width, float height)
    {
        if (shellTitle == null)
        {
            shellTitle = LabelStyle(mobileLayout ? 42 : 52, TextColor, true);
            shellHero = LabelStyle(mobileLayout ? 63 : 98, TextColor, true);
            shellCaption = LabelStyle(mobileLayout ? 15 : 17, MutedTextColor, false);
            shellAction = LabelStyle(19, TextColor, true);
            shellAction.alignment = TextAnchor.MiddleLeft;
            shellAction.padding.left = 18;
        }
        Fill(new Rect(0, 0, width, height), ShellInk);
        float margin = mobileLayout ? 22f : 70f;
        float contentWidth = width - 2f * margin;
        Fill(new Rect(margin, 35f, Mathf.Min(contentWidth, 920f), 1f), new Color(0.22f, 0.33f, 0.44f));
        switch (menuPage)
        {
            case MenuPage.Home:
                DrawHomeMenu(width, height, margin);
                break;
            case MenuPage.Levels:
                DrawLevelCatalog(margin, contentWidth, height);
                break;
            case MenuPage.Settings:
                DrawSettingsMenu(margin, contentWidth);
                break;
        }
    }

    private void DrawHomeMenu(float width, float height, float margin)
    {
        float titleY = mobileLayout ? 72f : Mathf.Max(63f, height * .14f);
        float titleWidth = mobileLayout ? width - margin * 2 : 680f;
        float line = mobileLayout ? 66f : 100f;
        if (!mobileLayout)
        {
            var art = new Rect(width * .54f, height * .18f, width * .39f, height * .57f);
            DrawVenueArtwork(art, Metro, .96f);
            Fill(new Rect(art.x, art.y, art.width, 3f), Metro.Accent);
            Fill(new Rect(art.x, art.yMax - 44f, art.width, 44f), ShellInk);
            GUI.Label(new Rect(art.x + 15f, art.yMax - 37f, art.width - 30f, 29f), Metro.Name, hudText);
        }
        GUI.Label(new Rect(margin, titleY, titleWidth, line + 9f), "TURN TO", shellHero);
        Color old = GUI.color;
        GUI.color = ShellAccent;
        GUI.Label(new Rect(margin, titleY + line - 4f, titleWidth, line + 9f), "THE BEAT", shellHero);
        GUI.color = old;
        GUI.Label(new Rect(margin + 4f, titleY + line * 2f + 9f, titleWidth, 27f), "Tap to turn with the music.", shellCaption);

        float buttonY = titleY + line * 2f + 61f;
        float buttons = mobileLayout ? titleWidth : 315f;
        if (ShellButton(new Rect(margin, buttonY, buttons, 61f), "Play", true))
            menuPage = MenuPage.Levels;
        if (ShellButton(new Rect(margin, buttonY + 70f, buttons, 53f), "Settings", false))
            menuPage = MenuPage.Settings;
        if (ShellButton(new Rect(margin, buttonY + 131f, buttons, 53f), "Exit", false))
            Application.Quit();
    }

    private void DrawLevelCatalog(float margin, float width, float height)
    {
        float cards = Mathf.Min(width, 746f);
        if (ShellButton(new Rect(margin, 54f, 108f, 38f), "‹ Home", false))
            BackFromMenu();
        GUI.Label(new Rect(margin, 101f, cards, 71f), "Levels", shellTitle);
        int crowns = (ReadLevelBest(Coast.Id) >= 1f ? 1 : 0) + (ReadLevelBest(Forge.Id) >= 1f ? 1 : 0)
            + (ReadLevelBest(Aurora.Id) >= 1f ? 1 : 0) + (ReadLevelBest(Metro.Id) >= 1f ? 1 : 0);
        DrawCrown(new Rect(margin + cards - 82f, 129f, 20f, 15f), CrownGold);
        GUI.Label(new Rect(margin + cards - 54f, 117f, 60f, 38f), $"{crowns} / 4", hudText);
        float listHeight = Mathf.Max(100f, height - 199f);
        const float catalogHeight = 544f;
        float cardWidth = cards - (listHeight < catalogHeight ? 18f : 0f);
        levelScroll = GUI.BeginScrollView(new Rect(margin, 183f, cards, listHeight), levelScroll,
            new Rect(0f, 0f, cardWidth, catalogHeight));
        DrawLevelCard(new Rect(0f, 0f, cardWidth, 116f), Metro);
        DrawLevelCard(new Rect(0f, 126f, cardWidth, 116f), Aurora);
        DrawLevelCard(new Rect(0f, 252f, cardWidth, 116f), Forge);
        DrawLevelCard(new Rect(0f, 378f, cardWidth, 116f), Coast);
        Fill(new Rect(0f, 511f, cardWidth, 1f), new Color(0.19f, 0.27f, 0.36f));
        GUI.Label(new Rect(0f, 513f, cardWidth, 32f), "More levels coming soon", shellCaption);
        GUI.EndScrollView();
        if (!mobileLayout && width > 960f)
            DrawRouteMark(new Rect(margin + cards + 56f, 194f, width - cards - 74f, 266f), Metro.Accent, .56f);
    }

    private void DrawLevelCard(Rect card, LevelInfo level)
    {
        float best = ReadLevelBest(level.Id);
        bool hot = card.Contains(Event.current.mousePosition);
        Fill(card, hot ? new Color(0.102f, 0.154f, 0.223f) : ShellCard);
        Fill(new Rect(card.x, card.y, 4f, card.height), level.Accent);
        if (!mobileLayout)
            DrawVenueArtwork(new Rect(card.xMax - 248f, card.y + 10f, 156f, 91f), level, .88f);
        float x = card.x + 17f;
        GUI.Label(new Rect(x, card.y + 9f, card.width - 94f, 29f), level.Name, shellAction);
        Color prior = GUI.color;
        GUI.color = level.Difficulty == "Hard" ? new Color(1f, 0.58f, 0.50f) : CrownGold;
        GUI.Label(new Rect(x + 18f, card.y + 49f, 95f, 23f), level.Difficulty, hudText);
        GUI.color = prior;
        GUI.Label(new Rect(x + 110f, card.y + 49f, 138f, 23f), $"Best {FormatProgress(best)}", hudText);
        Fill(new Rect(card.x + 34f, card.yMax - 12f, card.width - 70f, 3f), new Color(0.21f, 0.30f, 0.40f));
        Fill(new Rect(card.x + 34f, card.yMax - 12f, (card.width - 70f) * best, 3f), level.Accent);
        DrawCrown(new Rect(card.xMax - 62f, card.y + 28f, 29f, 21f), best >= 1f ? CrownGold : new Color(0.34f, 0.42f, 0.53f));
        GUI.Label(new Rect(card.xMax - 51f, card.y + 70f, 40f, 30f), "›", shellAction);
        if (GUI.Button(card, GUIContent.none, GUIStyle.none))
            OpenLevel(level.Id);
    }

    private void DrawVenueArtwork(Rect area, LevelInfo level, float brightness)
    {
        Texture2D art = VenueArtwork(level.Id);
        if (art == null)
        {
            DrawRouteMark(area, level.Accent, brightness);
            return;
        }
        Color prior = GUI.color;
        GUI.color = new Color(brightness, brightness, brightness);
        GUI.DrawTexture(area, art, ScaleMode.ScaleAndCrop, false);
        GUI.color = prior;
    }

    private Texture2D VenueArtwork(LevelId level) => level switch
    {
        LevelId.Sunforge => forgeArtwork ??= LoadVenueArtwork("SunforgeCard"),
        LevelId.AuroraObservatory => auroraArtwork ??= LoadVenueArtwork("AuroraCard"),
        LevelId.RedlineMetro => metroArtwork ??= LoadVenueArtwork("MetroCard"),
        _ => coastArtwork ??= LoadVenueArtwork("LanternCoastCard")
    };

    private static Texture2D LoadVenueArtwork(string name)
    {
        Texture2D art = Resources.Load<Texture2D>(name);
        if (art != null)
            return art;
        string path = Path.Combine(Application.streamingAssetsPath, name + ".png");
        if (!File.Exists(path))
            return null;
        art = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave };
        if (art.LoadImage(File.ReadAllBytes(path), true))
            return art;
        Destroy(art);
        return null;
    }

    private void DrawSettingsMenu(float margin, float width)
    {
        float panelWidth = Mathf.Min(width, 620f);
        if (ShellButton(new Rect(margin, 54f, 108f, 38f), "‹ Home", false))
            BackFromMenu();
        GUI.Label(new Rect(margin, 101f, panelWidth, 71f), "Settings", shellTitle);
        var sound = new Rect(margin, 191f, panelWidth, 111f);
        Fill(sound, ShellCard);
        GUI.Label(new Rect(sound.x + 18f, sound.y + 12f, 220f, 34f), "Master volume", shellCaption);
        GUI.Label(new Rect(sound.xMax - 72f, sound.y + 12f, 63f, 34f), $"{Mathf.RoundToInt(masterVolume * 100f)}%", hudText);
        float changed = GUI.HorizontalSlider(new Rect(sound.x + 21f, sound.y + 65f, sound.width - 42f, 29f), masterVolume, 0f, 1f);
        if (!Mathf.Approximately(changed, masterVolume))
        {
            masterVolume = changed;
            AudioListener.volume = masterVolume;
            PlayerPrefs.SetFloat(VolumePref, masterVolume);
        }
        if (ShellButton(new Rect(margin, 318f, panelWidth, 61f), $"Timing grades   {(timingGradesEnabled ? "On" : "Off")}", false))
        {
            timingGradesEnabled = !timingGradesEnabled;
            PlayerPrefs.SetInt(TimingPref, timingGradesEnabled ? 1 : 0);
        }
        if (!mobileLayout && ShellButton(new Rect(margin, 391f, panelWidth, 61f), $"Display   {(fullScreenPreference ? "Fullscreen" : "Windowed")}", false))
        {
            fullScreenPreference = !fullScreenPreference;
            Screen.fullScreen = fullScreenPreference;
            PlayerPrefs.SetInt(WindowPref, fullScreenPreference ? 1 : 0);
        }
    }

    private bool ShellButton(Rect rect, string text, bool accent)
    {
        bool hot = rect.Contains(Event.current.mousePosition);
        Fill(rect, accent ? (hot ? new Color(.24f, .49f, .66f) : new Color(.16f, .35f, .52f))
            : (hot ? new Color(.12f, .19f, .28f) : ShellCard));
        Fill(new Rect(rect.x, rect.y, 3f, rect.height), accent ? Coast.Accent : new Color(.21f, .32f, .43f));
        return GUI.Button(rect, text, shellAction);
    }

    private static void DrawRouteMark(Rect area, Color color, float strength)
    {
        float thickness = Mathf.Clamp(area.width * .056f, 3f, 19f);
        Vector2 a = new Vector2(area.x + area.width * .05f, area.y + area.height * .87f);
        Vector2 b = new Vector2(area.x + area.width * .30f, area.y + area.height * .62f);
        Vector2 c = new Vector2(area.x + area.width * .41f, area.y + area.height * .76f);
        Vector2 d = new Vector2(area.x + area.width * .62f, area.y + area.height * .42f);
        Vector2 e = new Vector2(area.x + area.width * .70f, area.y + area.height * .51f);
        Vector2 f = new Vector2(area.x + area.width * .95f, area.y + area.height * .12f);
        Color body = Color.Lerp(ShellInk, color, .47f * strength);
        GuiLine(a, b, thickness, body);
        GuiLine(b, c, thickness, body);
        GuiLine(c, d, thickness, body);
        GuiLine(d, e, thickness, body);
        GuiLine(e, f, thickness, color);
        Fill(new Rect(f.x - thickness * .62f, f.y - thickness * .62f, thickness * 1.24f, thickness * 1.24f), TextColor);
    }

    private static void GuiLine(Vector2 start, Vector2 end, float thickness, Color color)
    {
        Matrix4x4 original = GUI.matrix;
        Vector2 delta = end - start;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
        Fill(new Rect(start.x - thickness * .45f, start.y - thickness * .5f, delta.magnitude + thickness * .9f, thickness), color);
        GUI.matrix = original;
    }

    private void DrawCrown(Rect rect, Color color)
    {
        if (crownMark == null)
        {
            const int size = 32;
            crownMark = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "Completion crown", filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            for (int y = 4; y < 27; y++)
            for (int x = 2; x < 30; x++)
            {
                float p = x / 31f;
                float peak = Mathf.Max(1f - Mathf.Abs(p - .5f) * 5.5f,
                    Mathf.Max(0.89f - Mathf.Abs(p - .08f) * 4.5f, 0.89f - Mathf.Abs(p - .92f) * 4.5f));
                if ((y <= 7 && x >= 5 && x <= 26) || (y >= 10 && y < 13 + peak * 15 && x >= 5 - (y - 10) / 6 && x <= 26 + (y - 10) / 6))
                    pixels[y * size + x] = Color.white;
            }
            crownMark.SetPixels32(pixels);
            crownMark.Apply(false, true);
        }
        Color prior = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, crownMark);
        GUI.color = prior;
    }
}
