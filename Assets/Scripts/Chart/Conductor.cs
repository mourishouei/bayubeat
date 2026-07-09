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

    /// <summary>曲が終わった瞬間に発火（リザルト表示などに使える）</summary>
    public event System.Action OnSongFinished;

    [Tooltip("途中終了(endTime指定)のとき、何秒かけてフェードアウトするか")]
    public float fadeOutSeconds = 1.5f;

    [Tooltip("再生を予約するときの先読み秒数。初回再生のロード遅延やバッファ切替を吸収する余裕。\n" +
             "小さすぎると初回にズレが残り、大きいと曲開始が僅かに待たされる。0.1(100ms)前後が目安。")]
    public double scheduleLead = 0.1;

    private AudioSource audioSource;
    private double dspSongStartTime; // 曲を鳴らし始めた瞬間のdspTime
    private double playEndTime;      // この秒数で曲を終える（0なら最後まで）
    private float baseVolume = 1f;   // フェード前の音量
    private bool finishedNotified;   // OnSongFinishedの二重発火防止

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
    public void Play(AudioClip clip) => Play(clip, 0.0);

    /// <summary>
    /// 指定の曲を頭から再生する。endTimeを指定(>0)すると、
    /// その秒数でフェードアウトして曲を終える（「1番まで」用）。
    /// </summary>
    public void Play(AudioClip clip, double endTime)
    {
        playEndTime = endTime;
        finishedNotified = false;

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

        // クリップの音声データを確実にメモリへ載せる。
        // Decompress on Load / Preload無効だと初回Play()でデコード遅延が出て、
        // 時計だけ先に進み音が遅れる（＝ノーツが音より早くズレる）原因になる。
        if (audioSource.clip.loadState != AudioDataLoadState.Loaded)
        {
            audioSource.clip.LoadAudioData();
        }

        baseVolume = audioSource.volume;

        // ▼ 「今から鳴らせ」ではなく「少し先のdspTimeに鳴らせ」と予約する。
        //   audioSource.Play()は呼んだ瞬間に鳴らず、初回は特に起動ラグがある。
        //   その状態で時計の頭をnowに固定すると、音が遅れて始まりノーツが音より早くズレる。
        //   PlayScheduledなら指定したdspTimeちょうどに音が始まるので、
        //   時計の基準(dspSongStartTime)をその予約時刻に合わせれば cold/warm どちらでも一致する。
        //   予約が来るまでの間 SongPosition は負(-scheduleLead〜0)になるが、
        //   その間はノーツも判定も動かないだけで問題ない。
        dspSongStartTime = AudioSettings.dspTime + scheduleLead;
        audioSource.PlayScheduled(dspSongStartTime);
        IsPlaying = true;
        SongPosition = -scheduleLead;

        Debug.Log($"[Conductor] ▶ 再生開始: clip={audioSource.clip.name}, volume={audioSource.volume}, mute={audioSource.mute}" +
                  (playEndTime > 0 ? $", {playEndTime:F1}秒で終了予定" : ""));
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

        // ▼ 途中終了(endTime指定)：残り時間に応じてフェードアウトし、時間が来たら止める
        if (playEndTime > 0)
        {
            double remain = playEndTime - SongPosition;
            if (remain <= 0)
            {
                FinishSong();
                return;
            }
            if (remain < fadeOutSeconds)
            {
                audioSource.volume = baseVolume * (float)(remain / fadeOutSeconds);
            }
        }

        // 曲が最後まで鳴り終わったら停止扱いにする
        if (!audioSource.isPlaying && SongPosition > 0.1)
        {
            FinishSong();
        }
    }

    /// <summary>曲の終わり処理（自然終了・途中終了の両方から呼ばれる）。</summary>
    void FinishSong()
    {
        audioSource.Stop();
        audioSource.volume = baseVolume; // 次回のために音量を戻す
        IsPlaying = false;

        if (!finishedNotified)
        {
            finishedNotified = true;
            Debug.Log("[Conductor] ■ 曲終了");
            OnSongFinished?.Invoke();
        }
    }
}
