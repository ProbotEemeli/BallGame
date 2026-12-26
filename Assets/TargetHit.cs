using UnityEngine;
using UnityEngine.Serialization;

public class TargetHit : MonoBehaviour
{
    public LogicScript logic;
    public bool HitTarget;

    [Header("Keskialue")]
    [Range(0.05f, 1f)] public float centerSize = 0.3f; // Keskialueen osuus maalin korkeudesta
    public Color centerColor = new Color(1f, 0.85f, 0.1f);

    [Header("Siirtyminen osuman jälkeen")]
    // Alue, jolla maali pysyy
    public Vector2 minPosition = new Vector2(10f, -8f);
    public Vector2 maxPosition = new Vector2(38f, 15f);
    public float minMoveDistance = 8f; // Maali siirtyy aina vähintään tämän verran

    [Header("Liike ylös ja alas")]
    [FormerlySerializedAs("movingStartScore")]
    public int movingStartHits = 5;      // Osumien määrä, josta alkaen maali liikkuu
    public float startMoveSpeed = 4f;    // Nopeus liikkeen alkaessa
    [FormerlySerializedAs("speedPerPoint")]
    public float speedPerHit = 0.5f;     // Paljonko nopeus kasvaa jokaisesta osumasta
    public float maxMoveSpeed = 12f;     // Suurin nopeus
    public float moveRange = 7f;         // Liikkeen laajuus ylös ja alas

    [Header("Este")]
    public int obstacleStartHits = 10;         // Osumien määrä, josta alkaen seinä voi ilmestyä
    [Range(0f, 1f)] public float obstacleChance = 0.75f; // Todennäköisyys, että seinä on paikalla
    public float obstacleMinX = -12f;          // Vasemmanpuoleisin paikka
    public float obstacleTargetGap = 14f;      // Pienin etäisyys maaliin
    public float obstacleLowestTop = -12f;     // Matalimman seinän yläreuna
    public float obstacleStartHighestTop = -6f; // Korkeimman seinän yläreuna, kun seiniä alkaa tulla
    public float obstacleHighestTop = 0f;      // Yläraja, johon seinän korkeus kasvaa osuma kerrallaan

    // Onko pallon ja maalin välissä seinä
    public bool IsWallUp
    {
        get { return obstacle.IsUp; }
    }

    private Obstacle obstacle;
    private BoxCollider2D box;
    private int hits = 0;         // Osumien määrä tässä pelissä
    private float moveSpeed = 0f; // 0 = maali on paikallaan
    private float moveDirection = 1f;
    private float lowestY;
    private float highestY;

    private void Start()
    {
        box = GetComponent<BoxCollider2D>();
        CreateCenterMark();
        obstacle = Obstacle.Create(GetComponent<SpriteRenderer>(), FindFirstObjectByType<BallScript>());
    }

    private void Update()
    {
        if (moveSpeed <= 0f || !logic.ballAlive)
        {
            return;
        }

        Vector3 position = transform.position;
        position.y += moveDirection * moveSpeed * Time.deltaTime;

        // Käännytään, kun liikealueen reuna tulee vastaan
        if (position.y >= highestY)
        {
            position.y = highestY;
            moveDirection = -1f;
        }
        else if (position.y <= lowestY)
        {
            position.y = lowestY;
            moveDirection = 1f;
        }

        transform.position = position;
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Yhdestä laukauksesta saa vain yhden pisteen
        if (HitTarget)
        {
            return;
        }

        HitTarget = true;
        hits = hits + 1;

        // Kohta, jossa pallo koskettaa maalia
        Vector2 hitPoint = box.ClosestPoint(collision.transform.position);
        bool extraLife = logic.addScore(IsCenter(hitPoint), hitPoint);

        BallScript ball = collision.GetComponent<BallScript>();
        if (ball != null)
        {
            ball.Effects.Hit(hitPoint);

            string reward = ball.PowerUps.OnTargetHit(logic.Streak);
            if (reward != "")
            {
                logic.ShowPopup(reward, true, hitPoint + Vector2.down * 6f);
            }

            if (extraLife || reward != "")
            {
                ball.Effects.PowerUp();
            }
        }
    }

    // Kutsutaan, kun laukaus on päättynyt eli pallo on osunut reunaan
    public void DeleteHealthIfNotHitTarget()
    {
        if (HitTarget)
        {
            MoveToRandomPosition();
            UpdateMovement();
            UpdateObstacle();
        }
        else
        {
            logic.deleteHealthScore();
        }

        HitTarget = false;
    }

    private bool IsCenter(Vector2 hitPoint)
    {
        float distanceFromCenter = Mathf.Abs(transform.InverseTransformPoint(hitPoint).y - box.offset.y);
        return distanceFromCenter <= box.size.y * centerSize / 2f;
    }

    // Piirtää keskialueen maalin päälle; maalin reunaviivat jäävät näkyviin
    private void CreateCenterMark()
    {
        Texture2D texture = new Texture2D(1, 1);
        texture.SetPixel(0, 0, Color.white);
        texture.Apply();

        GameObject mark = new GameObject("Center Mark");
        mark.transform.SetParent(transform, false);
        mark.transform.localPosition = box.offset;
        mark.transform.localScale = new Vector3(box.size.x * 0.8f, box.size.y * centerSize, 1f);

        SpriteRenderer targetRenderer = GetComponent<SpriteRenderer>();
        SpriteRenderer markRenderer = mark.AddComponent<SpriteRenderer>();
        markRenderer.sprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
        markRenderer.color = centerColor;

        if (targetRenderer != null)
        {
            markRenderer.sharedMaterial = targetRenderer.sharedMaterial;
            markRenderer.sortingLayerID = targetRenderer.sortingLayerID;
            markRenderer.sortingOrder = targetRenderer.sortingOrder + 1;
        }
    }

    private void MoveToRandomPosition()
    {
        Vector3 oldPosition = transform.position;
        Vector3 newPosition = oldPosition;

        // Arvotaan uusi paikka, kunnes se on riittävän kaukana vanhasta
        for (int i = 0; i < 20; i++)
        {
            newPosition = new Vector3(
                Random.Range(minPosition.x, maxPosition.x),
                Random.Range(minPosition.y, maxPosition.y),
                oldPosition.z);

            if (Vector2.Distance(oldPosition, newPosition) >= minMoveDistance)
            {
                break;
            }
        }

        transform.position = newPosition;
    }

    // Arpoo, tuleeko pallon ja maalin väliin seinä, ja missä ja kuinka korkea se on.
    // Oletusrajoilla maaliin voi aina osua, myös kovimmassa tuulessa.
    private void UpdateObstacle()
    {
        int extraHits = hits - obstacleStartHits;
        if (extraHits < 0 || Random.value > obstacleChance)
        {
            obstacle.Hide();
            return;
        }

        float maxX = Mathf.Max(obstacleMinX, transform.position.x - obstacleTargetGap);
        float highestTop = Mathf.Min(obstacleStartHighestTop + extraHits, obstacleHighestTop);
        obstacle.Show(Random.Range(obstacleMinX, maxX), Random.Range(obstacleLowestTop, highestTop));
    }

    // Päivittää nopeuden osumien mukaan ja liikealueen uuden paikan ympärille
    private void UpdateMovement()
    {
        int extraHits = hits - movingStartHits;
        if (extraHits < 0)
        {
            return;
        }

        moveSpeed = Mathf.Min(startMoveSpeed + extraHits * speedPerHit, maxMoveSpeed);
        lowestY = Mathf.Max(transform.position.y - moveRange, minPosition.y);
        highestY = Mathf.Min(transform.position.y + moveRange, maxPosition.y);
    }
}
