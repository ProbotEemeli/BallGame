using UnityEngine;
using UnityEngine.UI;

// Lennon aikana käytettävät lisätoiminnot: räjäytys, laskuvarjo ja kilpi.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class PowerUps : MonoBehaviour
{
    public const float ShieldRadius = 4f;   // Kuplan säde; pallon säde on 2,5
    private const float BoostPause = 0.25f; // Pienin väli kahden räjäytyksen välillä

    private BallScript ball;
    private Rigidbody2D body;
    private Collider2D ballCollider;
    private float normalDamping;
    private float ballRadius;

    private int boosts = 0;
    private int parachutes = 0;
    private int shields = 0;
    private int nextReward = 0; // 0 = räjäytys, 1 = laskuvarjo, 2 = kilpi
    private bool shieldUnlocked = false;
    private float shieldTimeLeft = 0f;
    private float lastBoostTime = -10f;
    private bool parachuteOpen = false;
    private bool shotDecided = false; // Maaliin on jo osuttu tällä laukauksella

    private Transform parachute;
    private PowerUpButton boostButton;
    private PowerUpButton parachuteButton;
    private PowerUpButton shieldButton;
    private SpriteRenderer shield;

    // Suojaako kupla palloa juuri nyt
    public bool IsShielded
    {
        get { return shieldTimeLeft > 0f; }
    }

    public void Setup(BallScript ballScript, Font font)
    {
        ball = ballScript;
        body = ball.myRigidBody;
        normalDamping = body.linearDamping;
        ballCollider = GetComponent<Collider2D>();
        ballRadius = ballCollider.bounds.extents.y;

        CreateParachute();
        CreateShield();

        Transform canvas = CreateCanvas();
        bool showKeys = !Application.isMobilePlatform;
        boostButton = PowerUpButton.Create(canvas, font, "Boost", showKeys ? "W" : "", -220f, UseBoost);
        parachuteButton = PowerUpButton.Create(canvas, font, "Parachute", showKeys ? "S" : "", -60f, UseParachute);
        shieldButton = PowerUpButton.Create(canvas, font, "Shield", showKeys ? "E" : "", -380f, UseShield);
        shieldButton.gameObject.SetActive(false); // Näkyviin ensimmäisestä vaarasta alkaen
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
        shieldTimeLeft = 0f;
        shield.enabled = false;
        UpdateButtons();
    }

    public void CloseParachute()
    {
        parachuteOpen = false;
        body.linearDamping = normalDamping;
        parachute.gameObject.SetActive(false);
    }

    // Annetaan vuorotellen; täynnä oleva ohitetaan. Kilpi tulee mukaan ensimmäisestä vaarasta alkaen.
    private string GiveNext()
    {
        // Jos kilvet ovat loppu, seuraava palkinto on aina kilpi
        if (shieldUnlocked && shields == 0 && ball.maxPowerUps > 0)
        {
            shields++;
            return "+1 SHIELD";
        }

        for (int i = 0; i < 3; i++)
        {
            int kind = nextReward;
            nextReward = (nextReward + 1) % 3;

            if (kind == 0 && boosts < ball.maxPowerUps)
            {
                boosts++;
                return "+1 BOOST";
            }

            if (kind == 1 && parachutes < ball.maxPowerUps)
            {
                parachutes++;
                return "+1 PARACHUTE";
            }

            if (kind == 2 && shieldUnlocked && shields < ball.maxPowerUps)
            {
                shields++;
                return "+1 SHIELD";
            }
        }

        return "";
    }

    // Kutsutaan, kun kivisade tai tulivuori ilmestyy. Ensimmäisellä kerralla saa yhden kilven.
    public void OnDanger()
    {
        if (shieldUnlocked)
        {
            return;
        }

        shieldUnlocked = true;
        shields++;
        shieldButton.gameObject.SetActive(true);
        ball.logic.ShowPopup("+1 SHIELD", true, transform.position + Vector3.up * 8f);
        ball.Effects.PowerUp();
        UpdateButtons();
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

        if (Input.GetKeyDown(KeyCode.E))
        {
            UseShield();
        }

        shieldTimeLeft = Mathf.Max(0f, shieldTimeLeft - Time.deltaTime);
        UpdateButtons();
    }

    void LateUpdate()
    {
        UpdateShield();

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

    private void UseShield()
    {
        if (!CanUse() || shields <= 0 || IsShielded)
        {
            return;
        }

        shields--;
        shieldTimeLeft = ball.shieldTime;
        ball.Effects.Shield();
        UpdateButtons();
    }

    // Kupla kulkee pallon mukana, väreilee ja vilkkuu juuri ennen puhkeamistaan
    private void UpdateShield()
    {
        bool ending = shieldTimeLeft < 1f;
        bool blink = ending && Mathf.Repeat(shieldTimeLeft, 0.2f) < 0.08f;
        shield.enabled = IsShielded && !blink;

        if (IsShielded)
        {
            float wobble = 0.03f * Mathf.Sin(Time.time * 14f);
            shield.transform.position = transform.position;
            shield.transform.localScale = new Vector3(1f + wobble, 1f - wobble, 1f);
        }
    }

    private void UpdateButtons()
    {
        shieldButton.Show(shields, CanUse() && !IsShielded);
        boostButton.Show(boosts, CanUse());
        parachuteButton.Show(parachutes, CanUse() && !parachuteOpen);
    }

    private void CreateShield()
    {
        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();
        shield = new GameObject("Shield").AddComponent<SpriteRenderer>();
        Texture2D texture = SceneArt.LoadTexture("Shield");
        if (texture != null)
        {
            shield.sprite = SceneArt.MakeSprite(texture, texture.width / (2f * ShieldRadius));
        }

        shield.sharedMaterial = ballRenderer.sharedMaterial;
        shield.sortingLayerID = ballRenderer.sortingLayerID;
        shield.sortingOrder = ballRenderer.sortingOrder + 1; // Kupla on pallon edessä
        shield.enabled = false;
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
