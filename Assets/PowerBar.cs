using UnityEngine;
using UnityEngine.UI;

// Laukaisun voimapalkki ruudun alareunassa.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class PowerBar : MonoBehaviour
{
    private RectTransform fillRect;
    private Image fillImage;

    void Awake()
    {
        GameObject canvasObject = new GameObject("PowerBar Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Game Over -ruutu jää palkin päälle

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        Image background = CreateImage("Background", canvasObject.transform);
        background.color = new Color(0.07f, 0.1f, 0.13f);
        RectTransform backgroundRect = background.rectTransform;
        backgroundRect.anchorMin = new Vector2(0.5f, 0f);
        backgroundRect.anchorMax = new Vector2(0.5f, 0f);
        backgroundRect.pivot = new Vector2(0.5f, 0f);
        backgroundRect.anchoredPosition = new Vector2(0f, 30f);
        backgroundRect.sizeDelta = new Vector2(600f, 36f);

        // Vaalea ura, jonka ympärille jää tumma reuna
        Image groove = CreateImage("Groove", backgroundRect);
        groove.color = new Color(0.98f, 0.95f, 0.86f);
        RectTransform grooveRect = groove.rectTransform;
        grooveRect.anchorMin = Vector2.zero;
        grooveRect.anchorMax = Vector2.one;
        grooveRect.offsetMin = new Vector2(5f, 5f);
        grooveRect.offsetMax = new Vector2(-5f, -5f);

        fillImage = CreateImage("Fill", grooveRect);
        fillRect = fillImage.rectTransform;
        fillRect.anchorMin = Vector2.zero;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;

        SetPower(0f);
    }

    // power: 0 = tyhjä, 1 = täysi
    public void SetPower(float power)
    {
        power = Mathf.Clamp01(power);
        fillRect.anchorMax = new Vector2(power, 1f);

        // Vihreä -> keltainen -> punainen
        Color green = new Color(0.35f, 0.75f, 0.3f);
        Color yellow = new Color(1f, 0.85f, 0.1f);
        Color red = new Color(1f, 0f, 0.25f);
        fillImage.color = power < 0.5f
            ? Color.Lerp(green, yellow, power * 2f)
            : Color.Lerp(yellow, red, power * 2f - 1f);
    }

    private static Image CreateImage(string objectName, Transform parent)
    {
        GameObject imageObject = new GameObject(objectName);
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        return image;
    }
}
