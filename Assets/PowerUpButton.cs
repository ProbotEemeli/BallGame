using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Lisätoiminnon nappi oikeassa alakulmassa: kuva, määrä ja näppäin.
// Reagoi heti painettaessa, koska lennon aikana ajoitus on tärkeä.
public class PowerUpButton : MonoBehaviour, IPointerDownHandler
{
    private static readonly Color Ink = new Color(0.07f, 0.1f, 0.13f);
    private static readonly Color Cream = new Color(0.98f, 0.95f, 0.86f);

    private Action pressed;
    private CanvasGroup group;
    private Image background;
    private Text countText;

    // x: etäisyys ruudun oikeasta reunasta
    public static PowerUpButton Create(Transform canvas, Font font, string artName, string key,
        float x, Action pressed)
    {
        GameObject buttonObject = new GameObject(artName + " Button", typeof(RectTransform));
        buttonObject.transform.SetParent(canvas, false);

        Image frame = buttonObject.AddComponent<Image>();
        frame.color = Ink;
        RectTransform rect = frame.rectTransform;
        rect.anchorMin = new Vector2(1f, 0f);
        rect.anchorMax = new Vector2(1f, 0f);
        rect.pivot = new Vector2(1f, 0f);
        rect.sizeDelta = new Vector2(140f, 140f);
        rect.anchoredPosition = new Vector2(x, 30f);

        PowerUpButton button = buttonObject.AddComponent<PowerUpButton>();
        button.pressed = pressed;
        button.group = buttonObject.AddComponent<CanvasGroup>();
        button.background = CreateImage(rect, "Background", 6f);

        Texture2D texture = SceneArt.LoadTexture(artName);
        if (texture != null)
        {
            Image icon = CreateImage(rect, "Icon", 24f);
            icon.sprite = SceneArt.MakeSprite(texture, 100f);
        }

        button.countText = CreateText(rect, font, 38, TextAnchor.LowerRight);
        CreateText(rect, font, 30, TextAnchor.UpperLeft).text = key;

        // Napin painaminen ei käynnistä tähtäystä
        GameInput.IgnoreArea(rect);
        return button;
    }

    // count: jäljellä oleva määrä, usable: voiko käyttää juuri nyt
    public void Show(int count, bool usable)
    {
        countText.text = "x" + count;
        group.alpha = count > 0 ? 1f : 0.45f;
        background.color = count > 0 && usable ? new Color(1f, 0.85f, 0.1f) : Cream;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        pressed();
    }

    private static Image CreateImage(Transform parent, string objectName, float margin)
    {
        GameObject imageObject = new GameObject(objectName, typeof(RectTransform));
        imageObject.transform.SetParent(parent, false);
        Image image = imageObject.AddComponent<Image>();
        image.raycastTarget = false;
        Stretch(image.rectTransform, margin);
        return image;
    }

    private static Text CreateText(Transform parent, Font font, int size, TextAnchor alignment)
    {
        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = Ink;
        text.alignment = alignment;
        text.raycastTarget = false;
        Stretch(text.rectTransform, 11f);
        return text;
    }

    private static void Stretch(RectTransform rect, float margin)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(margin, margin);
        rect.offsetMax = new Vector2(-margin, -margin);
    }
}
