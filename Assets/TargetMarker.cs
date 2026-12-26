using UnityEngine;
using UnityEngine.UI;

// Ruudun oikean reunan nuoli, kun maali on näkymän ulkopuolella: suunta ja etäisyys.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class TargetMarker : MonoBehaviour
{
    private static bool hasLooked = false; // Ohje katoaa, kun pelaaja on kerran katsellut kenttää

    private BallScript ball;
    private Transform target;
    private CameraRig rig;
    private RectTransform marker;
    private Text distanceText;
    private Text hintText;

    public void Setup(BallScript ballScript, Transform targetTransform, CameraRig cameraRig, Font font)
    {
        ball = ballScript;
        target = targetTransform;
        rig = cameraRig;

        GameObject canvasObject = new GameObject("Target Marker Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Valikot jäävät tämän päälle

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        marker = new GameObject("Marker", typeof(RectTransform)).GetComponent<RectTransform>();
        marker.SetParent(canvasObject.transform, false);
        marker.anchorMin = new Vector2(1f, 0.5f);
        marker.anchorMax = new Vector2(1f, 0.5f);

        GameObject arrowObject = new GameObject("Arrow", typeof(RectTransform));
        arrowObject.transform.SetParent(marker, false);
        Image arrow = arrowObject.AddComponent<Image>();
        arrow.sprite = AimArrow.CreateArrowSprite();
        arrow.raycastTarget = false;
        arrow.rectTransform.sizeDelta = new Vector2(150f, 47f);

        distanceText = CreateText(font, 44, 52f);
        hintText = CreateText(font, 30, -46f);
        hintText.text = Application.isMobilePlatform ? "DRAG TO LOOK" : "DRAG OR ARROWS: LOOK";
        marker.gameObject.SetActive(false);
    }

    public static void MarkLooked()
    {
        hasLooked = true;
    }

    void LateUpdate()
    {
        bool visible = !rig.TargetVisible && ball.logic.ballAlive;
        marker.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }

        // Nuoli on maalin korkeudella, mutta ei nappien päällä
        float y = Mathf.Clamp(target.position.y * 18f, -260f, 200f);
        marker.anchoredPosition = new Vector2(-190f, y);
        distanceText.text = Mathf.RoundToInt(target.position.x - ball.transform.position.x) + " m";
        hintText.enabled = !hasLooked && ball.IsReady;
    }

    private Text CreateText(Font font, int size, float y)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(marker, false);
        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        text.rectTransform.anchoredPosition = new Vector2(0f, y);

        Shadow shadow = textObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.07f, 0.1f, 0.13f, 0.9f);
        shadow.effectDistance = new Vector2(3f, -3f);
        return text;
    }
}
