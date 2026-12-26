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
    private GameObject startPanel;
    private GameObject pausePanel;
    private GameObject resultPanel;
    private Text resultScoreText;
    private Text resultBestText;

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
        CreateStartPanel(canvas, bestScore);
        CreatePausePanel(canvas);
        CreateResultPanel(canvas);

        startPanel.SetActive(!StartImmediately);
        pausePanel.SetActive(false);
        resultPanel.SetActive(false);
        StartImmediately = false;
        UpdateTime();
    }

    void Update()
    {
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
        else if (Input.GetKeyDown(KeyCode.Escape) || (enter && pausePanel.activeSelf))
        {
            SetPaused(!pausePanel.activeSelf);
        }
    }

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

    private void CreateStartPanel(Transform canvas, int bestScore)
    {
        startPanel = CreatePanel("Start Menu", canvas, 0.8f);
        Transform panel = startPanel.transform;

        CreateText(panel, GameTitle, 150, Yellow, 280f);
        CreateText(panel, bestScore > 0 ? "BEST " + bestScore : "", 60, Color.white, 140f);
        CreateButton(panel, "PLAY", 10f, StartGame);
        CreateButton(panel, "QUIT", -110f, QuitGame);
        CreateText(panel, "SPACE: START AIMING", 36, Color.white, -270f);
        CreateText(panel, "SPACE AGAIN: LOCK AIM, HOLD FOR POWER", 36, Color.white, -325f);
        CreateText(panel, "ESC: PAUSE", 36, Color.white, -380f);
    }

    private void CreatePausePanel(Transform canvas)
    {
        pausePanel = CreatePanel("Pause Menu", canvas, 0.7f);
        Transform panel = pausePanel.transform;

        CreateText(panel, "PAUSED", 120, Yellow, 230f);
        CreateButton(panel, "CONTINUE", 50f, () => SetPaused(false));
        CreateButton(panel, "RESTART", -70f, logic.restartGame);
        CreateButton(panel, "MAIN MENU", -190f, OpenMainMenu);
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
