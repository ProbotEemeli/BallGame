using UnityEngine;

// Pelin äänet, osumahiukkaset, pallon vana ja kameran tärähdys.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
// Äänet ovat kansiossa Assets/Resources/Sounds, ja ne voi korvata samannimisillä tiedostoilla.
public class GameEffects : MonoBehaviour
{
    // Yksi piste: joko osumahiukkanen tai pala pallon vanaa
    private class Dot
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public float gravity;
        public float size;
        public float alpha;
        public float age;
        public float lifetime; // 0 = ei käytössä
    }

    private const int DotCount = 150;
    private const int TextureSize = 64;
    private const float TrailSpacing = 1.2f; // Vanan pisteiden väli
    private const float ShakeDuration = 0.25f;

    private static readonly Color HitColorA = new Color(1f, 0.85f, 0.1f);
    private static readonly Color HitColorB = new Color(1f, 0.35f, 0.1f);
    private static readonly Color WoodColor = new Color(0.72f, 0.49f, 0.28f);

    private float volume = 0.7f;
    private float shakeStrength = 0.8f;

    private readonly Dot[] dots = new Dot[DotCount];
    private int nextDot = 0;
    private int ballSortingOrder = 0;

    private bool trailOn = false;
    private Color trailColor = Color.white;
    private Vector3 lastTrailPosition;

    // Kameran tärähdys juuri nyt; CameraRig lisää tämän kameran paikkaan
    public Vector2 ShakeOffset { get; private set; }

    private float shakeTimeLeft = 0f;

    private AudioSource audioSource;
    private AudioClip shootSound;
    private AudioClip hitSound;
    private AudioClip missSound;
    private AudioClip bounceSound;
    private AudioClip powerUpSound;
    private AudioClip boostSound;
    private AudioClip parachuteSound;
    private AudioClip rockHitSound;
    private AudioClip shieldSound;
    private AudioClip shieldBlockSound;
    private AudioClip rumbleSound;
    private AudioClip eruptionSound;
    private AudioClip gameOverSound;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;

        shootSound = LoadSound("Shoot");
        hitSound = LoadSound("Hit");
        missSound = LoadSound("Miss");
        bounceSound = LoadSound("Bounce");
        powerUpSound = LoadSound("PowerUp");
        boostSound = LoadSound("Boost");
        parachuteSound = LoadSound("Parachute");
        rockHitSound = LoadSound("RockHit");
        shieldSound = LoadSound("Shield");
        shieldBlockSound = LoadSound("ShieldBlock");
        rumbleSound = LoadSound("Rumble");
        eruptionSound = LoadSound("Eruption");
        gameOverSound = LoadSound("GameOver");

        CreateDots();
    }

    public void Setup(float soundVolume, float cameraShake)
    {
        volume = soundVolume;
        shakeStrength = cameraShake;
    }

    // power: 0 = heikoin, 1 = voimakkain laukaus
    public void Shoot(float power, Color ballTrailColor)
    {
        trailColor = ballTrailColor;
        PlaySound(shootSound, Mathf.Lerp(0.5f, 1f, power));
        lastTrailPosition = transform.position;
        trailOn = true;
    }

    public void StopTrail()
    {
        trailOn = false;
    }

    public void Hit(Vector2 position)
    {
        PlaySound(hitSound, 1f);
        shakeTimeLeft = ShakeDuration;

        for (int i = 0; i < 30; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(8f, 28f);
            Color color = Color.Lerp(HitColorA, HitColorB, Random.value);
            Emit(position, velocity, 30f, Random.Range(0.6f, 1.4f), color, 1f,
                Random.Range(0.4f, 0.8f), ballSortingOrder + 2);
        }
    }

    // Pallo osuu esteeseen; kova osuma kuuluu ja näkyy enemmän
    public void Bounce(Vector2 position, float speed)
    {
        if (speed < 5f)
        {
            return;
        }

        float strength = Mathf.Clamp01(speed / 60f);
        PlaySound(bounceSound, Mathf.Lerp(0.3f, 1f, strength));

        int splinters = Mathf.RoundToInt(Mathf.Lerp(3f, 14f, strength));
        for (int i = 0; i < splinters; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(5f, 16f);
            Emit(position, velocity, 40f, Random.Range(0.4f, 0.9f), WoodColor, 1f,
                Random.Range(0.3f, 0.6f), ballSortingOrder + 2);
        }
    }

    // Tulipallo rikkoo seinän
    public void BreakWall(Vector2 position)
    {
        PlaySound(bounceSound, 1f);
        shakeTimeLeft = ShakeDuration;

        for (int i = 0; i < 40; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(8f, 30f);
            Color color = i % 2 == 0 ? WoodColor : Color.Lerp(HitColorA, HitColorB, Random.value);
            Emit(position, velocity, 40f, Random.Range(0.7f, 1.8f), color, 1f,
                Random.Range(0.4f, 0.9f), ballSortingOrder + 2);
        }
    }

    // Räjäytys pallon alla
    public void Boost(Vector2 position)
    {
        PlaySound(boostSound, 1f);
        shakeTimeLeft = ShakeDuration * 0.6f;

        for (int i = 0; i < 28; i++)
        {
            // Liekit ja savu lentävät alaspäin
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(8f, 24f);
            velocity.y = -Mathf.Abs(velocity.y);
            bool smoke = i % 3 == 0;
            Color color = smoke ? new Color(0.3f, 0.33f, 0.36f) : Color.Lerp(HitColorA, HitColorB, Random.value);
            Emit(position, velocity, 5f, Random.Range(1f, smoke ? 2.6f : 1.8f), color, 0.9f,
                Random.Range(0.3f, 0.7f), ballSortingOrder + 2);
        }
    }

    // Kivi osuu palloon
    public void RockHit(Vector2 position)
    {
        PlaySound(rockHitSound, 1f);
        shakeTimeLeft = ShakeDuration * 0.7f;
        EmitBurst(position, 14, new Color(0.55f, 0.51f, 0.47f), new Color(0.42f, 0.38f, 0.35f));
    }

    public void Shield()
    {
        PlaySound(shieldSound, 0.8f);
    }

    // Kivi hajoaa kilpeen
    public void ShieldBlock(Vector2 position)
    {
        PlaySound(shieldBlockSound, 0.9f);
        EmitBurst(position, 12, new Color(0.65f, 0.92f, 1f), new Color(0.55f, 0.51f, 0.47f));
    }

    // Pieni jatkuva tärinä; kutsutaan joka ruudulla tulivuoren herätessä
    public void Rumble()
    {
        shakeTimeLeft = Mathf.Max(shakeTimeLeft, ShakeDuration * 0.3f);
    }

    public void VolcanoWakes(float loudness)
    {
        PlaySound(rumbleSound, loudness);
    }

    public void VolcanoErupts(float loudness)
    {
        PlaySound(eruptionSound, loudness);
        shakeTimeLeft = ShakeDuration;
    }

    // Harmaa savupilvi, joka nousee ylös
    public void Smoke(Vector2 position)
    {
        Vector2 velocity = new Vector2(Random.Range(-1.5f, 1.5f), Random.Range(5f, 9f));
        Emit(position, velocity, 0f, Random.Range(2f, 3.5f), new Color(0.35f, 0.36f, 0.4f), 0.7f,
            Random.Range(0.8f, 1.2f), ballSortingOrder - 4);
    }

    // Laava heittää palloa
    public void LavaHit(Vector2 position)
    {
        PlaySound(boostSound, 1f);
        shakeTimeLeft = ShakeDuration;
        EmitBurst(position, 20, HitColorA, HitColorB);
    }

    private void EmitBurst(Vector2 position, int count, Color colorA, Color colorB)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 velocity = Random.insideUnitCircle.normalized * Random.Range(6f, 20f);
            Emit(position, velocity, 40f, Random.Range(0.5f, 1.3f), Color.Lerp(colorA, colorB, Random.value), 1f,
                Random.Range(0.3f, 0.6f), ballSortingOrder + 2);
        }
    }

    public void Parachute()
    {
        PlaySound(parachuteSound, 1f);
    }

    // Erikoispallo, lisätoiminto tai lisäelämä ansaittu
    public void PowerUp()
    {
        PlaySound(powerUpSound, 0.8f);
    }

    public void Miss()
    {
        PlaySound(missSound, 1f);
    }

    public void GameOver()
    {
        PlaySound(gameOverSound, 1f);
    }

    void Update()
    {
        if (trailOn)
        {
            EmitTrail();
        }

        UpdateDots();
        UpdateShake();
    }

    // Tärähdys vaimenee loppua kohti
    private void UpdateShake()
    {
        shakeTimeLeft = Mathf.Max(0f, shakeTimeLeft - Time.deltaTime);
        ShakeOffset = Random.insideUnitCircle * shakeStrength * shakeTimeLeft / ShakeDuration;
    }

    private void EmitTrail()
    {
        // Pisteet lisätään tasavälein, joten vana on yhtä tiheä kaikilla nopeuksilla
        Vector3 ballPosition = transform.position;
        while (Vector2.Distance(lastTrailPosition, ballPosition) >= TrailSpacing)
        {
            Vector2 next = Vector2.MoveTowards(lastTrailPosition, ballPosition, TrailSpacing);
            lastTrailPosition = new Vector3(next.x, next.y, ballPosition.z);
            Emit(next, Vector2.zero, 0f, 3f, trailColor, 0.35f, 0.35f, ballSortingOrder - 1);
        }
    }

    private void Emit(Vector2 position, Vector2 velocity, float gravity, float size,
        Color color, float alpha, float lifetime, int sortingOrder)
    {
        // Otetaan vuorotellen seuraava piste; vanhin jää tarvittaessa uuden alle
        Dot dot = dots[nextDot];
        nextDot = (nextDot + 1) % DotCount;

        dot.transform.position = new Vector3(position.x, position.y, transform.position.z);
        dot.transform.localScale = Vector3.one * size;
        dot.velocity = velocity;
        dot.gravity = gravity;
        dot.size = size;
        dot.alpha = alpha;
        dot.age = 0f;
        dot.lifetime = lifetime;
        dot.renderer.sortingOrder = sortingOrder;
        color.a = alpha;
        dot.renderer.color = color;
        dot.renderer.enabled = true;
    }

    private void UpdateDots()
    {
        foreach (Dot dot in dots)
        {
            if (dot.lifetime <= 0f)
            {
                continue;
            }

            dot.age += Time.deltaTime;
            if (dot.age >= dot.lifetime)
            {
                dot.lifetime = 0f;
                dot.renderer.enabled = false;
                continue;
            }

            dot.velocity.y -= dot.gravity * Time.deltaTime;
            dot.transform.position += (Vector3)(dot.velocity * Time.deltaTime);

            // Piste kutistuu ja haalistuu elinaikansa loppua kohti
            float remaining = 1f - dot.age / dot.lifetime;
            dot.transform.localScale = Vector3.one * dot.size * remaining;
            Color color = dot.renderer.color;
            color.a = dot.alpha * remaining;
            dot.renderer.color = color;
        }
    }

    private void CreateDots()
    {
        Sprite sprite = CreateDotSprite();
        Transform parent = new GameObject("Effect Dots").transform;
        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();

        if (ballRenderer != null)
        {
            ballSortingOrder = ballRenderer.sortingOrder;
        }

        for (int i = 0; i < DotCount; i++)
        {
            GameObject dotObject = new GameObject("Dot");
            dotObject.transform.SetParent(parent, false);

            SpriteRenderer dotRenderer = dotObject.AddComponent<SpriteRenderer>();
            dotRenderer.sprite = sprite;
            dotRenderer.enabled = false;

            if (ballRenderer != null)
            {
                dotRenderer.sharedMaterial = ballRenderer.sharedMaterial;
                dotRenderer.sortingLayerID = ballRenderer.sortingLayerID;
            }

            dots[i] = new Dot { transform = dotObject.transform, renderer = dotRenderer };
        }
    }

    // Piirtää pehmeäreunaisen valkoisen ympyrän, jonka halkaisija on 1
    private static Sprite CreateDotSprite()
    {
        Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.wrapMode = TextureWrapMode.Clamp;

        float center = TextureSize / 2f;
        Color[] pixels = new Color[TextureSize * TextureSize];
        for (int y = 0; y < TextureSize; y++)
        {
            for (int x = 0; x < TextureSize; x++)
            {
                float dx = x + 0.5f - center;
                float dy = y + 0.5f - center;
                float alpha = Mathf.Clamp01((center - 1f - Mathf.Sqrt(dx * dx + dy * dy)) / 3f);
                pixels[y * TextureSize + x] = new Color(1f, 1f, 1f, alpha);
            }
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return Sprite.Create(texture, new Rect(0, 0, TextureSize, TextureSize),
            new Vector2(0.5f, 0.5f), TextureSize);
    }

    private static AudioClip LoadSound(string soundName)
    {
        AudioClip clip = Resources.Load<AudioClip>("Sounds/" + soundName);
        if (clip == null)
        {
            Debug.LogWarning("Ääntä ei löytynyt: Assets/Resources/Sounds/" + soundName);
        }
        return clip;
    }

    private void PlaySound(AudioClip clip, float loudness)
    {
        if (clip != null)
        {
            audioSource.PlayOneShot(clip, volume * loudness * GameSettings.SoundVolume);
        }
    }
}
