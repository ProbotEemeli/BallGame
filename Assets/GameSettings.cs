using UnityEngine;

// Pelaajan ääniasetukset, jotka säilyvät pelikertojen välillä
public static class GameSettings
{
    private const string MusicKey = "MusicVolume";
    private const string SoundKey = "SoundVolume";

    public static float MusicVolume
    {
        get { return PlayerPrefs.GetFloat(MusicKey, 0.5f); }
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); }
    }

    public static float SoundVolume
    {
        get { return PlayerPrefs.GetFloat(SoundKey, 1f); }
        set { PlayerPrefs.SetFloat(SoundKey, Mathf.Clamp01(value)); }
    }
}
