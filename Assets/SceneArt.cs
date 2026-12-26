using System.Collections.Generic;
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
    private const float TileWidth = 128f;     // Maisemakuvan leveys; kuvat jatkuvat saumattomasti
    private const float SceneBottom = -32f;

    // Maisemakerros, joka liikkuu kameran mukana sitä enemmän, mitä kauempana se on
    private class Layer
    {
        public Transform transform;
        public float follow; // 0 = paikallaan maailmassa, 1 = kulkee täysin kameran mukana
    }

    private Material material;
    private int sortingLayer = 0;

    private Transform target;
    private float targetHalfHeight;
    private Transform pole;

    private Wind wind;
    private Transform[] clouds;
    private Transform cloudLayer;
    private Transform skyLayer;
    private Transform view;
    private readonly List<Layer> layers = new List<Layer>();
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
        FitToScreen();
        view = Camera.main.transform;
        float skyWidth = 2f * Camera.main.orthographicSize * Camera.main.aspect + 10f;

        // Taivas, tähdet ja aurinko kulkevat kameran mukana vain sivusuunnassa
        skyLayer = new GameObject("Sky Layer").transform;
        CreateSprite("Sky", new Vector2(0f, 68f), new Vector2(skyWidth, 200f), -20, skyLayer);
        CreateSprite("Stars", new Vector2(0f, 125f), new Vector2(128f, 90f), -19, skyLayer);
        CreateSprite("Sun", new Vector2(11f, 3f), new Vector2(22f, 22f), -18, skyLayer);

        cloudLayer = new GameObject("Cloud Layer").transform;
        clouds = new Transform[]
        {
            CreateSprite("Cloud", new Vector2(-34f, 21f), new Vector2(20f, 9.5f), -16, cloudLayer),
            CreateSprite("Cloud", new Vector2(4f, 15f), new Vector2(15f, 7.1f), -16, cloudLayer),
            CreateSprite("Cloud", new Vector2(33f, 23f), new Vector2(18f, 8.5f), -16, cloudLayer)
        };

        CreateLayer("Background", 8f, SceneBottom, 0.85f, -15); // Vuoret
        CreateLayer("Hills", -4f, SceneBottom, 0.6f, -14);
        CreateLayer("NearHill", -18f, SceneBottom, 0.3f, -13);
        CreateLayer("Ground", -23f, -33f, 0f, 5);
    }

    // Kerros koostuu vierekkäisistä kopioista, joten se ei lopu kesken
    private void CreateLayer(string artName, float top, float bottom, float follow, int order)
    {
        Layer layer = new Layer();
        layer.transform = new GameObject("Layer " + artName).transform;
        layer.follow = follow;

        for (int i = -1; i <= 2; i++)
        {
            CreateSprite(artName, new Vector2(i * TileWidth, (top + bottom) / 2f),
                new Vector2(TileWidth, top - bottom), order, layer.transform);
        }

        layers.Add(layer);
    }

    // Sovittaa näkymän eri muotoisille näytöille: pelialue näkyy aina koko korkeudeltaan.
    // Kapealla näytöllä kamera loittonee, mutta maa pysyy ruudun alareunassa.
    private static void FitToScreen()
    {
        Camera camera = Camera.main;
        float halfHeight = ViewHalfHeight * Mathf.Max(1f, ViewAspect / camera.aspect);
        camera.orthographicSize = halfHeight;
        Vector3 position = camera.transform.position;
        position.y = halfHeight - ViewHalfHeight;
        camera.transform.position = position;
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
            Vector3 position = clouds[i].localPosition;
            position.x += (cloudSpeeds[i] + windSpeed) * Time.unscaledDeltaTime;
            if (position.x > CloudEdge)
            {
                position.x = -CloudEdge;
            }
            else if (position.x < -CloudEdge)
            {
                position.x = CloudEdge;
            }
            clouds[i].localPosition = position;
        }
    }

    void LateUpdate()
    {
        UpdatePole();
        UpdateLayers();
    }

    private void UpdateLayers()
    {
        float x = view.position.x;
        skyLayer.position = new Vector3(x, 0f, 0f);
        cloudLayer.position = new Vector3(x * 0.92f, 0f, 0f);

        foreach (Layer layer in layers)
        {
            // Kerros siirtyy kuvan leveyden verran, kun kopiot loppuisivat kesken
            float offset = Mathf.Repeat(x * (1f - layer.follow), TileWidth);
            layer.transform.position = new Vector3(x - offset, 0f, 0f);
        }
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
    private Transform CreateSprite(string artName, Vector2 position, Vector2 size, int order,
        Transform parent = null)
    {
        GameObject artObject = new GameObject("Art " + artName);
        artObject.transform.SetParent(parent, false);
        artObject.transform.localPosition = position;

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
