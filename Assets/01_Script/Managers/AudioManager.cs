using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class AudioManager : MonoBehaviour
{
    /* ──────────── Inspector ──────────── */
    [Header("Sources")]
    [SerializeField] AudioSource bgmSource;          // BGM 전용
    [SerializeField] GameObject  sfxPrefab;         // 빈 AudioSource 프리팹
    [SerializeField] Transform   sfxContainer;      // 풀 부모
    [SerializeField] int         prewarmCount = 8;  // 초기 풀 크기

    [Header("Clips (Resources)")]
    [SerializeField] AudioClip[] clips;             // Resources 폴더의 모든 클립

    /* ──────────── 내부 상태 ──────────── */
    public static AudioManager I { get; private set; }
    readonly Dictionary<string, AudioClip> clipMap = new();
    readonly Queue<AudioSource>            pool    = new();

    const string KEY_MUTE_BGM = "MuteBgm";
    const string KEY_MUTE_SFX = "MuteSfx";

    bool muteBgm, muteSfx;
    string currentBgmKey;

    /* ──────────── LifeCycle ──────────── */
    void Awake()
    {
        if (I != null) { Destroy(gameObject); return; }
        I = this;                   // 단일-씬, DontDestroyOnLoad 불필요

        CacheClips();
        BuildPool();
        LoadPrefs();
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause)
        {
            AudioListener.pause = true;
        }
        else
        {
            AudioListener.pause = false;
        }
    }

    /* ──────────── 초기화 메서드 ──────────── */
    void CacheClips()
    {
        foreach (var c in clips) if (!clipMap.ContainsKey(c.name))
            clipMap.Add(c.name, c);
    }

    void BuildPool()
    {
        for (int i = 0; i < prewarmCount; i++) SpawnSrc();
    }

    void SpawnSrc()
    {
        var go  = Instantiate(sfxPrefab, sfxContainer);
        go.name = $"SFX_{pool.Count}";
        pool.Enqueue(go.GetComponent<AudioSource>());
    }

    /* ──────────── 클립 조회 ──────────── */
    AudioClip Clip(string key)
    {
        if (clipMap.TryGetValue(key, out var c)) return c;
        Debug.LogWarning($"[Audio] Clip not found: {key}");
        return null;
    }

    /* ──────────── BGM ──────────── */
    public static void PlayBgm(string key)
    {
        if (I == null || I.muteBgm) return;
        if (key == I.currentBgmKey && I.bgmSource.isPlaying) return;

        var c = I.Clip(key);
        if (c == null) return;

        I.bgmSource.clip = c;
        I.bgmSource.loop = true;
        I.bgmSource.Play();
        I.currentBgmKey = key;
    }

    public static void StopBgm() { if (I) I.bgmSource.Stop(); }

    public static void PlaySounds(bool value)
    {
        if (value == true)
        {
            if (I)
            {
                I.bgmSource.Pause();
                I.muteSfx = true;
            }
        }
        else
        {
            if (I)
            {
                I.bgmSource.Play();
                I.muteSfx = false;
            }
        }
    }

    /* ──────────── SFX ──────────── */
    static AudioSource GetSrc()
    {
        if (I.pool.Count == 0) I.SpawnSrc();
        return I.pool.Dequeue();
    }

    static IEnumerator ReturnSrc(AudioSource src)
    {
        yield return new WaitWhile(() => src.isPlaying);
        I.pool.Enqueue(src);
    }

    public static void PlaySfx(string key)
    {
        if (I == null || I.muteSfx) return;
        var c = I.Clip(key);
        if (c == null) return;

        var src = GetSrc();
        src.clip = c;
        src.loop = false;
        src.Play();
        I.StartCoroutine(ReturnSrc(src));
    }

    public static void PlayRandom(IReadOnlyList<string> keys)
    {
        if (keys == null || keys.Count == 0) return;
        PlaySfx(keys[Random.Range(0, keys.Count)]);
    }

    /* ──────────── 루프 SFX ──────────── */
    public static AudioSource PlayLoop(string key)
    {
        if (I == null || I.muteSfx) return null;
        var c = I.Clip(key);
        if (c == null) return null;

        var src = GetSrc();
        src.clip = c;
        src.loop = true;
        src.Play();
        return src;
    }

    public static void StopLoop(AudioSource src)
    {
        if (src == null) return;
        src.Stop();
        src.loop = false;
        I.StartCoroutine(ReturnSrc(src));
    }

    /* ──────────── Mute 토글 & 저장 ──────────── */
    public void ToggleBgmMute(bool onOff)
    {
        muteBgm = onOff;
        bgmSource.mute = muteBgm;
        if (!muteBgm && !bgmSource.isPlaying && bgmSource.clip != null)
            bgmSource.Play();
        PlayerPrefs.SetInt(KEY_MUTE_BGM, muteBgm ? 1 : 0);
        PlayerPrefs.Save();
        //if (muteBgm) bgmSource.Stop();
    }

    public void ToggleSfxMute(bool onOff)
    {
        muteSfx = onOff;
        //PlayerPrefs.SetInt(KEY_MUTE_SFX, muteSfx ? 1 : 0);
        //PlayerPrefs.Save();
    }

    void LoadPrefs()
    {
        muteBgm = PlayerPrefs.GetInt(KEY_MUTE_BGM, 0) == 1;
        muteSfx = PlayerPrefs.GetInt(KEY_MUTE_SFX, 0) == 1;
        bgmSource.mute = muteBgm;
    }
}
