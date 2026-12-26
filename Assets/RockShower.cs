using UnityEngine;

// Kivisade: vihainen pilvi pudottaa kiviä, jotka painavat palloa alaspäin.
// Kivet putoavat jo ennen laukausta, joten pelaaja näkee vaaran ja voi ajoittaa laukauksensa.
// TargetHit luo tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class RockShower : MonoBehaviour
{
    private const int RockCount = 16;
    private const float CloudY = 20f;
    private const float StartY = 16f;      // Kivet putoavat pilven alareunasta
    private const float GroundY = -28f;    // Kivi katoaa ruohikon taakse
    private const float FallSpeed = 42f;
    private const float RockSize = 3.2f;
    private const float RockRadius = 1.4f;
    private const float FadeSpeed = 2.5f;

    private class Rock
    {
        public Transform transform;
        public SpriteRenderer renderer;
        public float spin;
        public bool falling;
    }

    private readonly Rock[] rocks = new Rock[RockCount];
    private BallScript ball;
    private float ballRadius;
    private SpriteRenderer cloud;
    private float interval;       // Kivien väli sekunteina
    private float push;           // Kuinka kovaa kivi painaa palloa alas
    private float timeToNext = 0f;
    private float visibility = 0f; // 0 = pilvi piilossa, 1 = näkyvissä
    private float wantedX = 0f;

    // Sataako kiviä tai onko sade alkamassa
    public bool IsActive { get; private set; }

    public static float HalfWidth
    {
        get { return 13f; }
    }

    public static RockShower Create(SpriteRenderer likeRenderer, BallScript ball, float interval, float push)
    {
        RockShower shower = new GameObject("Rock Shower").AddComponent<RockShower>();
        shower.ball = ball;
        shower.ballRadius = ball.GetComponent<Collider2D>().bounds.extents.y;
        shower.interval = Mathf.Max(0.1f, interval);
        shower.push = push;

        shower.cloud = shower.CreateSprite("StormCloud", 30f, likeRenderer, 2);
        shower.cloud.enabled = false;

        for (int i = 0; i < RockCount; i++)
        {
            SpriteRenderer rockRenderer = shower.CreateSprite("Rock", RockSize, likeRenderer, 1);
            rockRenderer.enabled = false;
            shower.rocks[i] = new Rock { transform = rockRenderer.transform, renderer = rockRenderer };
        }

        return shower;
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
        UpdateCloud();

        if (IsActive && visibility >= 1f)
        {
            timeToNext -= Time.deltaTime;
            if (timeToNext <= 0f)
            {
                timeToNext = interval * Random.Range(0.7f, 1.3f);
                DropRock();
            }
        }

        foreach (Rock rock in rocks)
        {
            if (rock.falling)
            {
                MoveRock(rock);
            }
        }
    }

    private void UpdateCloud()
    {
        // Jos paikka vaihtuu, pilvi haihtuu ensin ja ilmestyy sitten uuteen kohtaan
        bool rightPlace = Mathf.Approximately(cloud.transform.position.x, wantedX);
        float wanted = IsActive && rightPlace ? 1f : 0f;
        visibility = Mathf.MoveTowards(visibility, wanted, FadeSpeed * Time.deltaTime);

        if (!rightPlace && visibility <= 0f)
        {
            cloud.transform.position = new Vector3(wantedX, CloudY, 0f);
        }

        cloud.enabled = visibility > 0f;
        cloud.color = new Color(1f, 1f, 1f, visibility);
    }

    private void DropRock()
    {
        foreach (Rock rock in rocks)
        {
            if (rock.falling)
            {
                continue;
            }

            float x = cloud.transform.position.x + Random.Range(-HalfWidth, HalfWidth);
            rock.transform.position = new Vector3(x, StartY, 0f);
            rock.spin = Random.Range(-300f, 300f);
            rock.falling = true;
            rock.renderer.enabled = true;
            return;
        }
    }

    private void MoveRock(Rock rock)
    {
        rock.transform.position += Vector3.down * FallSpeed * Time.deltaTime;
        rock.transform.Rotate(0f, 0f, rock.spin * Time.deltaTime);

        if (rock.transform.position.y < GroundY)
        {
            RemoveRock(rock);
            return;
        }

        if (!ball.IsFlying)
        {
            return;
        }

        // Kilpi on palloa suurempi, joten se pysäyttää kiven aiemmin
        bool shielded = ball.PowerUps.IsShielded;
        float reach = RockRadius + (shielded ? PowerUps.ShieldRadius : ballRadius);
        if (Vector2.Distance(rock.transform.position, ball.transform.position) > reach)
        {
            return;
        }

        Vector2 hitPoint = Vector2.Lerp(rock.transform.position, ball.transform.position, 0.4f);
        RemoveRock(rock);

        if (shielded)
        {
            ball.Effects.ShieldBlock(hitPoint);
            return;
        }

        // Kivi pysäyttää nousun ja painaa pallon alas
        Rigidbody2D body = ball.myRigidBody;
        Vector2 velocity = body.linearVelocity;
        velocity.x *= 0.85f;
        velocity.y = Mathf.Min(velocity.y, 0f) - push;
        body.linearVelocity = velocity;
        ball.PowerUps.CloseParachute();
        ball.Effects.RockHit(hitPoint);
    }

    private static void RemoveRock(Rock rock)
    {
        rock.falling = false;
        rock.renderer.enabled = false;
    }

    private SpriteRenderer CreateSprite(string artName, float width, SpriteRenderer likeRenderer, int order)
    {
        GameObject artObject = new GameObject(artName);
        artObject.transform.SetParent(transform, false);
        artObject.transform.position = new Vector3(0f, CloudY, 0f);

        SpriteRenderer artRenderer = artObject.AddComponent<SpriteRenderer>();
        Texture2D texture = SceneArt.LoadTexture(artName);
        if (texture != null)
        {
            artRenderer.sprite = SceneArt.MakeSprite(texture, texture.width / width);
        }

        artRenderer.sharedMaterial = likeRenderer.sharedMaterial;
        artRenderer.sortingLayerID = likeRenderer.sortingLayerID;
        artRenderer.sortingOrder = order;
        return artRenderer;
    }
}
