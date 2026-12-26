using UnityEngine;
using UnityEngine.UI;

// Osumakohdasta nouseva ja haalistuva pistemäärä, esimerkiksi "+4".
// LogicScript luo tämän jokaisesta osumasta.
public class ScorePopup : MonoBehaviour
{
    private const float Lifetime = 1f;
    private const float RiseSpeed = 8f; // Nousunopeus pelimaailmassa

    private Text text;
    private Vector3 worldPosition;
    private float age = 0f;

    public void Setup(Text popupText, Vector3 position)
    {
        text = popupText;
        worldPosition = position;
        UpdatePosition();
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        worldPosition += Vector3.up * RiseSpeed * Time.deltaTime;
        UpdatePosition();

        // Haalistuminen alkaa vasta puolivälissä, jotta luku ehditään lukea
        Color color = text.color;
        color.a = Mathf.Clamp01(2f * (1f - age / Lifetime));
        text.color = color;
    }

    private void UpdatePosition()
    {
        Vector3 screenPosition = Camera.main.WorldToScreenPoint(worldPosition);
        screenPosition.z = 0f;
        transform.position = screenPosition;
    }
}
