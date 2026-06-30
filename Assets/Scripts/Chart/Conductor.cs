using UnityEngine;

/// <summary>
/// 曲の再生と「いま曲の何秒目か」を管理する時計。
/// リズムゲームの命。Time.deltaTimeの足し算ではフレーム落ちでズレるため、
/// オーディオ機器の正確なクロック(AudioSettings.dspTime)を基準にする。
///
/// 録音(ChartRecorder)も再生(ChartPlayer)も、必ずこのSongPositionを見て同期する。
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class Conductor : MonoBehaviour
{
    public static Conductor Instance { get; private set; }

    [Tooltip("再生する曲。譜面(ChartData)側から差し込まれることが多い。")]
    public AudioClip music;

    [Tooltip("ゲーム開始と同時に曲を鳴らすか。ChartPlayer/ChartRecorderを使う場合はそちらが再生を指示するのでOFF推奨。")]
    public bool playOnStart = false;

    /// <summary>いま曲の何秒目か（曲の頭が0）。これが全ての基準時刻。</summary>
    public double SongPosition { get; private set; }

    /// <summary>曲が再生中か</summary>
    public bool IsPlaying { get; private set; }

    private AudioSource audioSource;
    private double dspSongStartTime; // 曲を鳴らし始めた瞬間のdspTime

    void Awake()
    {
        Instance = this;
        audioSource = GetComponent<AudioSource>();
        audioSource.playOnAwake = false;
    }

    void Start()
    {
        if (playOnStart)
        {
            Play(music);
        }
    }

    /// <summary>指定の曲を頭から再生し、時計を0から動かし始める。</summary>
    public void Play(AudioClip clip)
    {
        if (clip != null)
        {
            audioSource.clip = clip;
            music = clip;
        }
        if (audioSource.clip == null)
        {
            Debug.LogWarning("[Conductor] 再生する曲(AudioClip)が設定されていません。");
            return;
        }

        // dspTimeを基準に開始時刻を記録してから再生する
        dspSongStartTime = AudioSettings.dspTime;
        audioSource.Play();
        IsPlaying = true;
        SongPosition = 0.0;

        Debug.Log($"[Conductor] ▶ 再生開始: clip={audioSource.clip.name}, volume={audioSource.volume}, mute={audioSource.mute}");
    }

    public void Stop()
    {
        audioSource.Stop();
        IsPlaying = false;
    }

    void Update()
    {
        if (!IsPlaying) return;

        // 経過したdspTimeから、曲の頭を0とした現在位置を求める
        SongPosition = AudioSettings.dspTime - dspSongStartTime;

        // 曲が終わったら停止扱いにする
        if (!audioSource.isPlaying && SongPosition > 0.1)
        {
            IsPlaying = false;
        }
    }
}
