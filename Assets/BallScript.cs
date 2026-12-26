using UnityEngine;

public class BallScript : MonoBehaviour
{
    // Laukauksen vaiheet
    private enum State
    {
        Ready,    // Odotetaan ensimmäistä painallusta
        Aiming,   // Nuoli liikkuu edestakaisin
        Charging, // Nuoli on lukittu ja voima nousee
        Flying    // Pallo on ilmassa
    }

    public Rigidbody2D myRigidBody;
    public Transform startPoint;
    public LogicScript logic;

    [Header("Tähtäys")]
    public float minAngle = 10f; // Nuolen alin kulma asteina
    public float maxAngle = 80f; // Nuolen ylin kulma asteina
    public float aimSpeed = 60f; // Nuolen nopeus, astetta sekunnissa

    [Header("Voima")]
    public float maxHoldTime = 2f;     // Pisin latausaika sekunteina
    public float speedPerSecond = 35f; // Paljonko nopeutta yksi lataussekunti antaa

    [Header("Tuuli")]
    public int startMaxWind = 3;           // Suurin tuuli pelin alussa
    public float windGrowthPerHit = 0.5f;  // Paljonko suurin tuuli kasvaa jokaisesta osumasta
    public int maxWind = 10;               // Suurin mahdollinen tuuli, 0 = ei tuulta
    public float windForce = 1f;           // Paljonko yksi tuulen taso kiihdyttää palloa

    public float fullWindDistance = 83f;   // Tätä kauempana olevaan maaliin suurin tuuli pienenee

    [Header("Kentän katselu")]
    public float lookSpeed = 70f; // Kameran nopeus nuolinäppäimillä

    [Header("Lisätoiminnot")]
    public int comboForPowerUp = 2;     // Joka monennesta peräkkäisestä osumasta saa lisätoiminnon
    public int maxPowerUps = 3;         // Montako kutakin voi olla kerralla
    public float boostSpeed = 24f;      // Räjäytyksen antama nopeus ylöspäin
    public float shieldTime = 4f;       // Kuinka monta sekuntia kilpi kestää
    public float parachuteDrag = 1.8f;  // Laskuvarjon jarrutus; suurempi = hitaampi lento

    [Header("Efektit")]
    [Range(0f, 1f)] public float soundVolume = 0.7f; // Äänten voimakkuus
    [Range(0f, 3f)] public float cameraShake = 0.8f; // Kameran tärähdys osumasta, 0 = ei tärähdystä

    private State state = State.Ready;
    private float aimTime = 0f;  // Aika, kuinka kauan nuoli on liikkunut
    private float aimAngle = 0f; // Nuolen kulma asteina
    private float holdTime = 0f; // Aika, kuinka kauan voimaa on ladattu
    private PowerBar powerBar;
    private AimArrow aimArrow;
    private Wind wind;
    private SpecialBall specialBall;
    private TargetHit target;
    private CameraRig cameraRig;

    public GameEffects Effects { get; private set; }
    public PowerUps PowerUps { get; private set; }

    // Lentääkö tulipallo juuri nyt
    public bool IsBurning
    {
        get { return IsFlying && specialBall.Type == SpecialBall.BallType.Fire; }
    }

    // Odottaako pallo laukaisua, eli voiko kenttää katsella
    public bool IsReady
    {
        get { return state == State.Ready; }
    }

    // Onko pallo ilmassa
    public bool IsFlying
    {
        get { return state == State.Flying; }
    }

    void Start()
    {
        transform.position = startPoint.position;
        target = FindFirstObjectByType<TargetHit>();
        wind = gameObject.AddComponent<Wind>();
        wind.Setup(logic.scoreText.font);
        ChangeWind();
        specialBall = gameObject.AddComponent<SpecialBall>();
        specialBall.Setup(logic.scoreText.font);
        gameObject.AddComponent<SceneArt>().Setup(startPoint.position, wind);
        powerBar = gameObject.AddComponent<PowerBar>();
        aimArrow = gameObject.AddComponent<AimArrow>();
        Effects = gameObject.AddComponent<GameEffects>();
        Effects.Setup(soundVolume, cameraShake);
        PowerUps = gameObject.AddComponent<PowerUps>();
        PowerUps.Setup(this, logic.scoreText.font);
        cameraRig = gameObject.AddComponent<CameraRig>();
        cameraRig.Setup(this, target.transform);
        gameObject.AddComponent<TargetMarker>()
            .Setup(this, target.transform, cameraRig, logic.scoreText.font);
    }

    void Update()
    {
        if (!logic.ballAlive)
        {
            return;
        }

        if (logic.IsPaused)
        {
            GameInput.CancelPointer();

            // Jos tauko alkaa kesken latauksen, palataan tähtäykseen.
            // Muuten pallo lähtisi heti, kun tauko päättyy.
            if (state == State.Charging)
            {
                powerBar.SetPower(0f);
                state = State.Aiming;
            }
            return;
        }

        switch (state)
        {
            case State.Ready:
                // Vetämällä tai nuolinäppäimillä voi katsella kenttää
                GameInput.TrackPointer();
                LookAround();

                // Ensimmäinen painallus käynnistää nuolen
                if (GameInput.StartPressed())
                {
                    GameInput.CancelPointer();
                    aimTime = 0f;
                    UpdateAim();
                    state = State.Aiming;
                }
                break;

            case State.Aiming:
                // Toinen painallus lukitsee nuolen ja aloittaa latauksen
                if (GameInput.ActionDown())
                {
                    holdTime = 0f;
                    state = State.Charging;
                }
                else
                {
                    aimTime += Time.deltaTime;
                    UpdateAim();
                }
                break;

            case State.Charging:
                // Voima nousee, kunnes nappi vapautetaan
                if (GameInput.ActionHeld())
                {
                    holdTime = Mathf.Min(holdTime + Time.deltaTime, maxHoldTime);
                    powerBar.SetPower(holdTime / maxHoldTime);
                }
                else
                {
                    Shoot();
                }
                break;
        }
    }

    void FixedUpdate()
    {
        // Tuuli työntää palloa vain ilmassa, eikä vaikuta raskaaseen palloon
        if (state == State.Flying && specialBall.Type != SpecialBall.BallType.Heavy)
        {
            myRigidBody.AddForce(Vector2.right * wind.Level * windForce * myRigidBody.mass);
        }
    }

    private void LookAround()
    {
        // Maisema liikkuu sormen mukana, joten kamera siirtyy vastakkaiseen suuntaan
        float distance = -GameInput.DragX * 2f * Camera.main.orthographicSize;

        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D))
        {
            distance += lookSpeed * Time.deltaTime;
        }
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A))
        {
            distance -= lookSpeed * Time.deltaTime;
        }

        if (distance != 0f)
        {
            cameraRig.Preview(distance);
            TargetMarker.MarkLooked();
        }
    }

    // Arpoo seuraavan laukauksen tuulen; suurin tuuli kasvaa osumien myötä
    private void ChangeWind()
    {
        int strongest = Mathf.FloorToInt(startMaxWind + logic.Hits * windGrowthPerHit);

        // Pitkällä lennolla tuuli ehtii vaikuttaa kauemmin, joten kaukaiseen maaliin tuulee vähemmän
        float distance = target.transform.position.x - startPoint.position.x;
        float limit = maxWind * Mathf.Min(1f, fullWindDistance / distance);
        wind.Randomize(Mathf.Clamp(strongest, 0, Mathf.FloorToInt(limit)));
    }

    private void UpdateAim()
    {
        // PingPong liikuttaa kulmaa edestakaisin ala- ja ylärajan välillä
        aimAngle = minAngle + Mathf.PingPong(aimTime * aimSpeed, maxAngle - minAngle);
        aimArrow.Show(transform.position, aimAngle);
    }

    private void Shoot()
    {
        float radians = aimAngle * Mathf.Deg2Rad;
        Vector2 direction = new Vector2(Mathf.Cos(radians), Mathf.Sin(radians));

        myRigidBody.linearVelocity = direction * holdTime * speedPerSecond;
        myRigidBody.gravityScale = 2;
        aimArrow.Hide();
        Effects.Shoot(holdTime / maxHoldTime, specialBall.TrailColor);

        if (specialBall.Type != SpecialBall.BallType.Normal)
        {
            logic.UseSpecialBall();
        }
        state = State.Flying;
    }

    // Arpoo tuulen ja valitsee pallon, kun maali ja seinä ovat jo uusilla paikoillaan.
    // targetMoved: siirtyikö maali, eli esitelläänkö sen uusi paikka
    public void PrepareNextBall(bool wallUp, bool targetMoved)
    {
        ChangeWind();
        if (targetMoved)
        {
            cameraRig.ShowTarget();
        }

        if (specialBall.Prepare(logic.SpecialReady, wallUp, wind.Level) && logic.HealthScore > 0)
        {
            Effects.PowerUp();
        }
    }

    public void ResetBall()
    {
        // Palautetaan pallo lähtöpaikkaan ja pysäytetään liike ja pyöriminen
        Effects.StopTrail();
        transform.position = startPoint.position;
        transform.rotation = Quaternion.identity;
        myRigidBody.linearVelocity = Vector2.zero;
        myRigidBody.angularVelocity = 0f;
        myRigidBody.gravityScale = 0;
        powerBar.SetPower(0f);
        state = State.Ready;
        PowerUps.EndFlight();
    }
}
