using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class LogicScript : MonoBehaviour
{
    private const string BestScoreKey = "BestScore";

    public int playerScore;
    public int HealthScore = 5;
    public Text scoreText;
    public Text HealthscoreText;
    public GameObject gameOverScreen;
    public bool ballAlive = true;

    [Header("Pisteet")]
    public int edgePoints = 1;    // Osuma maalin reunaan
    public int centerPoints = 2;  // Osuma maalin keskelle
    public int maxMultiplier = 5; // Suurin kerroin

    [Header("Palkinnot")]
    public int hitsForSpecialBall = 3;  // Peräkkäiset osumat, joista saa erikoispallon
    public int centersForExtraLife = 5; // Peräkkäiset keskiosumat, joista saa lisäelämän
    public int fullHealthBonus = 10;    // Pisteet lisäelämän sijaan, jos elämät ovat täynnä

    // Onko erikoispallo ansaittu ja käyttämättä
    public bool SpecialReady { get; private set; }

    // Peräkkäiset osumat; huti nollaa
    public int Streak { get; private set; }

    // Osumien määrä tässä pelissä
    public int Hits { get; private set; }

    private int multiplier = 1; // Seuraavan osuman kerroin
    private int hitStreak = 0;    // Osumat kohti seuraavaa erikoispalloa
    private int centerStreak = 0; // Peräkkäiset keskiosumat
    private int maxHealth;
    private int bestScore;
    private Text bestScoreText;
    private Text comboText;
    private Text specialText;
    private Text centerText;
    private bool newBest = false; // Rikottiinko ennätys tässä pelissä
    private GameMenu menu;
    private Image[] hearts;

    // Onko aloitusvalikko tai tauko näkyvissä
    public bool IsPaused
    {
        get { return menu != null && menu.IsOpen; }
    }

    private void Start()
    {
        bestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        maxHealth = HealthScore;

        // Suuretkin pisteet mahtuvat näkyviin
        scoreText.horizontalOverflow = HorizontalWrapMode.Overflow;

        // Varjo pitää tekstit luettavina maisemaa vasten; pienet tekstit ovat tämän kopioita
        AddShadow(scoreText);
        foreach (Text text in gameOverScreen.GetComponentsInChildren<Text>(true))
        {
            // Napin teksti on jo tumma vaalealla pohjalla
            if (text.GetComponentInParent<Button>(true) == null)
            {
                AddShadow(text);
            }
        }

        CreateHearts();
        bestScoreText = CreateSmallText("Best Score", 0f);
        comboText = CreateSmallText("Combo", 60f);
        comboText.color = new Color(1f, 0.85f, 0.1f);
        specialText = CreateSmallText("Special Ball Progress", 120f);
        specialText.fontSize = 36;
        centerText = CreateSmallText("Extra Life Progress", 170f);
        centerText.fontSize = 36;
        UpdateBestScoreText();
        UpdateComboText();
        UpdateRewardTexts();

        menu = gameObject.AddComponent<GameMenu>();
        menu.Setup(this, scoreText.font, bestScore);
    }

    private void Update()
    {
        if (ballAlive && HealthScore <= 0)
        {
            gameOver();
        }
    }

    // center: osuiko pallo maalin keskelle, position: osumakohta pelimaailmassa
    // Palauttaa true, jos osumasta sai lisäelämän (tai bonuspisteet täysillä elämillä)
    public bool addScore(bool center, Vector3 position)
    {
        int points = (center ? centerPoints : edgePoints) * multiplier;
        playerScore = playerScore + points;
        Hits = Hits + 1;
        Streak = Streak + 1;
        ShowPopup("+" + points, center, position);
        bool extraLife = UpdateRewards(center, position);
        scoreText.text = playerScore.ToString();

        // Peräkkäiset osumat kasvattavat kerrointa
        multiplier = Mathf.Min(multiplier + 1, maxMultiplier);
        UpdateComboText();

        if (playerScore > bestScore)
        {
            // Uusi ennätys tallennetaan heti, joten se säilyy, vaikka peli suljettaisiin kesken
            bestScore = playerScore;
            newBest = true;
            PlayerPrefs.SetInt(BestScoreKey, bestScore);
            PlayerPrefs.Save();
            UpdateBestScoreText();
        }

        return extraLife;
    }

    // Laskee osumasarjat ja antaa niistä palkinnot
    private bool UpdateRewards(bool center, Vector3 position)
    {
        // Uutta erikoispalloa kerätään vasta, kun edellinen on käytetty
        if (!SpecialReady)
        {
            hitStreak = hitStreak + 1;
            if (hitStreak >= hitsForSpecialBall)
            {
                hitStreak = 0;
                SpecialReady = true;
            }
        }

        bool extraLife = false;
        centerStreak = center ? centerStreak + 1 : 0;
        if (centerStreak >= centersForExtraLife)
        {
            centerStreak = 0;
            extraLife = true;
            Vector3 popupPosition = position + Vector3.up * 6f;

            if (HealthScore < maxHealth)
            {
                HealthScore = HealthScore + 1;
                HealthscoreText.text = HealthScore.ToString();
                UpdateHearts();
                ShowPopup("+1 LIFE", true, popupPosition);
            }
            else
            {
                playerScore = playerScore + fullHealthBonus;
                ShowPopup("BONUS +" + fullHealthBonus, true, popupPosition);
            }
        }

        UpdateRewardTexts();
        return extraLife;
    }

    // Kutsutaan, kun erikoispallo laukaistaan
    public void UseSpecialBall()
    {
        SpecialReady = false;
        UpdateRewardTexts();
    }

    private void UpdateRewardTexts()
    {
        specialText.text = SpecialReady
            ? "SPECIAL BALL READY"
            : "SPECIAL BALL " + hitStreak + "/" + hitsForSpecialBall;
        centerText.text = centerStreak > 0
            ? "EXTRA LIFE " + centerStreak + "/" + centersForExtraLife
            : "";
    }

    public void deleteHealthScore()
    {
        HealthScore = HealthScore - 1;
        HealthscoreText.text = HealthScore.ToString();
        UpdateHearts();

        // Huti nollaa kertoimen ja sarjat, mutta jo ansaittu erikoispallo säilyy
        multiplier = 1;
        Streak = 0;
        hitStreak = 0;
        centerStreak = 0;
        UpdateRewardTexts();
        UpdateComboText();
    }

    public void restartGame()
    {
        // Uusi peli alkaa suoraan ilman aloitusvalikkoa
        GameMenu.StartImmediately = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void gameOver()
    {
        ballAlive = false;
        gameOverScreen.SetActive(true);
        menu.ShowResult(playerScore, bestScore, newBest);
    }

    // Nollaa ennätyksen: LogicManager-objektin LogicScript-komponentin valikko (kolme pistettä)
    [ContextMenu("Nollaa paras tulos")]
    private void ResetBestScore()
    {
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.Save();
        bestScore = 0;
        UpdateBestScoreText();
    }

    private static void AddShadow(Text text)
    {
        Shadow shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.07f, 0.1f, 0.13f, 0.9f);
        shadow.effectDistance = new Vector2(3f, -3f);
    }

    // Korvaa elämien numeron sydämillä oikeassa yläkulmassa
    private void CreateHearts()
    {
        Texture2D texture = SceneArt.LoadTexture("Heart");
        if (texture == null)
        {
            return; // Numero jää näkyviin
        }

        Sprite sprite = SceneArt.MakeSprite(texture, 100f);
        hearts = new Image[HealthScore];
        for (int i = 0; i < hearts.Length; i++)
        {
            GameObject heartObject = new GameObject("Heart", typeof(RectTransform));
            heartObject.transform.SetParent(scoreText.transform.parent, false);

            Image heart = heartObject.AddComponent<Image>();
            heart.sprite = sprite;
            heart.raycastTarget = false;

            RectTransform rect = heart.rectTransform;
            rect.anchorMin = Vector2.one;
            rect.anchorMax = Vector2.one;
            rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(64f, 64f);
            rect.anchoredPosition = new Vector2(-60f - 72f * (hearts.Length - 1 - i), -56f);
            hearts[i] = heart;
        }

        HealthscoreText.gameObject.SetActive(false);
    }

    private void UpdateHearts()
    {
        if (hearts == null)
        {
            return;
        }

        // Menetetyt sydämet tummuvat vasemmalta alkaen
        for (int i = 0; i < hearts.Length; i++)
        {
            bool lost = i < hearts.Length - HealthScore;
            hearts[i].color = lost ? new Color(0f, 0f, 0f, 0.4f) : Color.white;
        }
    }

    // Tekee pistelaskurista pienemmän kopion sen alapuolelle
    private Text CreateSmallText(string objectName, float distanceDown)
    {
        Text smallText = Instantiate(scoreText, scoreText.transform.parent);
        smallText.name = objectName;
        smallText.fontSize = 48;

        RectTransform scoreRect = scoreText.rectTransform;
        RectTransform smallRect = smallText.rectTransform;
        smallRect.pivot = new Vector2(0f, 1f);
        smallRect.sizeDelta = new Vector2(500f, 70f);
        smallRect.anchoredPosition =
            scoreRect.anchoredPosition - scoreRect.sizeDelta / 2f + Vector2.down * distanceDown;
        return smallText;
    }

    // Näyttää saadut pisteet osumakohdassa: keltainen = keskelle, valkoinen = reunaan
    public void ShowPopup(string message, bool center, Vector3 position)
    {
        Text popupText = Instantiate(scoreText, scoreText.transform.parent);
        popupText.name = "Score Popup";
        popupText.text = message;
        popupText.fontSize = center ? 90 : 64;
        popupText.color = center ? new Color(1f, 0.85f, 0.1f) : Color.white;
        popupText.alignment = TextAnchor.MiddleCenter;
        popupText.gameObject.AddComponent<ScorePopup>().Setup(popupText, position);
    }

    private void UpdateComboText()
    {
        // Kerroin näkyy vasta, kun siitä on hyötyä
        comboText.text = multiplier > 1 ? "COMBO x" + multiplier : "";
    }

    private void UpdateBestScoreText()
    {
        if (bestScoreText != null)
        {
            bestScoreText.text = "BEST " + bestScore;
        }
    }
}
