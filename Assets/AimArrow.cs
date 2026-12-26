using UnityEngine;

// Tähtäinnuoli pallon vieressä.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class AimArrow : MonoBehaviour
{
    private const int TextureWidth = 256;
    private const int TextureHeight = 80;
    private const float ArrowLength = 10f;       // Nuolen pituus
    private const float DistanceFromBall = 3.5f; // Nuolen alkupään etäisyys pallon keskeltä

    private GameObject arrowObject;

    void Awake()
    {
        arrowObject = new GameObject("Aim Arrow");
        SpriteRenderer arrowRenderer = arrowObject.AddComponent<SpriteRenderer>();
        arrowRenderer.sprite = CreateArrowSprite();

        // Käytetään samaa materiaalia ja piirtotasoa kuin pallolla
        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();
        if (ballRenderer != null)
        {
            arrowRenderer.sharedMaterial = ballRenderer.sharedMaterial;
            arrowRenderer.sortingLayerID = ballRenderer.sortingLayerID;
            arrowRenderer.sortingOrder = ballRenderer.sortingOrder + 1;
        }

        Hide();
    }

    public void Show(Vector3 ballPosition, float angle)
    {
        Quaternion rotation = Quaternion.Euler(0f, 0f, angle);
        arrowObject.transform.rotation = rotation;
        arrowObject.transform.position = ballPosition + rotation * Vector3.right * DistanceFromBall;
        arrowObject.SetActive(true);
    }

    public void Hide()
    {
        arrowObject.SetActive(false);
    }

    // Piirtää oikealle osoittavan keltaisen nuolen, jolla on tumma reuna
    public static Sprite CreateArrowSprite()
    {
        const float headStart = 176f;  // Kärjen alkukohta
        const float shaftHalf = 11f;   // Varren paksuuden puolikas
        const float headHalf = 38f;    // Kärjen leveyden puolikas
        const float border = 5f;       // Reunaviivan paksuus
        Color fillColor = new Color(1f, 0.85f, 0.1f);
        Color borderColor = new Color(0.07f, 0.1f, 0.13f);

        Texture2D texture = new Texture2D(TextureWidth, TextureHeight, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[TextureWidth * TextureHeight];
        for (int y = 0; y < TextureHeight; y++)
        {
            float distanceFromCenter = Mathf.Abs(y + 0.5f - TextureHeight / 2f);
            for (int x = 0; x < TextureWidth; x++)
            {
                float halfWidth = x < headStart
                    ? shaftHalf
                    : headHalf * (TextureWidth - x) / (TextureWidth - headStart);

                // Pehmeä reuna, jotta nuoli ei näytä sahalaitaiselta
                float alpha = Mathf.Clamp01(halfWidth - distanceFromCenter + 0.5f);
                // Etäisyys lähimpään reunaan ratkaisee, onko kohta reunaa vai täyttöä
                float inside = halfWidth - distanceFromCenter;
                if (x >= headStart)
                {
                    inside = Mathf.Min(inside * 0.9f, x - headStart);
                    if (distanceFromCenter < shaftHalf)
                    {
                        inside = (halfWidth - distanceFromCenter) * 0.9f;
                    }
                }
                inside = Mathf.Min(inside, x);

                Color color = Color.Lerp(borderColor, fillColor, inside - border + 0.5f);
                color.a = alpha;
                pixels[y * TextureWidth + x] = color;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(
            texture,
            new Rect(0, 0, TextureWidth, TextureHeight),
            new Vector2(0f, 0.5f), // Nuoli kiertyy alkupäänsä ympäri
            TextureWidth / ArrowLength);
    }
}
