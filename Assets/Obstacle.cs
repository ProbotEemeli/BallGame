using UnityEngine;

// Puinen seinä pallon ja maalin välissä. Nousee maasta ja painuu takaisin maahan.
// TargetHit luo tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
public class Obstacle : MonoBehaviour
{
    private const float Width = 2.8f;
    private const float Height = 36f;     // Alaosa jää aina maan alle
    private const float HiddenTop = -34f; // Yläreunan korkeus, kun seinä on piilossa
    private const float MoveSpeed = 80f;

    private float currentTop = HiddenTop;
    private float wantedTop = HiddenTop;
    private float wantedX = 0f;
    private BallScript ball;
    private Collider2D ballCollider;
    private CapsuleCollider2D wallCollider;

    // Onko seinä pystyssä tai nousemassa
    public bool IsUp
    {
        get { return wantedTop > HiddenTop; }
    }

    // likeRenderer: kuva, jonka materiaalia ja piirtotasoa seinä käyttää
    public static Obstacle Create(SpriteRenderer likeRenderer, BallScript ball)
    {
        GameObject wall = new GameObject("Obstacle");

        // Pyöreä yläpää estää palloa jäämästä seinän päälle
        CapsuleCollider2D wallCollider = wall.AddComponent<CapsuleCollider2D>();
        wallCollider.direction = CapsuleDirection2D.Vertical;
        wallCollider.size = new Vector2(Width, Height);

        Texture2D texture = SceneArt.LoadTexture("Wall");
        if (texture != null)
        {
            SpriteRenderer wallRenderer = wall.AddComponent<SpriteRenderer>();
            wallRenderer.sprite = SceneArt.MakeSprite(texture, texture.width / Width);
            wallRenderer.sortingOrder = -1; // Pallon takana, maan takana
            if (likeRenderer != null)
            {
                wallRenderer.sharedMaterial = likeRenderer.sharedMaterial;
                wallRenderer.sortingLayerID = likeRenderer.sortingLayerID;
            }
        }

        Obstacle obstacle = wall.AddComponent<Obstacle>();
        obstacle.ball = ball;
        obstacle.ballCollider = ball.GetComponent<Collider2D>();
        obstacle.wallCollider = wallCollider;
        obstacle.UpdatePosition(0f);
        return obstacle;
    }

    // Nostaa seinän kohtaan x niin, että sen yläreuna on korkeudella top
    public void Show(float x, float top)
    {
        wantedX = x;
        wantedTop = top;
    }

    public void Hide()
    {
        wantedTop = HiddenTop;
    }

    void Update()
    {
        // Jos paikka vaihtuu, seinä painuu ensin maahan ja nousee vasta sitten uudessa paikassa
        float x = transform.position.x;
        bool wrongPlace = !Mathf.Approximately(x, wantedX);
        float goal = wrongPlace ? HiddenTop : wantedTop;
        currentTop = Mathf.MoveTowards(currentTop, goal, MoveSpeed * Time.deltaTime);

        if (wrongPlace && currentTop <= HiddenTop)
        {
            x = wantedX;
        }

        UpdatePosition(x);
    }

    void FixedUpdate()
    {
        // Tulipallo ei törmää seinään vaan rikkoo sen
        bool burning = ball.IsBurning;
        Physics2D.IgnoreCollision(ballCollider, wallCollider, burning);

        if (burning && IsUp && ballCollider.Distance(wallCollider).distance <= 0.5f)
        {
            ball.Effects.BreakWall(wallCollider.ClosestPoint(ball.transform.position));
            Hide();
        }
    }

    private void UpdatePosition(float x)
    {
        transform.position = new Vector3(x, currentTop - Height / 2f, 0f);
    }

    void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.collider == ballCollider)
        {
            ball.PowerUps.CloseParachute();
            ball.Effects.Bounce(collision.GetContact(0).point, collision.relativeVelocity.magnitude);
        }
    }
}
