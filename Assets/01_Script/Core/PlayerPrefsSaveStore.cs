using UnityEngine;

public sealed class PlayerPrefsSaveStore : ISaveStore
{
    public int GetInt(string key, int defaultValue)
    {
        return PlayerPrefs.GetInt(key, defaultValue);
    }

    public void SetInt(string key, int value)
    {
        PlayerPrefs.SetInt(key, value);
    }

    public void Save()
    { 
        PlayerPrefs.Save();
    }
}
