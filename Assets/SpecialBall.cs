using UnityEngine;
using UnityEngine.UI;

// Erikoispallot: valitsee ansaitulle pallolle tyypin ja vaihtaa pallon kuvan.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class SpecialBall : MonoBehaviour
{
    public enum BallType
    {
        Normal,
        Heavy, // Tuuli ei vaikuta
        Fire   // Rikkoo seinän
    }

    private static readonly Color HeavyColor = new Color(0.8f, 0.87f, 0.92f);
    private static readonly Color FireColor = new Color(1f, 0.6f, 0.1f);

    private SpriteRenderer ballRenderer;
    private Sprite normalSprite;
    private Sprite heavySprite;
    private Sprite fireSprite;
    private Text label;

    public BallType Type { get; private set; }

    // Vanan väri kullekin pallolle
    public Color TrailColor
    {
        get
        {
            switch (Type)
            {
                case BallType.Heavy: return HeavyColor;
                case BallType.Fire: return FireColor;
                default: return Color.white;
            }
        }
    }

    public void Setup(Font font)
    {
        ballRenderer = GetComponent<SpriteRenderer>();
        normalSprite = ballRenderer.sprite;
        heavySprite = LoadBall("BallHeavy");
        fireSprite = LoadBall("BallFire");
        CreateLabel(font);
        SetType(BallType.Normal);
    }

    // Valitsee pallon seuraavaan laukaukseen. Palauttaa true, jos se on erikoispallo.
    // Ansaittu pallo jää odottamaan, jos siitä ei olisi nyt hyötyä.
    public bool Prepare(bool earned, bool wallUp, int windLevel)
    {
        if (earned && wallUp)
        {
            SetType(BallType.Fire);
        }
        else if (earned && windLevel != 0)
        {
            SetType(BallType.Heavy);
        }
        else
        {
            SetType(BallType.Normal);
        }

        return Type != BallType.Normal;
    }

    private void SetType(BallType type)
    {
        Type = type;

        switch (type)
        {
            case BallType.Heavy:
                ballRenderer.sprite = heavySprite;
                label.text = "HEAVY BALL: IGNORES WIND";
                break;
            case BallType.Fire:
                ballRenderer.sprite = fireSprite;
                label.text = "FIRE BALL: BREAKS THE WALL";
                break;
            default:
                ballRenderer.sprite = normalSprite;
                label.text = "";
                break;
        }

        label.color = TrailColor;
    }

    // Skaalaa kuvan samankokoiseksi kuin tavallinen pallo
    private Sprite LoadBall(string artName)
    {
        Texture2D texture = SceneArt.LoadTexture(artName);
        return texture == null
            ? normalSprite
            : SceneArt.MakeSprite(texture, texture.width / normalSprite.bounds.size.x);
    }

    private void CreateLabel(Font font)
    {
        GameObject canvasObject = new GameObject("Special Ball Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Valikot jäävät tämän päälle

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        GameObject labelObject = new GameObject("Special Ball Text", typeof(RectTransform));
        labelObject.transform.SetParent(canvasObject.transform, false);
        label = labelObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = 40;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;

        // Tuulen alapuolella ruudun yläreunassa
        RectTransform rect = label.rectTransform;
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -230f);

        Shadow shadow = labelObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.07f, 0.1f, 0.13f, 0.9f);
        shadow.effectDistance = new Vector2(3f, -3f);
    }
}
