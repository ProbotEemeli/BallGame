using UnityEngine;
using UnityEngine.UI;

// Tuuli: arpoo jokaiselle laukaukselle suunnan ja voimakkuuden ja näyttää ne ruudulla.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class Wind : MonoBehaviour
{
    private const int StreakCount = 10;     // Tuuliviivojen suurin määrä
    private const float StreakEdge = 60f;   // Viiva siirtyy tämän jälkeen toiselle reunalle

    private static readonly Color Ink = new Color(0.07f, 0.1f, 0.13f, 0.9f);

    private Text label;
    private RectTransform arrow;
    private SpriteRenderer[] streaks;
    private Transform streakLayer; // Kulkee kameran mukana
    private Transform view;
    private float[] streakSpeeds;
    private float visibleLevel = 0f; // Seuraa tuulta pehmeästi, jotta suunta ei hypähdä

    // Tuulen voimakkuus: miinus = vasemmalle, plus = oikealle, 0 = tyyni
    public int Level { get; private set; }

    // Pehmennetty voimakkuus viivoille ja pilville
    public float VisibleLevel
    {
        get { return visibleLevel; }
    }

    public void Setup(Font font)
    {
        CreateDisplay(font);
        CreateStreaks();
    }

    // Arpoo uuden tuulen väliltä -maxLevel...maxLevel
    public void Randomize(int maxLevel)
    {
        Level = Random.Range(-maxLevel, maxLevel + 1);

        label.text = Level == 0 ? "NO WIND" : "WIND " + Mathf.Abs(Level);
        arrow.gameObject.SetActive(Level != 0);

        // Nuoli kasvaa tuulen mukana ja kääntyy sen suuntaan
        float size = 0.6f + 0.05f * Mathf.Abs(Level);
        arrow.localScale = new Vector3(Level < 0 ? -size : size, size, 1f);
    }

    void Update()
    {
        visibleLevel = Mathf.MoveTowards(visibleLevel, Level, 12f * Time.unscaledDeltaTime);

        // Mitä kovempi tuuli, sitä enemmän ja nopeampia viivoja
        streakLayer.position = new Vector3(view.position.x, view.position.y, 0f);
        float strength = Mathf.Abs(visibleLevel);
        for (int i = 0; i < streaks.Length; i++)
        {
            Transform streak = streaks[i].transform;
            Vector3 position = streak.localPosition;
            position.x += visibleLevel * streakSpeeds[i] * Time.deltaTime;

            if (Mathf.Abs(position.x) > StreakEdge)
            {
                position.x = -Mathf.Sign(position.x) * StreakEdge;
                position.y = RandomStreakHeight();
            }

            streak.localPosition = position;
            streaks[i].color = new Color(1f, 1f, 1f, 0.45f * Mathf.Clamp01(strength - i));
        }
    }

    private static float RandomStreakHeight()
    {
        return Random.Range(-18f, 26f);
    }

    private void CreateDisplay(Font font)
    {
        GameObject canvasObject = new GameObject("Wind Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Valikot jäävät tämän päälle

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject labelObject = new GameObject("Wind Text", typeof(RectTransform));
        labelObject.transform.SetParent(canvasObject.transform, false);
        label = labelObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = 48;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        PlaceAtTop(label.rectTransform, -80f, new Vector2(400f, 60f));

        Shadow shadow = labelObject.AddComponent<Shadow>();
        shadow.effectColor = Ink;
        shadow.effectDistance = new Vector2(3f, -3f);

        GameObject arrowObject = new GameObject("Wind Arrow", typeof(RectTransform));
        arrowObject.transform.SetParent(canvasObject.transform, false);
        Image arrowImage = arrowObject.AddComponent<Image>();
        arrowImage.sprite = AimArrow.CreateArrowSprite();
        arrowImage.raycastTarget = false;
        arrow = arrowImage.rectTransform;
        PlaceAtTop(arrow, -150f, new Vector2(256f, 80f));
    }

    private static void PlaceAtTop(RectTransform rect, float y, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(0f, y);
    }

    private void CreateStreaks()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();
        Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);

        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();
        view = Camera.main.transform;
        streakLayer = new GameObject("Wind Streaks").transform;
        streaks = new SpriteRenderer[StreakCount];
        streakSpeeds = new float[StreakCount];

        for (int i = 0; i < StreakCount; i++)
        {
            GameObject streakObject = new GameObject("Streak");
            streakObject.transform.SetParent(streakLayer, false);
            streakObject.transform.localPosition =
                new Vector3(Random.Range(-StreakEdge, StreakEdge), RandomStreakHeight(), 0f);
            streakObject.transform.localScale = new Vector3(Random.Range(4f, 8f), 0.18f, 1f);

            SpriteRenderer streakRenderer = streakObject.AddComponent<SpriteRenderer>();
            streakRenderer.sprite = sprite;
            streakRenderer.color = Color.clear;
            streakRenderer.sortingOrder = -4; // Maiseman edessä, pallon ja maalin takana
            if (ballRenderer != null)
            {
                streakRenderer.sharedMaterial = ballRenderer.sharedMaterial;
                streakRenderer.sortingLayerID = ballRenderer.sortingLayerID;
            }

            streaks[i] = streakRenderer;
            streakSpeeds[i] = Random.Range(4f, 7f);
        }
    }
}
