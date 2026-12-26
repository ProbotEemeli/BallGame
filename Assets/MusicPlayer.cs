using UnityEngine;

// Taustamusiikki. Säilyy, kun scene ladataan uudelleen, joten musiikki ei ala alusta joka pelissä.
// Musiikki on tiedostossa Assets/Resources/Sounds/Music.ogg.
public class MusicPlayer : MonoBehaviour
{
    private const float Loudness = 0.6f; // Pitää musiikin efektejä hiljaisempana

    private static MusicPlayer instance;
    private AudioSource audioSource;

    // GameMenu kutsuu tätä aina, kun scene alkaa
    public static void Play()
    {
        if (instance != null)
        {
            return;
        }

        AudioClip clip = Resources.Load<AudioClip>("Sounds/Music");
        if (clip == null)
        {
            Debug.LogWarning("Musiikkia ei löytynyt: Assets/Resources/Sounds/Music");
            return;
        }

        GameObject musicObject = new GameObject("Music Player");
        DontDestroyOnLoad(musicObject);
        instance = musicObject.AddComponent<MusicPlayer>();
        instance.audioSource = musicObject.AddComponent<AudioSource>();
        instance.audioSource.clip = clip;
        instance.audioSource.loop = true;
        instance.audioSource.spatialBlend = 0f;
        UpdateVolume();
        instance.audioSource.Play();
    }

    public static void UpdateVolume()
    {
        if (instance != null)
        {
            instance.audioSource.volume = GameSettings.MusicVolume * Loudness;
        }
    }
}
