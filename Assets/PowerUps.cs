using UnityEngine;
using UnityEngine.UI;

// Lennon aikana käytettävät lisätoiminnot: räjäytys ja laskuvarjo.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class PowerUps : MonoBehaviour
{
    private const float BoostPause = 0.25f; // Pienin väli kahden räjäytyksen välillä

    private BallScript ball;
    private Rigidbody2D body;
    private Collider2D ballCollider;
    private float normalDamping;
    private float ballRadius;

    private int boosts = 0;
    private int parachutes = 0;
    private bool nextIsBoost = true;
    private float lastBoostTime = -10f;
    private bool parachuteOpen = false;
    private bool shotDecided = false; // Maaliin on jo osuttu tällä laukauksella

    private Transform parachute;
    private PowerUpButton boostButton;
    private PowerUpButton parachuteButton;

    public void Setup(BallScript ballScript, Font font)
    {
        ball = ballScript;
        body = ball.myRigidBody;
        normalDamping = body.linearDamping;
        ballCollider = GetComponent<Collider2D>();
        ballRadius = ballCollider.bounds.extents.y;

        CreateParachute();

        Transform canvas = CreateCanvas();
        bool showKeys = !Application.isMobilePlatform;
        boostButton = PowerUpButton.Create(canvas, font, "Boost", showKeys ? "W" : "", -220f, UseBoost);
        parachuteButton = PowerUpButton.Create(canvas, font, "Parachute", showKeys ? "S" : "", -60f, UseParachute);
        UpdateButtons();
    }

    // Kutsutaan osumasta. streak: kuinka monta osumaa peräkkäin.
    // Palauttaa saadun lisätoiminnon nimen tai tyhjän.
    public string OnTargetHit(int streak)
    {
        shotDecided = true;
        CloseParachute();

        string reward = "";
        if (ball.comboForPowerUp > 0 && streak % ball.comboForPowerUp == 0)
        {
            reward = GiveNext();
        }

        UpdateButtons();
        return reward;
    }

    // Kutsutaan, kun pallo palaa lähtöpaikkaan
    public void EndFlight()
    {
        shotDecided = false;
        CloseParachute();
        UpdateButtons();
    }

    public void CloseParachute()
    {
        parachuteOpen = false;
        body.linearDamping = normalDamping;
        parachute.gameObject.SetActive(false);
    }

    // Annetaan vuorotellen; jos toinen on täynnä, annetaan toista
    private string GiveNext()
    {
        bool boostFull = boosts >= ball.maxPowerUps;
        bool parachuteFull = parachutes >= ball.maxPowerUps;
        if (boostFull && parachuteFull)
        {
            return "";
        }

        bool giveBoost = parachuteFull || (nextIsBoost && !boostFull);
        nextIsBoost = !giveBoost;

        if (giveBoost)
        {
            boosts++;
            return "+1 BOOST";
        }

        parachutes++;
        return "+1 PARACHUTE";
    }

    void Update()
    {
        if (ball.logic.IsPaused)
        {
            return;
        }

        if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow))
        {
            UseBoost();
        }

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            UseParachute();
        }

        UpdateButtons();
    }

    void LateUpdate()
    {
        if (!parachuteOpen)
        {
            return;
        }

        // Laskuvarjo pysyy pallon yläpuolella ja kallistuu vauhdin mukaan
        float tilt = Mathf.Clamp(body.linearVelocity.x, -25f, 25f);
        Quaternion rotation = Quaternion.Euler(0f, 0f, tilt);
        parachute.rotation = rotation;
        parachute.position = transform.position + rotation * Vector3.up * (ballRadius + 4.2f);
    }

    private bool CanUse()
    {
        return ball.IsFlying && !shotDecided && !ball.logic.IsPaused;
    }

    private void UseBoost()
    {
        if (!CanUse() || boosts <= 0 || Time.time - lastBoostTime < BoostPause)
        {
            return;
        }

        boosts--;
        lastBoostTime = Time.time;
        CloseParachute(); // Räjäytys irrottaa laskuvarjon

        // Putoaminen pysähtyy ja pallo ponnahtaa ylös; vauhti eteenpäin säilyy
        Vector2 velocity = body.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, 0f) + ball.boostSpeed;
        body.linearVelocity = velocity;

        ball.Effects.Boost(transform.position + Vector3.down * ballRadius);
        UpdateButtons();
    }

    private void UseParachute()
    {
        if (!CanUse() || parachutes <= 0 || parachuteOpen)
        {
            return;
        }

        parachutes--;
        parachuteOpen = true;
        body.linearDamping = ball.parachuteDrag;
        parachute.gameObject.SetActive(true);
        ball.Effects.Parachute();
        UpdateButtons();
    }

    private void UpdateButtons()
    {
        boostButton.Show(boosts, CanUse());
        parachuteButton.Show(parachutes, CanUse() && !parachuteOpen);
    }

    private void CreateParachute()
    {
        parachute = new GameObject("Parachute").transform;
        parachute.gameObject.SetActive(false);

        Texture2D texture = SceneArt.LoadTexture("Parachute");
        if (texture == null)
        {
            return;
        }

        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();
        SpriteRenderer parachuteRenderer = parachute.gameObject.AddComponent<SpriteRenderer>();
        parachuteRenderer.sprite = SceneArt.MakeSprite(texture, texture.width / 9f);
        parachuteRenderer.sharedMaterial = ballRenderer.sharedMaterial;
        parachuteRenderer.sortingLayerID = ballRenderer.sortingLayerID;
        parachuteRenderer.sortingOrder = ballRenderer.sortingOrder - 1; // Narut jäävät pallon taakse
    }

    private static Transform CreateCanvas()
    {
        GameObject canvasObject = new GameObject("Power-up Canvas");
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Valikot jäävät tämän päälle

        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);

        canvasObject.AddComponent<GraphicRaycaster>();
        return canvasObject.transform;
    }
}
