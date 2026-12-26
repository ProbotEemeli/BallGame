using UnityEngine;

// Pelin maisema: tausta, pilvet, maa, pallon teline sekä maalin kuva ja tolppa.
// BallScript lisää tämän itse pelin alkaessa, joten sceneen ei tarvitse lisätä mitään.
// Kuvat ovat kansiossa Assets/Resources/Art, ja ne voi korvata samannimisillä tiedostoilla.
public class SceneArt : MonoBehaviour
{
    private const float GroundY = -27f;       // Tolpan alapää, jää maan taakse
    private const float PoleWidth = 1.4f;
    private const float CloudEdge = 75f;      // Pilvi siirtyy tämän jälkeen toiselle reunalle
    private const float ViewHalfHeight = 30f; // Kameran koko 16:9-näytöllä
    private const float ViewAspect = 16f / 9f;

    private Material material;
    private int sortingLayer = 0;

    private Transform target;
    private float targetHalfHeight;
    private Transform pole;

    private Wind wind;
    private Transform[] clouds;
    private readonly float[] cloudSpeeds = { 1.2f, 0.7f, 0.95f };

    void Awake()
    {
        SpriteRenderer ballRenderer = GetComponent<SpriteRenderer>();
        if (ballRenderer != null)
        {
            material = ballRenderer.sharedMaterial;
            sortingLayer = ballRenderer.sortingLayerID;
        }

        // Piirtojärjestys: pallo ja maali ovat tasolla 0
        float scale = FitToScreen();
        CreateSprite("Background", new Vector2(0f, 32f * scale - 32f), new Vector2(128f, 64f) * scale, -10);
        CreateSprite("Ground", new Vector2(0f, -28f), new Vector2(128f * scale, 10f), 5);

        clouds = new Transform[]
        {
            CreateSprite("Cloud", new Vector2(-34f, 21f), new Vector2(20f, 9.5f), -9),
            CreateSprite("Cloud", new Vector2(4f, 15f), new Vector2(15f, 7.1f), -9),
            CreateSprite("Cloud", new Vector2(33f, 23f), new Vector2(18f, 8.5f), -9)
        };
    }

    // Sovittaa näkymän eri muotoisille näytöille: koko pelialue näkyy aina.
    // Palauttaa, kuinka paljon taustaa pitää suurentaa, jotta se peittää ruudun.
    private static float FitToScreen()
    {
        Camera view = Camera.main;
        if (view == null)
        {
            return 1f;
        }

        // Kapealla näytöllä kamera loittonee, mutta maa pysyy ruudun alareunassa
        float halfHeight = ViewHalfHeight * Mathf.Max(1f, ViewAspect / view.aspect);
        view.orthographicSize = halfHeight;
        Vector3 position = view.transform.position;
        position.y = halfHeight - ViewHalfHeight;
        view.transform.position = position;

        // Kahden yksikön vara kameran tärähdykselle
        float neededWidth = (halfHeight * view.aspect + 2f) / 64f;
        float neededHeight = (2f * halfHeight + 4f) / 64f;
        return Mathf.Max(1f, neededWidth, neededHeight);
    }

    // startPosition: pallon lähtöpaikka, sceneWind: tuuli, joka liikuttaa pilviä
    public void Setup(Vector3 startPosition, Wind sceneWind)
    {
        wind = sceneWind;
        CreateSprite("Stand", new Vector2(startPosition.x, startPosition.y - 4.9f), new Vector2(9f, 6f), -2);

        TargetHit targetHit = FindFirstObjectByType<TargetHit>();
        if (targetHit == null)
        {
            return;
        }

        target = targetHit.transform;
        BoxCollider2D box = targetHit.GetComponent<BoxCollider2D>();
        targetHalfHeight = box.size.y * target.lossyScale.y / 2f;

        // Vaihdetaan maalin kuva; törmäysalue pysyy samana
        Texture2D texture = LoadTexture("Target");
        SpriteRenderer targetRenderer = targetHit.GetComponent<SpriteRenderer>();
        if (texture != null && targetRenderer != null)
        {
            targetRenderer.sprite = MakeSprite(texture, texture.height / box.size.y);
        }

        pole = CreateSprite("Pole", Vector2.zero, Vector2.one, -3);
        UpdatePole();
    }

    void Update()
    {
        // Pilvet liikkuvat myös valikoissa, joten käytetään pysähtymätöntä aikaa
        float windSpeed = wind != null ? wind.VisibleLevel * 0.8f : 0f;
        for (int i = 0; i < clouds.Length; i++)
        {
            Vector3 position = clouds[i].position;
            position.x += (cloudSpeeds[i] + windSpeed) * Time.unscaledDeltaTime;
            if (position.x > CloudEdge)
            {
                position.x = -CloudEdge;
            }
            else if (position.x < -CloudEdge)
            {
                position.x = CloudEdge;
            }
            clouds[i].position = position;
        }
    }

    void LateUpdate()
    {
        UpdatePole();
    }

    // Venyttää tolpan maasta maalin alareunaan
    private void UpdatePole()
    {
        if (pole == null || target == null)
        {
            return;
        }

        float top = target.position.y - targetHalfHeight + 0.3f;
        pole.position = new Vector3(target.position.x, (GroundY + top) / 2f, 0f);
        SetSize(pole, new Vector2(PoleWidth, top - GroundY));
    }

    // Luo kuvan, jonka koko annetaan pelimaailman yksikköinä
    private Transform CreateSprite(string artName, Vector2 position, Vector2 size, int order)
    {
        GameObject artObject = new GameObject("Art " + artName);
        artObject.transform.position = position;

        Texture2D texture = LoadTexture(artName);
        if (texture == null)
        {
            return artObject.transform;
        }

        SpriteRenderer artRenderer = artObject.AddComponent<SpriteRenderer>();
        artRenderer.sprite = MakeSprite(texture, 100f);
        artRenderer.sortingLayerID = sortingLayer;
        artRenderer.sortingOrder = order;
        if (material != null)
        {
            artRenderer.sharedMaterial = material;
        }

        SetSize(artObject.transform, size);
        return artObject.transform;
    }

    private static void SetSize(Transform artTransform, Vector2 size)
    {
        SpriteRenderer artRenderer = artTransform.GetComponent<SpriteRenderer>();
        if (artRenderer != null)
        {
            Vector2 spriteSize = artRenderer.sprite.bounds.size;
            artTransform.localScale = new Vector3(size.x / spriteSize.x, size.y / spriteSize.y, 1f);
        }
    }

    public static Sprite MakeSprite(Texture2D texture, float pixelsPerUnit)
    {
        return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), pixelsPerUnit, 0, SpriteMeshType.FullRect);
    }

    public static Texture2D LoadTexture(string artName)
    {
        Texture2D texture = Resources.Load<Texture2D>("Art/" + artName);
        if (texture == null)
        {
            Debug.LogWarning("Kuvaa ei löytynyt: Assets/Resources/Art/" + artName);
        }
        return texture;
    }
}
