using UnityEngine;

// Tulivuori: nukkuu, herää savuten ja täristen, ja purkautuu. Laavapatsas heittää pallon ylös.
// TargetHit luo tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class Volcano : MonoBehaviour
{
    private enum Phase
    {
        Sleeping,
        Waking,  // Varoitus: savua ja tärinää
        Erupting
    }

    private const int LavaCount = 70;
    private const float Width = 22f;
    private const float ShownY = -19f;    // Tulivuoren keskikohta näkyvissä
    private const float HiddenY = -36f;   // ja maan alla
    private const float CraterOffset = 5f; // Kraatterin korkeus keskikohdasta
    private const float RiseSpeed = 22f;
    private const float WakeTime = 1f;
    private const float EruptTime = 1.1f;
    private const float LavaSpeed = 54f;
    private const float LavaGravity = 40f;
    private const float LavaHalfWidth = 3f;

    private class Lava
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public Vector2 velocity;
        public bool flying;
    }

    private readonly Lava[] lava = new Lava[LavaCount];
    private BallScript ball;
    private float ballRadius;
    private Transform view;
    private SpriteRenderer mountain;
    private Sprite sleepSprite;
    private Sprite angrySprite;
    private float push;
    private float sleepTime;

    private Phase phase = Phase.Sleeping;
    private float phaseTime = 0f;     // Kuinka kauan nykyinen vaihe on kestänyt
    private float phaseLength = 2f;
    private float nextLava = 0f;
    private float nextSmoke = 0f;
    private bool ballTouched = false; // Sama purkaus vaikuttaa palloon vain kerran
    private float wantedX = 0f;

    // Onko tulivuori paikalla tai nousemassa
    public bool IsActive { get; private set; }

    // sleepTime: keskimääräinen tauko purkausten välillä, push: heiton nopeus ylöspäin
    public static Volcano Create(SpriteRenderer likeRenderer, BallScript ball, float sleepTime, float push)
    {
        Volcano volcano = new GameObject("Volcano").AddComponent<Volcano>();
        volcano.ball = ball;
        volcano.ballRadius = ball.GetComponent<Collider2D>().bounds.extents.y;
        volcano.view = Camera.main.transform;
        volcano.sleepTime = sleepTime;
        volcano.push = push;

        volcano.sleepSprite = LoadSprite("VolcanoSleep", Width);
        volcano.angrySprite = LoadSprite("VolcanoAngry", Width);
        volcano.mountain = volcano.CreateRenderer("Mountain", likeRenderer, -2);
        volcano.mountain.sprite = volcano.sleepSprite;
        volcano.mountain.transform.position = new Vector3(0f, HiddenY, 0f);

        Sprite lavaSprite = LoadSprite("Lava", 1f);
        for (int i = 0; i < LavaCount; i++)
        {
            SpriteRenderer lavaRenderer = volcano.CreateRenderer("Lava", likeRenderer, -3);
            lavaRenderer.sprite = lavaSprite;
            lavaRenderer.enabled = false;
            volcano.lava[i] = new Lava { transform = lavaRenderer.transform, renderer = lavaRenderer };
        }

        return volcano;
    }

    public void Show(float x)
    {
        wantedX = x;
        IsActive = true;
    }

    public void Hide()
    {
        IsActive = false;
    }

    void Update()
    {
        bool ready = MoveMountain();
        UpdatePhase(ready);
        MoveLava();
    }

    // Nostaa tai laskee tulivuorta. Palauttaa true, kun se on paikallaan näkyvissä.
    private bool MoveMountain()
    {
        Vector3 position = mountain.transform.position;
        bool rightPlace = Mathf.Approximately(position.x, wantedX);
        float wantedY = IsActive && rightPlace ? ShownY : HiddenY;
        position.y = Mathf.MoveTowards(position.y, wantedY, RiseSpeed * Time.deltaTime);

        if (!rightPlace && position.y <= HiddenY)
        {
            position.x = wantedX;
        }

        // Tärisee herätessään
        float shake = phase == Phase.Waking && Time.deltaTime > 0f ? Random.Range(-1.5f, 1.5f) : 0f;
        mountain.transform.rotation = Quaternion.Euler(0f, 0f, shake);
        mountain.transform.position = position;
        return IsActive && rightPlace && position.y >= ShownY;
    }

    private void UpdatePhase(bool ready)
    {
        if (!ready)
        {
            SetPhase(Phase.Sleeping, 1.2f);
            return;
        }

        phaseTime += Time.deltaTime;
        nextSmoke -= Time.deltaTime;

        switch (phase)
        {
            case Phase.Sleeping:
                Smoke(0.7f);
                if (phaseTime >= phaseLength)
                {
                    SetPhase(Phase.Waking, WakeTime);
                    PlayIfVisible(true);
                }
                break;

            case Phase.Waking:
                Smoke(0.07f);
                if (IsVisible())
                {
                    ball.Effects.Rumble();
                }
                if (phaseTime >= phaseLength)
                {
                    SetPhase(Phase.Erupting, EruptTime);
                    ballTouched = false;
                    PlayIfVisible(false);
                }
                break;

            case Phase.Erupting:
                nextLava -= Time.deltaTime;
                while (nextLava <= 0f)
                {
                    nextLava += 0.022f;
                    ThrowLava();
                }
                CheckBall();
                if (phaseTime >= phaseLength)
                {
                    // Vaihteleva tauko pitää purkauksen yllättävänä
                    SetPhase(Phase.Sleeping, sleepTime * Random.Range(0.6f, 1.5f));
                }
                break;
        }
    }

    private void SetPhase(Phase newPhase, float length)
    {
        phase = newPhase;
        phaseTime = 0f;
        phaseLength = length;
        mountain.sprite = newPhase == Phase.Sleeping ? sleepSprite : angrySprite;
    }

    private void CheckBall()
    {
        if (ballTouched || !ball.IsFlying)
        {
            return;
        }

        // Patsaan yläpää nousee samaa vauhtia kuin ensimmäiset laavapisarat
        float time = Mathf.Min(phaseTime, LavaSpeed / LavaGravity);
        float top = Crater().y + LavaSpeed * time - 0.5f * LavaGravity * time * time;
        Vector2 position = ball.transform.position;
        if (Mathf.Abs(position.x - Crater().x) > LavaHalfWidth + ballRadius * 0.6f
            || position.y > top || position.y < Crater().y)
        {
            return;
        }

        ballTouched = true;
        Vector2 hitPoint = position + Vector2.down * ballRadius;

        if (ball.PowerUps.IsShielded)
        {
            ball.Effects.ShieldBlock(hitPoint);
            return;
        }

        Rigidbody2D body = ball.myRigidBody;
        Vector2 velocity = body.linearVelocity;
        velocity.x *= 0.9f;
        velocity.y = Mathf.Max(velocity.y, 0f) * 0.3f + push;
        body.linearVelocity = velocity;
        ball.PowerUps.CloseParachute();
        ball.Effects.LavaHit(hitPoint);
    }

    private Vector2 Crater()
    {
        return mountain.transform.position + Vector3.up * CraterOffset;
    }

    private bool IsVisible()
    {
        return Mathf.Abs(mountain.transform.position.x - view.position.x) < 60f;
    }

    // Purkaus kuuluu hiljempaa, kun pelaaja vielä tähtää
    private void PlayIfVisible(bool waking)
    {
        if (!IsVisible())
        {
            return;
        }

        float loudness = ball.IsFlying ? 0.9f : 0.35f;
        if (waking)
        {
            ball.Effects.VolcanoWakes(loudness);
        }
        else
        {
            ball.Effects.VolcanoErupts(loudness);
        }
    }

    private void Smoke(float pause)
    {
        if (nextSmoke <= 0f)
        {
            nextSmoke = pause;
            ball.Effects.Smoke(Crater() + Vector2.right * Random.Range(-2.5f, 2.5f));
        }
    }

    private void ThrowLava()
    {
        foreach (Lava drop in lava)
        {
            if (drop.flying)
            {
                continue;
            }

            drop.flying = true;
            drop.renderer.enabled = true;
            drop.transform.position = Crater() + Vector2.right * Random.Range(-2f, 2f);
            drop.transform.localScale = Vector3.one * Random.Range(1.4f, 3f);
            drop.velocity = new Vector2(Random.Range(-2.5f, 2.5f), LavaSpeed * Random.Range(0.85f, 1f));
            return;
        }
    }

    private void MoveLava()
    {
        foreach (Lava drop in lava)
        {
            if (!drop.flying)
            {
                continue;
            }

            drop.velocity.y -= LavaGravity * Time.deltaTime;
            drop.transform.position += (Vector3)(drop.velocity * Time.deltaTime);

            // Pudotessaan pisara katoaa kraatteriin
            if (drop.velocity.y < 0f && drop.transform.position.y < ShownY + CraterOffset - 2f)
            {
                drop.flying = false;
                drop.renderer.enabled = false;
            }
        }
    }

    private SpriteRenderer CreateRenderer(string objectName, SpriteRenderer likeRenderer, int order)
    {
        GameObject artObject = new GameObject(objectName);
        artObject.transform.SetParent(transform, false);
        SpriteRenderer artRenderer = artObject.AddComponent<SpriteRenderer>();
        artRenderer.sharedMaterial = likeRenderer.sharedMaterial;
        artRenderer.sortingLayerID = likeRenderer.sortingLayerID;
        artRenderer.sortingOrder = order;
        return artRenderer;
    }

    private static Sprite LoadSprite(string artName, float width)
    {
        Texture2D texture = SceneArt.LoadTexture(artName);
        return texture == null ? null : SceneArt.MakeSprite(texture, texture.width / width);
    }
}
