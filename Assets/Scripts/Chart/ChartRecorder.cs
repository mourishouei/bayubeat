using UnityEngine;
using UnityEngine.InputSystem; // 新Input System専用プロジェクトのため
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// 録音（タップ）方式の譜面エディタ。
/// 曲を流しながらテンキー(または数字キー)をリズムに合わせて叩くと、
/// その瞬間の曲の時刻が記録されて譜面(ChartData)になる。
///
/// 【キー配置】3x3グリッドと同じ並び（テンキー推奨）:
///     7 8 9      ← グリッド上段(lane 0 1 2)
///     4 5 6      ← グリッド中段(lane 3 4 5)
///     1 2 3      ← グリッド下段(lane 6 7 8)
/// 数字キー上段 1〜9 でも 左上→右下(lane 0〜8) に対応。
///
/// 【使い方】
///  1. recordチェックをONにしてPlay。Conductorが曲を再生。
///  2. リズムに合わせてキーを叩く。
///  3. Playを止める（またはOnDisable）と、エディタなら自動でアセットに保存。
/// </summary>
public class ChartRecorder : MonoBehaviour
{
    [Header("書き込み先の譜面アセット")]
    public ChartData chart;

    [Tooltip("ONのとき録音する。既存ノーツに追記される。")]
    public bool record = true;

    [Tooltip("録音開始時に既存のノーツを消してから録り直す")]
    public bool clearOnStart = false;

    [Tooltip("記録するノーツの種類(prefabsのインデックス)")]
    public int noteType = 0;

    [Tooltip("人は少し遅れて叩きがち。記録時刻からこの秒数を引いて補正する（0.05〜0.1程度）。")]
    public float latencyCompensation = 0f;

    [Header("テイク管理")]
    [Tooltip("ONなら録音のたびに『元名_月日_時分.asset』として別保存し、元の譜面には一切触らない。\n何度録り直しても過去のテイクが残る。エディタ専用（ビルド版では無効）。")]
    public bool saveAsNewTake = true;

    private ChartData sourceChart; // saveAsNewTake時、Inspectorに刺さっている元のアセット

    // テンキーを3x3グリッドの並びへ対応させる
    private static readonly (Key key, int lane)[] NumpadMap = new (Key, int)[]
    {
        (Key.Numpad7, 0), (Key.Numpad8, 1), (Key.Numpad9, 2),
        (Key.Numpad4, 3), (Key.Numpad5, 4), (Key.Numpad6, 5),
        (Key.Numpad1, 6), (Key.Numpad2, 7), (Key.Numpad3, 8),
    };

    // 数字キー上段 1〜9 を 左上→右下 へ対応
    private static readonly (Key key, int lane)[] DigitMap = new (Key, int)[]
    {
        (Key.Digit1, 0), (Key.Digit2, 1), (Key.Digit3, 2),
        (Key.Digit4, 3), (Key.Digit5, 4), (Key.Digit6, 5),
        (Key.Digit7, 6), (Key.Digit8, 7), (Key.Digit9, 8),
    };

    private bool started = false;

    void Start()
    {
        if (!record) return;
        if (chart == null)
        {
            Debug.LogError("[ChartRecorder] 書き込み先の譜面(chart)が未設定です。");
            enabled = false;
            return;
        }

#if UNITY_EDITOR
        if (saveAsNewTake)
        {
            // 元のアセットを守るため、複製に対して録音する（保存時に新アセットになる）
            sourceChart = chart;
            chart = Instantiate(sourceChart);
        }
#endif

        if (clearOnStart)
        {
            chart.notes.Clear();
        }

        // 録音用に曲を頭から再生させる（Conductorの時計が動き出す）
        if (Conductor.Instance != null && chart.music != null)
        {
            Conductor.Instance.Play(chart.music);
        }

        started = true;
        Debug.Log($"[ChartRecorder] 録音開始: {chart.songName}（テンキー7-9/4-6/1-3で配置）");
    }

    void Update()
    {
        if (!record || !started) return;
        if (Conductor.Instance == null || !Conductor.Instance.IsPlaying) return;
        if (Keyboard.current == null) return;

        CheckKeys(NumpadMap);
        CheckKeys(DigitMap);
    }

    void CheckKeys((Key key, int lane)[] map)
    {
        foreach (var entry in map)
        {
            if (Keyboard.current[entry.key].wasPressedThisFrame)
            {
                RecordNote(entry.lane);
            }
        }
    }

    void RecordNote(int lane)
    {
        float t = (float)Conductor.Instance.SongPosition - latencyCompensation;
        if (t < 0f) t = 0f;

        chart.notes.Add(new NoteData(t, lane, noteType));
        Debug.Log($"[ChartRecorder] ♪ lane={lane}  time={t:F3}s  （計{chart.notes.Count}個）");
    }

    // ---- 録音中だと分かる画面表示（Gameビューに出る簡易オーバーレイ）----
    [Header("画面表示")]
    [Tooltip("録音中に ● REC を画面に出すか")]
    public bool showOnScreenIndicator = true;
    [Tooltip("文字サイズ。4Kなど高解像度なら大きめに。")]
    public int fontSize = 48;

    private GUIStyle recStyle;   // 赤い●REC
    private GUIStyle infoStyle;  // 白い秒数・個数
    private Texture2D bgTex;

    void OnGUI()
    {
        if (!showOnScreenIndicator || !record || !started) return;
        if (Conductor.Instance == null || !Conductor.Instance.IsPlaying) return;

        // スタイルは初回だけ作る（毎フレーム生成しない）
        if (recStyle == null)
        {
            recStyle = new GUIStyle { fontSize = fontSize, fontStyle = FontStyle.Bold };
            recStyle.normal.textColor = Color.red;
            infoStyle = new GUIStyle { fontSize = fontSize, fontStyle = FontStyle.Bold };
            infoStyle.normal.textColor = Color.white;
            bgTex = new Texture2D(1, 1);
            bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
            bgTex.Apply();
        }

        float t = (float)Conductor.Instance.SongPosition;
        bool blink = Mathf.FloorToInt(Time.unscaledTime * 2f) % 2 == 0; // 0.5秒ごとに点滅

        float pad = fontSize * 0.5f;
        float lineH = fontSize * 1.3f;
        float boxW = fontSize * 11f;
        float boxH = lineH * 2f + pad;

        // 半透明の黒帯
        GUI.DrawTexture(new Rect(pad, pad, boxW, boxH), bgTex);

        // ● REC（点滅）
        if (blink)
        {
            GUI.Label(new Rect(pad * 1.5f, pad * 1.3f, boxW, lineH), "● REC", recStyle);
        }
        // 経過秒
        GUI.Label(new Rect(pad * 1.5f + fontSize * 4f, pad * 1.3f, boxW, lineH), $"{t:F2} s", infoStyle);
        // ノーツ数
        GUI.Label(new Rect(pad * 1.5f, pad * 1.3f + lineH, boxW, lineH), $"NOTES: {chart.notes.Count}", infoStyle);
    }

    // Playを止めた／無効化されたタイミングで保存
    void OnDisable()
    {
        if (!started || chart == null) return;
        Save();
    }

    void Save()
    {
        chart.SortByTime();

#if UNITY_EDITOR
        if (saveAsNewTake && sourceChart != null)
        {
            // 元アセットと同じフォルダに「元名_月日_時分.asset」で新規保存（重複時は自動連番）
            string srcPath = AssetDatabase.GetAssetPath(sourceChart);
            string dir = srcPath.Substring(0, srcPath.LastIndexOf('/'));
            string path = AssetDatabase.GenerateUniqueAssetPath(
                $"{dir}/{sourceChart.name}_{System.DateTime.Now:MMdd_HHmm}.asset");

            AssetDatabase.CreateAsset(chart, path);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChartRecorder] 新テイクとして保存: {path}（{chart.notes.Count}個）。元の {sourceChart.name} は無変更。");

            chart = sourceChart; // Inspectorの参照を元のアセットへ戻す
        }
        else
        {
            EditorUtility.SetDirty(chart);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ChartRecorder] 譜面を保存しました: {chart.notes.Count}個のノーツ → {chart.name}");
        }
#else
        Debug.Log($"[ChartRecorder] 録音終了: {chart.notes.Count}個（ビルド版では自動保存されません）");
#endif
        started = false;
    }
}
