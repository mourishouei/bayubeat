using UnityEngine;
using UnityEngine.InputSystem; // 再生中のオフセット微調整キー用
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 譜面(ChartData)を読み込み、曲に合わせてノーツを出現させる再生機。
/// Spawnerのランダム生成を置き換えるもの。
///
/// 肝は「先読み」：ノーツは出現してからアバターに届くまで travelTime かかる。
/// だから判定時刻ちょうどではなく、travelTime だけ早く出現させる。
///   出現条件: SongPosition >= note.time + offset - travelTime
/// travelTime = hitDistance / noteSpeed で、出すときに prog.speed を noteSpeed に合わせるので
/// 必ず判定時刻ぴったりにアバール面へ届く。
/// </summary>
public class ChartPlayer : MonoBehaviour
{
    [Header("開始前カウントダウン")]
    [Tooltip("PlaySceneのCountdownオブジェクト(CountdownController)を割り当てる。\n未設定なら従来どおり即再生する。")]
    public CountdownController countdown;

    [Header("再生する譜面")]
    public ChartData chart;

    [Header("出現させるプレハブ（NoteData.type のインデックスで選ぶ）")]
    public GameObject[] prefabs;

    [Header("グリッド設定（Spawnerと同じ。0=左上 … 8=右下）")]
    [Tooltip("グリッドの中心と基準方向。未設定ならこのオブジェクト自身。")]
    public Transform gridCenter;
    public float gridSpacingX = 1.5f;
    public float gridSpacingY = 1.5f;

    [Header("判定点と速度（先読み時間は自動計算）")]
    [Tooltip("ノーツが届くべき場所＝アバターが立つあたりに置いたTransform。\nここまでの距離と速度から先読み時間を自動で計算する。未設定ならHit Distanceを使う。")]
    public Transform hitPoint;

    [Tooltip("ノーツが前へ進む速さ。出現時にprog.speedへ設定される。")]
    public float noteSpeed = 5.0f;

    [Tooltip("hitPointを設定しない場合に使う、出現面から判定点までの距離（手動フォールバック）。")]
    public float hitDistance = 20f;

    [Header("レーン光（ノーツ出現時に軌道を一瞬光らせる）")]
    [Tooltip("ノーツが湧いた瞬間、そのレーンの通り道が淡く光ってスッと消える。\nどのレーンに来るかの予告になる。常設レールと違い画面を圧迫しない")]
    public bool flashLaneOnSpawn = true;
    [Tooltip("レーン光の色。アルファ＝明るさ。主役のノーツより控えめに")]
    public Color laneFlashColor = new Color(0.2f, 0.8f, 0.9f, 0.25f);
    [Tooltip("光が消えるまでの秒数")]
    public float laneFlashSeconds = 0.4f;

    [Header("タイミング調整（キャリブレーション）")]
    [Tooltip("再生中に ← → キーで chart.offset を微調整できるようにする。")]
    public bool enableLiveCalibration = true;
    [Tooltip("←→キー1回でずらす秒数")]
    public float offsetNudgeStep = 0.02f;

    private Vector3[] gridPositions;
    private Quaternion spawnRotation;
    private int nextNoteIndex = 0;

    // 出現面→判定点の「進行方向」距離。アバター・スポーン位置・速度から自動算出する。
    private float travelDistance;

    // 出現面から判定点まで届くのにかかる時間。速度はその場で読むので実行中に変えても追従する。
    private float TravelTime => (noteSpeed > 0.0001f) ? travelDistance / noteSpeed : 0f;

    void Awake()
    {
        CalculateGrid();
    }

    void Start()
    {
        if (chart != null)
        {
            chart.SortByTime(); // time順でないと先読み判定が破綻するので保険で並べ替え

            // カウントダウン中(数秒)のうちに曲データをメモリへ展開しておく。
            // GOの瞬間にデコード遅延が出て音だけ遅れ始める（＝ノーツが音より早くズレる）のを防ぐ。
            if (chart.music != null && chart.music.loadState != AudioDataLoadState.Loaded)
            {
                chart.music.LoadAudioData();
            }
        }

        // ▼ アバター(hitPoint)・スポーン位置・速度から先読み時間を自動計算
        travelDistance = ComputeTravelDistance();
        Debug.Log($"[ChartPlayer] 先読み自動計算: 距離={travelDistance:F2}m ÷ 速度={noteSpeed} = 先読み {TravelTime:F2}秒");

        // カウントダウンが終わってから曲を再生する。
        // 3-2-1の間は Conductor.Play() が呼ばれず SongPosition が0のままなので、
        // ノーツ出現も判定も自動で待機状態になる。
        if (countdown != null)
        {
            countdown.OnCountdownFinished += StartSong;
            countdown.Play(chart != null ? chart.bpm : 0f); // BPMを渡すと拍に同期する
        }
        else
        {
            StartSong(); // カウントダウン未設定なら従来どおり即再生（保険）
        }
    }

    /// <summary>Conductorに曲を渡して再生開始。カウントダウンのGOで呼ばれる。</summary>
    void StartSong()
    {
        // Conductorに曲を渡して再生してもらう。endTime指定があればそこでフェード終了（「1番まで」）
        if (Conductor.Instance != null && chart != null && chart.music != null)
        {
            Conductor.Instance.Play(chart.music, chart.endTime);
        }
    }

    /// <summary>
    /// 出現面から判定点(hitPoint)までの、ノーツ進行方向(center.forward)に沿った距離を求める。
    /// ノーツは前方向へ直進するので、判定点までの距離も同じ向きに投影して測るのが正しい。
    /// hitPointが未設定なら手動のhitDistanceを使う。
    /// </summary>
    float ComputeTravelDistance()
    {
        if (hitPoint == null) return hitDistance;

        Transform center = (gridCenter != null) ? gridCenter : transform;
        Vector3 toHit = hitPoint.position - center.position;
        return Mathf.Abs(Vector3.Dot(toHit, center.forward));
    }

    void Update()
    {
        if (chart == null || Conductor.Instance == null || !Conductor.Instance.IsPlaying) return;

        // 再生中のオフセット微調整（← 早く / → 遅く）と入力遅延補正（↑増 / ↓減）
        if (enableLiveCalibration && Keyboard.current != null)
        {
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame) AdjustOffset(+offsetNudgeStep);
            if (Keyboard.current.leftArrowKey.wasPressedThisFrame) AdjustOffset(-offsetNudgeStep);
            if (Keyboard.current.upArrowKey.wasPressedThisFrame) AdjustInputLatency(+offsetNudgeStep);
            if (Keyboard.current.downArrowKey.wasPressedThisFrame) AdjustInputLatency(-offsetNudgeStep);
        }

        if (prefabs == null || prefabs.Length == 0) return;

        double songPos = Conductor.Instance.SongPosition;

        // まだ出していないノーツのうち、出現時刻が来たものを順に出す
        while (nextNoteIndex < chart.notes.Count)
        {
            NoteData note = chart.notes[nextNoteIndex];

            // 曲の終了秒より後のノーツは出さない（「1番まで」対応）
            if (chart.endTime > 0f && note.time + chart.offset > chart.endTime)
            {
                nextNoteIndex++;
                continue;
            }

            double spawnTime = note.time + chart.offset - TravelTime;

            if (songPos < spawnTime) break; // この先はまだ時刻が来ていない

            SpawnNote(note);
            nextNoteIndex++;
        }
    }

    /// <summary>
    /// chart.offset を増減してノーツ全体のタイミングをずらす。
    /// プラス＝ノーツを遅らせる（音が先なら＝右キーで合う）。マイナス＝早める。
    /// エディタ実行中なら値を譜面アセットに保存する。
    /// </summary>
    void AdjustOffset(float delta)
    {
        chart.offset += delta;
        Debug.Log($"[ChartPlayer] offset = {chart.offset:F3}s （→で遅らせ / ←で早める）");
#if UNITY_EDITOR
        EditorUtility.SetDirty(chart);
#endif
    }

    /// <summary>
    /// mocopiの入力遅延補正(ScoreManager.inputLatency)を再生中に増減する。
    /// mocopiが遅れて届くほど値を大きく（↑）する。0未満にはしない。
    /// ※ScoreManagerはシーンオブジェクトなので値はディスク保存されない。
    /// 　良い値が見つかったら、Play停止後にInspectorへ手入力して固定する。
    /// </summary>
    void AdjustInputLatency(float delta)
    {
        if (ScoreManager.Instance == null) return;
        ScoreManager.Instance.inputLatency = Mathf.Max(0f, ScoreManager.Instance.inputLatency + delta);
        Debug.Log($"[ChartPlayer] inputLatency = {ScoreManager.Instance.inputLatency:F3}s （↑増/↓減：mocopiが遅いほど増やす）");
    }

    // 画面に現在のoffset・入力遅延補正と操作方法を出す（キャリブレーション用）
    private GUIStyle calibStyle;
    void OnGUI()
    {
        if (!enableLiveCalibration) return;
        if (Conductor.Instance == null || !Conductor.Instance.IsPlaying) return;

        if (calibStyle == null)
        {
            calibStyle = new GUIStyle { fontSize = 40, fontStyle = FontStyle.Bold };
            calibStyle.normal.textColor = Color.cyan;
        }
        float latency = (ScoreManager.Instance != null) ? ScoreManager.Instance.inputLatency : 0f;
        GUI.Label(new Rect(30, 200, 1400, 60),
            $"OFFSET: {chart.offset:F3}s [←早く/→遅く]   入力遅延: {latency:F3}s [↑増/↓減]", calibStyle);
    }

    void SpawnNote(NoteData note)
    {
        int laneIndex = Mathf.Clamp(note.lane, 0, gridPositions.Length - 1);
        int typeIndex = Mathf.Clamp(note.type, 0, prefabs.Length - 1);

        GameObject obj = Instantiate(prefabs[typeIndex], gridPositions[laneIndex], spawnRotation);

        // レーン光：これから通る軌道を一瞬照らして「どのレーンに来るか」を予告する
        if (flashLaneOnSpawn)
        {
            Vector3 dir = spawnRotation * Vector3.forward;
            LaneFlash.Spawn(gridPositions[laneIndex], dir, travelDistance, laneFlashColor, laneFlashSeconds);
        }

        // 速度を譜面再生用に固定して、judgmentにぴったり届くようにする
        prog mover = obj.GetComponent<prog>();
        if (mover != null)
        {
            mover.speed = noteSpeed;
        }

        // 判定時刻を書き込む。HitDetectorがこれを見てPERFECT/GREAT/GOODを決める
        NoteInfo info = obj.GetComponent<NoteInfo>();
        if (info == null)
        {
            info = obj.AddComponent<NoteInfo>();
        }
        info.targetTime = note.time + chart.offset;
    }

    /// <summary>3x3グリッドの9つの出現位置を計算する（Spawnerと同一ロジック）。</summary>
    void CalculateGrid()
    {
        Transform center = (gridCenter != null) ? gridCenter : transform;
        gridPositions = new Vector3[9];
        spawnRotation = center.rotation;
        int index = 0;

        for (int y = 1; y >= -1; y--)
        {
            for (int x = -1; x <= 1; x++)
            {
                Vector3 offset = (center.right * x * gridSpacingX) + (center.up * y * gridSpacingY);
                gridPositions[index] = center.position + offset;
                index++;
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        Transform center = (gridCenter != null) ? gridCenter : transform;
        Gizmos.color = Color.yellow;
        for (int y = 1; y >= -1; y--)
        {
            for (int x = -1; x <= 1; x++)
            {
                Vector3 offset = (center.right * x * gridSpacingX) + (center.up * y * gridSpacingY);
                Gizmos.DrawSphere(center.position + offset, 0.1f);
            }
        }

        // 判定点までの先読み距離を可視化（緑の線＝ノーツが進む距離）
        if (hitPoint != null)
        {
            float dist = Mathf.Abs(Vector3.Dot(hitPoint.position - center.position, center.forward));
            Gizmos.color = Color.green;
            Gizmos.DrawLine(center.position, center.position + center.forward * dist);
            Gizmos.DrawWireSphere(hitPoint.position, 0.2f);
        }
    }
}