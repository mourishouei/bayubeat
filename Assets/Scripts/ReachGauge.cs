using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// リーチ計測ツール（調整用のデバッグ機能）。
/// アバターの手が実際に届いた範囲を記録し、レーングリッドと重ねて表示する。
/// 「グリッドの外周＝手が楽に届く範囲の8割」というルールでグリッドの
/// 大きさ・中心位置を決めるための実測データを取るのが目的。
///
/// 使い方：
/// 1. ChartPlayerと同じオブジェクトに付けてPlayする（曲は流れていなくてもよい）
/// 2. 立ち位置に立ったまま、腕を上下左右へ大きく振り回す（15秒くらい）
/// 3. 画面の「到達レーン○×」と「推奨Grid Spacing」を読む
/// 4. Playを止めてから、ChartPlayerのgridSpacingX/Yへ手で転記する
///    （Play中にInspectorを書き換えても停止時に消えるので注意）
/// Rキーで計測をやり直せる。
///
/// 手の判別：HitDetectorのpartMultiplierが1.0以下の部位を「手」とみなす
/// （ポスター仕様の慣習：手=1.0 / 足=1.5 / 頭=2.0）。
/// </summary>
public class ReachGauge : MonoBehaviour
{
    [Tooltip("計測を有効にするか。調整が終わったらOFFにする（コンポーネントごと外してもよい）")]
    public bool measure = true;

    [Tooltip("何秒ごとに手の位置を記録するか")]
    public float sampleInterval = 0.05f;

    [Tooltip("レーン中心からこの距離以内に手が入ったら「届いた」扱いにする。\nノーツの半径くらいに設定する")]
    public float laneHitRadius = 0.3f;

    [Tooltip("推奨スペーシングの計算で、最大リーチの何割を「楽に届く範囲」とみなすか。\n端まで毎回全力で伸ばすのは疲れるので8割が目安")]
    [Range(0.5f, 1f)]
    public float comfortRatio = 0.8f;

    [Tooltip("手だけを計測する（OFFにすると足・頭も含めた全部位で計測）")]
    public bool trackOnlyHands = true;

    ChartPlayer player;
    readonly List<Transform> targets = new List<Transform>();
    readonly List<Vector3> worldSamples = new List<Vector3>(); // Sceneビューの点群表示用
    readonly bool[] laneReached = new bool[9];

    // グリッド座標系（center.right=+X, center.up=+Y）での到達範囲
    float minX, maxX, minY, maxY;
    bool hasSample;
    float nextSampleTime;
    GUIStyle style;

    void Start()
    {
        player = GetComponent<ChartPlayer>();
        if (player == null) player = FindAnyObjectByType<ChartPlayer>();
        if (player == null)
        {
            Debug.LogWarning("[ReachGauge] ChartPlayerが見つからないので計測できません。");
            enabled = false;
            return;
        }

        // アバターに付いているHitDetector（手・足・頭）を自動収集する。配線不要
        foreach (HitDetector d in FindObjectsByType<HitDetector>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (trackOnlyHands && d.partMultiplier > 1.01f) continue; // 足(1.5)・頭(2.0)を除外
            targets.Add(d.transform);
        }
        if (targets.Count == 0)
        {
            Debug.LogWarning("[ReachGauge] 計測対象の部位(HitDetector)が見つかりません。");
        }

        ResetMeasurement();
    }

    void ResetMeasurement()
    {
        minX = minY = float.PositiveInfinity;
        maxX = maxY = float.NegativeInfinity;
        hasSample = false;
        worldSamples.Clear();
        for (int i = 0; i < laneReached.Length; i++) laneReached[i] = false;
    }

    void Update()
    {
        if (!measure || targets.Count == 0) return;

        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            ResetMeasurement();
        }

        if (Time.time < nextSampleTime) return;
        nextSampleTime = Time.time + sampleInterval;

        Transform center = (player.gridCenter != null) ? player.gridCenter : player.transform;

        foreach (Transform t in targets)
        {
            if (t == null) continue;

            // 手の位置をグリッドの平面座標(右・上)へ投影する。奥行き（前後）は無視してよい：
            // ノーツは正面から飛んでくるので、当てられるかは左右・上下の到達範囲で決まる
            Vector3 rel = t.position - center.position;
            float dx = Vector3.Dot(rel, center.right);
            float dy = Vector3.Dot(rel, center.up);

            minX = Mathf.Min(minX, dx); maxX = Mathf.Max(maxX, dx);
            minY = Mathf.Min(minY, dy); maxY = Mathf.Max(maxY, dy);
            hasSample = true;

            if (worldSamples.Count < 5000) worldSamples.Add(t.position);

            // 9レーンの到達チェック（CalculateGridと同じ並び：0=左上 … 8=右下）
            int index = 0;
            for (int y = 1; y >= -1; y--)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Vector2 laneCenter = new Vector2(x * player.gridSpacingX, y * player.gridSpacingY);
                    if (Vector2.Distance(new Vector2(dx, dy), laneCenter) <= laneHitRadius)
                    {
                        laneReached[index] = true;
                    }
                    index++;
                }
            }
        }
    }

    void OnGUI()
    {
        if (!measure || player == null) return;

        if (style == null)
        {
            style = new GUIStyle { fontSize = 28, fontStyle = FontStyle.Bold };
            style.normal.textColor = new Color(1f, 0.6f, 0.9f); // 較正UI(シアン)と混ざらない色
        }

        float y = 280f; // ChartPlayerの較正UI(y=200)の下に出す
        GUI.Label(new Rect(30, y, 1600, 40), "リーチ計測中：腕を大きく振り回してください [R: やり直し]", style);
        y += 40;

        if (!hasSample)
        {
            GUI.Label(new Rect(30, y, 1600, 40), "（まだ記録なし。アバターが動くと記録が始まります）", style);
            return;
        }

        GUI.Label(new Rect(30, y, 1600, 40),
            $"到達範囲  横: {minX:+0.00;-0.00} 〜 {maxX:+0.00;-0.00} m   縦: {minY:+0.00;-0.00} 〜 {maxY:+0.00;-0.00} m", style);
        y += 40;

        // 到達レーンの○×（画面の並びと同じ 3x3）
        for (int row = 0; row < 3; row++)
        {
            string line = "";
            for (int col = 0; col < 3; col++)
            {
                line += laneReached[row * 3 + col] ? " ○" : " ×";
            }
            GUI.Label(new Rect(30, y, 400, 36), line, style);
            y += 34;
        }
        y += 6;

        // 推奨値：楽に届く範囲(comfortRatio)に外側レーン(±spacing)が収まるように逆算する。
        // 中心のずれ＝到達範囲の中央とグリッド中心の差。ここを直すとspacingを最大化できる
        float shiftX = (minX + maxX) * 0.5f;
        float shiftY = (minY + maxY) * 0.5f;
        float suggestX = comfortRatio * (maxX - minX) * 0.5f;
        float suggestY = comfortRatio * (maxY - minY) * 0.5f;

        GUI.Label(new Rect(30, y, 1600, 40),
            $"推奨 Grid Spacing  X: {suggestX:F2}（今 {player.gridSpacingX:F2}）  Y: {suggestY:F2}（今 {player.gridSpacingY:F2}）", style);
        y += 40;
        GUI.Label(new Rect(30, y, 1600, 40),
            $"推奨 グリッド中心ずらし  横: {shiftX:+0.00;-0.00} m  縦: {shiftY:+0.00;-0.00} m（グリッドの右・上方向が＋）", style);
    }

    // Sceneビューに手の軌跡（点群）とレーン枠を重ねて出す。到達の偏りが面で見える
    void OnDrawGizmos()
    {
        if (!measure || worldSamples.Count == 0 || player == null) return;

        Gizmos.color = new Color(1f, 0.6f, 0.9f, 0.5f);
        foreach (Vector3 p in worldSamples)
        {
            Gizmos.DrawCube(p, Vector3.one * 0.02f);
        }
    }
}
