using UnityEngine;

// Kamera: seuraa palloa lennon aikana, esittelee uuden maalin ja antaa pelaajan katsella kenttää.
// BallScript lisää tämän itse pelin alkaessa. Suoritetaan ennen maisemaa, jotta kerrokset pysyvät mukana.
[DefaultExecutionOrder(-10)]
public class CameraRig : MonoBehaviour
{
    private const float TargetMargin = 14f; // Tila maalin oikealla puolella
    private const float ShowTime = 0.9f;    // Kuinka kauan uutta maalia näytetään
    private const float SkyTop = 166f;      // Taivaan kuva loppuu tähän

    private BallScript ball;
    private Transform target;
    private Camera view;
    private Vector3 home;          // Kameran paikka, jossa pallo on lähtötelineellä
    private Vector2 position;      // Paikka ilman tärähdystä
    private Vector2 speed;
    private float previewX = 0f;   // Pelaajan valitsema katselukohta
    private float showTimeLeft = 0f;

    // Näkyykö maali ruudulla
    public bool TargetVisible
    {
        get { return target.position.x < position.x + HalfWidth; }
    }

    private float HalfWidth
    {
        get { return view.orthographicSize * view.aspect; }
    }

    // Oikeanpuoleisin paikka, johon kamera siirtyy
    private float FarthestX
    {
        get { return Mathf.Max(0f, target.position.x + TargetMargin - HalfWidth); }
    }

    public void Setup(BallScript ballScript, Transform targetTransform)
    {
        ball = ballScript;
        target = targetTransform;
        view = Camera.main;
        home = view.transform.position;
        position = home;
    }

    // Käy näyttämässä maalin, jos se on ruudun ulkopuolella
    public void ShowTarget()
    {
        showTimeLeft = FarthestX > 0f ? ShowTime : 0f;
        previewX = 0f;
    }

    // Siirtää katselukohtaa sivusuunnassa ennen laukaisua
    public void Preview(float distance)
    {
        if (showTimeLeft > 0f)
        {
            // Pelaaja ottaa kameran haltuunsa siitä, missä se on
            showTimeLeft = 0f;
            previewX = position.x;
        }

        previewX = Mathf.Clamp(previewX + distance, 0f, FarthestX);
    }

    void LateUpdate()
    {
        if (Time.deltaTime <= 0f)
        {
            return; // Tauko
        }

        Vector2 wanted = home;
        float smoothTime = 0.3f;

        if (ball.IsFlying)
        {
            // Pallo pysyy ruudulla myös korkealla; maa on aina alin näkymä
            float halfHeight = view.orthographicSize;
            wanted.x = Mathf.Clamp(ball.transform.position.x + 10f, 0f, FarthestX);
            wanted.y = Mathf.Clamp(ball.transform.position.y - halfHeight * 0.5f, home.y, SkyTop - halfHeight);
            smoothTime = 0.12f;
            previewX = 0f;
            showTimeLeft = 0f;
        }
        else if (!ball.IsReady)
        {
            // Tähtäys ja lataus tehdään pallon luona
            previewX = 0f;
            showTimeLeft = 0f;
            smoothTime = 0.15f;
        }
        else if (showTimeLeft > 0f)
        {
            wanted.x = FarthestX;
            if (Mathf.Abs(position.x - wanted.x) < 1f)
            {
                showTimeLeft -= Time.deltaTime;
            }
        }
        else
        {
            wanted.x = Mathf.Min(previewX, FarthestX);
            smoothTime = previewX > 0f ? 0.08f : 0.3f;
        }

        position = Vector2.SmoothDamp(position, wanted, ref speed, smoothTime);
        Vector2 shaken = position + ball.Effects.ShakeOffset;
        view.transform.position = new Vector3(shaken.x, shaken.y, home.z);
    }
}
