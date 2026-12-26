using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Aloitusvalikko, tauko ja Game Over -ruudun loppupisteet.
// LogicScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class GameMenu : MonoBehaviour
{
    private const string GameTitle = "BALL GAME";

    // Aloitetaanko peli suoraan ilman aloitusvalikkoa (Play Again)
    public static bool StartImmediately = false;

    private static readonly Color Yellow = new Color(1f, 0.85f, 0.1f);

    private LogicScript logic;
    private Font font;
    private GameObject pauseButton;
    private GameObject startPanel;
    private GameObject pausePanel;
    private GameObject resultPanel;
    private Text resultScoreText;
    private Text resultBestText;
    private readonly List<Slider> musicSliders = new List<Slider>();
    private readonly List<Slider> soundSliders = new List<Slider>();

    // Onko aloitusvalikko tai tauko näkyvissä
    public bool IsOpen
    {
        get { return startPanel.activeSelf || pausePanel.activeSelf; }
    }

    // Nollataan aina, kun Play-tila alkaa
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        StartImmediately = false;
    }

    public void Setup(LogicScript logicScript, Font menuFont, int bestScore)
    {
        logic = logicScript;
        font = menuFont;

        Transform canvas = CreateCanvas();
        CreatePauseButton(canvas); // Ensimmäisenä, jotta valikot peittävät sen
        CreateStartPanel(canvas, bestScore);
        CreatePausePanel(canvas);
        CreateResultPanel(canvas);

        startPanel.SetActive(!StartImmediately);
        pausePanel.SetActive(false);
        resultPanel.SetActive(false);
        StartImmediately = false;
        UpdateTime();
        MusicPlayer.Play();
    }

    void Update()
    {
        pauseButton.SetActive(!IsOpen && logic.ballAlive);
        bool enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);

        if (startPanel.activeSelf)
        {
            if (enter)
            {
                StartGame();
            }
        }
        else if (!logic.ballAlive)
        {
            if (enter)
            {
                logic.restartGame();
            }
        }
        else if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P) || (enter && pausePanel.activeSelf))
        {
            SetPaused(!pausePanel.activeSelf);
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // Selaimessa peli menee tauolle, kun pelaaja siirtyy toiseen välilehteen tai ikkunaan
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus && logic != null && logic.ballAlive && !IsOpen)
        {
            SetPaused(true);
        }
    }
#endif

    void OnDestroy()
    {
        // Aika ei saa jäädä pysähdyksiin, kun scene vaihtuu
        Time.timeScale = 1f;
    }

    // Näyttää loppupisteet Game Over -ruudun napin alapuolella
    public void ShowResult(int score, int bestScore, bool newBest)
    {
        resultScoreText.text = "SCORE " + score;
        resultBestText.text = newBest ? "NEW BEST!" : "BEST " + bestScore;
        resultBestText.color = newBest ? Yellow : Color.white;
        resultPanel.SetActive(true);
        CreateGameOverDim();
    }

    // Tummentaa maiseman Game Over -tekstien takana
    private void CreateGameOverDim()
    {
        GameObject dimObject = new GameObject("Game Over Dim");
        Canvas canvas = dimObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -2; // Kaikkien tekstien ja nappien alla
        CreatePanel("Dim", dimObject.transform, 0.6f);
    }

    private void StartGame()
    {
        startPanel.SetActive(false);
        UpdateTime();
    }

    private void SetPaused(bool paused)
    {
        pausePanel.SetActive(paused);
        UpdateTime();
    }

    private void OpenMainMenu()
    {
        StartImmediately = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Musiikin ja efektien säätimet allekkain, ylempi korkeudella y
    private void CreateVolumeSliders(Transform parent, float y)
    {
        Slider music = CreateSlider(parent, "MUSIC", y, GameSettings.MusicVolume);
        music.onValueChanged.AddListener(value =>
        {
            GameSettings.MusicVolume = value;
            MusicPlayer.UpdateVolume();
            SyncSliders(musicSliders, value);
        });
        musicSliders.Add(music);

        Slider sound = CreateSlider(parent, "SOUND", y - 65f, GameSettings.SoundVolume);
        sound.onValueChanged.AddListener(value =>
        {
            GameSettings.SoundVolume = value;
            SyncSliders(soundSliders, value);
        });
        soundSliders.Add(sound);
    }

    // Aloitusvalikon ja tauon säätimet näyttävät aina saman arvon
    private static void SyncSliders(List<Slider> sliders, float value)
    {
        foreach (Slider slider in sliders)
        {
            slider.SetValueWithoutNotify(value);
        }
    }

    private Slider CreateSlider(Transform parent, string label, float y, float value)
    {
        Text text = CreateText(parent, label, 40, Color.white, y);
        text.rectTransform.anchoredPosition = new Vector2(-190f, y);

        GameObject sliderObject = new GameObject(label + " Slider", typeof(RectTransform));
        sliderObject.transform.SetParent(parent, false);
        RectTransform sliderRect = sliderObject.GetComponent<RectTransform>();
        sliderRect.sizeDelta = new Vector2(360f, 60f);
        sliderRect.anchoredPosition = new Vector2(110f, y);

        // Näkymätön tausta, jotta säädin reagoi koko korkeudeltaan
        sliderObject.AddComponent<Image>().color = Color.clear;

        RectTransform track = CreateBar(sliderRect, "Track", new Color(1f, 1f, 1f, 0.3f));
        track.anchorMin = new Vector2(0f, 0.35f);
        track.anchorMax = new Vector2(1f, 0.65f);

        RectTransform fill = CreateBar(track, "Fill", Yellow);
        RectTransform handle = CreateBar(sliderRect, "Handle", Color.white);
        handle.sizeDelta = new Vector2(22f, 0f);

        Slider slider = sliderObject.AddComponent<Slider>();
        slider.targetGraphic = handle.GetComponent<Image>();
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.minValue = 0f;
        slider.maxValue = 1f;
        slider.SetValueWithoutNotify(value);

        Navigation navigation = slider.navigation;
        navigation.mode = Navigation.Mode.None;
        slider.navigation = navigation;
        return slider;
    }

    private static RectTransform CreateBar(Transform parent, string objectName, Color color)
    {
        GameObject bar = new GameObject(objectName, typeof(RectTransform));
        bar.transform.SetParent(parent, false);
        bar.AddComponent<Image>().color = color;
        RectTransform rect = bar.GetComponent<RectTransform>();
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        return rect;
    }

    // Pysäyttää pelin ajan, kun valikko on auki
    private void UpdateTime()
    {
        Time.timeScale = IsOpen ? 0f : 1f;
    }

    private Transform CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Menu Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // Pistelaskurin ja muun päällä

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvasObject.transform;
    }

    // Taukonappi sydämien alla; kosketusnäytöllä ei ole Esc-näppäintä
    private void CreatePauseButton(Transform canvas)
    {
        pauseButton = new GameObject("Pause Button", typeof(RectTransform));
        pauseButton.transform.SetParent(canvas, false);

        Image image = pauseButton.AddComponent<Image>();
        image.color = new Color(0.07f, 0.1f, 0.13f, 0.75f);
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.one;
        rect.anchorMax = Vector2.one;
        rect.pivot = Vector2.one;
        rect.sizeDelta = new Vector2(100f, 100f);
        rect.anchoredPosition = new Vector2(-60f, -145f);

        // Kaksi pystypalkkia
        foreach (float x in new float[] { -16f, 16f })
        {
            RectTransform bar = CreateBar(rect, "Bar", Color.white);
            bar.GetComponent<Image>().raycastTarget = false;
            bar.anchorMin = new Vector2(0.5f, 0.5f);
            bar.anchorMax = new Vector2(0.5f, 0.5f);
            bar.sizeDelta = new Vector2(16f, 50f);
            bar.anchoredPosition = new Vector2(x, 0f);
        }

        Button button = pauseButton.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => SetPaused(true));
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        // Napin painaminen ei käynnistä tähtäystä
        GameInput.IgnoreArea(rect);
    }

    private void CreateStartPanel(Transform canvas, int bestScore)
    {
        startPanel = CreatePanel("Start Menu", canvas, 0.8f);
        Transform panel = startPanel.transform;

        CreateText(panel, GameTitle, 150, Yellow, 390f);
        CreateText(panel, bestScore > 0 ? "BEST " + bestScore : "", 60, Color.white, 270f);
        CreateButton(panel, "PLAY", 150f, StartGame);

        // Selaimessa peli suljetaan sulkemalla välilehti
        if (Application.platform != RuntimePlatform.WebGLPlayer)
        {
            CreateButton(panel, "QUIT", 40f, QuitGame);
        }

        CreateVolumeSliders(panel, -75f);

        // Ohjeet laitteen mukaan
        bool mobile = Application.isMobilePlatform;
        CreateText(panel, (mobile ? "TAP" : "SPACE OR CLICK") + ": START AIMING", 32, Color.white, -225f);
        CreateText(panel, (mobile ? "TAP AGAIN" : "AGAIN") + ": LOCK AIM, HOLD FOR POWER", 32, Color.white, -270f);
        CreateText(panel, mobile ? "RELEASE: SHOOT" : "RELEASE: SHOOT     ESC OR P: PAUSE", 32, Color.white, -315f);
        CreateText(panel, mobile ? "IN FLIGHT: TAP BOOST, PARACHUTE OR SHIELD" : "IN FLIGHT: W = BOOST     S = PARACHUTE     E = SHIELD", 32, Color.white, -360f);
        CreateText(panel, BallCombo() + " HITS IN A ROW: BOOST, PARACHUTE OR SHIELD", 30, Yellow, -410f);
        CreateText(panel, logic.hitsForSpecialBall + " HITS IN A ROW: SPECIAL BALL", 30, Yellow, -452f);
        CreateText(panel, logic.centersForExtraLife + " CENTER HITS IN A ROW: EXTRA LIFE", 30, Yellow, -494f);
    }

    private static int BallCombo()
    {
        BallScript ball = FindFirstObjectByType<BallScript>();
        return ball != null ? ball.comboForPowerUp : 0;
    }

    private void CreatePausePanel(Transform canvas)
    {
        pausePanel = CreatePanel("Pause Menu", canvas, 0.7f);
        Transform panel = pausePanel.transform;

        CreateText(panel, "PAUSED", 120, Yellow, 330f);
        CreateButton(panel, "CONTINUE", 170f, () => SetPaused(false));
        CreateButton(panel, "RESTART", 60f, logic.restartGame);
        CreateButton(panel, "MAIN MENU", -50f, OpenMainMenu);
        CreateVolumeSliders(panel, -180f);
    }

    private void CreateResultPanel(Transform canvas)
    {
        resultPanel = CreatePanel("Result", canvas, 0f);
        Transform panel = resultPanel.transform;

        resultScoreText = CreateText(panel, "", 80, Color.white, -210f);
        resultBestText = CreateText(panel, "", 60, Color.white, -300f);
    }

    // Koko ruudun kokoinen paneeli; darkness 0 = ei taustaa, 1 = musta
    private static GameObject CreatePanel(string objectName, Transform canvas, float darkness)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform));
        panel.transform.SetParent(canvas, false);

        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        if (darkness > 0f)
        {
            panel.AddComponent<Image>().color = new Color(0f, 0f, 0f, darkness);
        }

        return panel;
    }

    private Text CreateText(Transform parent, string content, int size, Color color, float y)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);

        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.text = content;
        text.fontSize = size;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = new Vector2(0f, y);
        return text;
    }

    private void CreateButton(Transform parent, string label, float y, UnityAction action)
    {
        GameObject buttonObject = new GameObject(label + " Button", typeof(RectTransform));
        buttonObject.transform.SetParent(parent, false);

        Image image = buttonObject.AddComponent<Image>();
        image.color = Color.white;
        image.rectTransform.sizeDelta = new Vector2(420f, 95f);
        image.rectTransform.anchoredPosition = new Vector2(0f, y);

        Button button = buttonObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(action);

        // Ei näppäimistövalintaa, jottei välilyönti paina nappia vahingossa
        Navigation navigation = button.navigation;
        navigation.mode = Navigation.Mode.None;
        button.navigation = navigation;

        // Nappi muuttuu keltaiseksi, kun hiiri on sen päällä
        ColorBlock colors = button.colors;
        colors.highlightedColor = Yellow;
        colors.pressedColor = new Color(0.8f, 0.65f, 0.05f);
        button.colors = colors;

        CreateText(buttonObject.transform, label, 50, new Color(0.15f, 0.15f, 0.15f), 0f);
    }
}
