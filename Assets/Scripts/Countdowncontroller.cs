using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// PlaySceneのゲーム開始前に 3→2→1→GO のカウントダウンを出す。
/// カウントが「0(GO)」になった瞬間に OnCountdownFinished を発火するので、
/// そこで曲の再生と判定開始を行う（＝カウント中は曲を止めておく）。
///
/// タイミング: Play(bpm) で譜面のBPMを渡すと、1カウントの長さを拍から自動計算する。
/// 3,2,1,GOが曲の拍に乗り、GOの瞬間＝曲の頭がピタッと決まる。
///
/// ▼ 3Dディスプレイ(左右2画面)対応:
/// labels に左ビュー用・右ビュー用の2枚のTextMeshProを登録すると、
/// 同じ数字・同じ演出（ポップ・フェード・GO色）が両方に同時に出る。
///
/// 使い方:
///   countdown.OnCountdownFinished += BeginGame; // GOで呼ばれる
///   countdown.Play(chart.bpm);                  // PlayScene読み込み後に開始
/// </summary>
public class CountdownController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("数字を表示するTextMeshPro。3Dディスプレイ用に左右2枚あるなら両方入れる")]
    [SerializeField] private TMP_Text[] labels;

    [Header("Timing")]
    [Tooltip("いくつから数えるか（3なら 3,2,1）")]
    [SerializeField] private int countFrom = 3;
    [Tooltip("1カウントあたりの秒数。BPM同期がONでBPMが渡されたときは自動で上書きされる")]
    [SerializeField] private float interval = 1f;
    [Tooltip("譜面のBPMから1カウントの長さを自動計算する（Play(bpm)で渡されたとき）")]
    [SerializeField] private bool syncToBpm = true;
    [Tooltip("1カウント＝何拍ぶんか。158BPMなら2拍で約0.76秒。速い曲は2、ゆっくりな曲は1が目安")]
    [SerializeField] private int beatsPerCount = 2;
    [Tooltip("最後に出す文字")]
    [SerializeField] private string goLabel = "GO!";
    [Tooltip("GO! を出しっぱなしにする秒数")]
    [SerializeField] private float goHold = 0.4f;

    [Header("SFX (任意)")]
    [SerializeField] private AudioSource sfx;
    [SerializeField] private AudioClip countClip;  // 3,2,1で鳴らす音
    [SerializeField] private AudioClip goClip;      // GOで鳴らす音

    [Header("演出 (任意)")]
    [Tooltip("数字が変わるたびに一瞬拡大→縮小するポップ演出")]
    [SerializeField] private bool punch = true;
    [SerializeField] private float punchScale = 1.4f;
    [SerializeField] private float punchTime = 0.15f;
    [Tooltip("カウント後半で数字をスッとフェードアウトさせる")]
    [SerializeField] private bool fadeOut = true;
    [Tooltip("GO! だけこの色にする（3,2,1はラベル本来の色）")]
    [SerializeField] private Color goColor = new Color(1f, 0.84f, 0.2f); // 金色

    /// <summary>カウントが「0(GO)」になった瞬間に発火。ここで曲・判定をスタートする。</summary>
    public event Action OnCountdownFinished;

    private Color baseColor;      // ラベル本来の色（3,2,1用）
    private Coroutine animRoutine;

    /// <summary>カウントダウン開始（BPM同期なし・従来互換）。</summary>
    public void Play() => Play(0f);

    /// <summary>
    /// カウントダウン開始。bpmを渡すと1カウント＝beatsPerCount拍の長さになる。
    /// </summary>
    public void Play(float bpm)
    {
        if (syncToBpm && bpm > 0f)
        {
            interval = 60f / bpm * Mathf.Max(1, beatsPerCount);
        }
        gameObject.SetActive(true);

        // ラベル本来の色は先頭のラベルから拾う（左右とも同じ色で作っている前提）
        baseColor = Color.white;
        if (labels != null)
        {
            foreach (TMP_Text l in labels)
            {
                if (l != null) { baseColor = l.color; break; }
            }
        }

        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        // WaitForSecondsを積み重ねるとフレーム境界のズレが累積するので、
        // 開始時刻からの「絶対時刻」で刻む。これで最後まで拍に正確に乗る。
        float start = Time.time;
        for (int i = 0; i < countFrom; i++)
        {
            Show((countFrom - i).ToString(), countClip, baseColor, interval);
            float next = start + (i + 1) * interval;
            while (Time.time < next) yield return null;
        }

        // ===== 拍0：この瞬間に曲と判定をスタートさせる =====
        Show(goLabel, goClip, goColor, goHold);
        OnCountdownFinished?.Invoke();

        yield return new WaitForSeconds(goHold);
        ResetLabels();
        gameObject.SetActive(false);
    }

    /// <summary>登録された全ラベル（左右両画面）に同じ文字・色を出してアニメを走らせる。</summary>
    private void Show(string text, AudioClip clip, Color color, float duration)
    {
        bool hasAnyLabel = false;
        if (labels != null)
        {
            foreach (TMP_Text l in labels)
            {
                if (l == null) continue;
                l.text = text;
                l.color = color;
                l.alpha = 1f;
                hasAnyLabel = true;
            }
        }

        if (sfx && clip) sfx.PlayOneShot(clip);

        if (hasAnyLabel)
        {
            if (animRoutine != null) StopCoroutine(animRoutine);
            animRoutine = StartCoroutine(Animate(duration));
        }
    }

    /// <summary>1カウントぶんのアニメ：ポップ（イーズアウト）＋後半フェードアウト。全ラベルに同時適用。</summary>
    private IEnumerator Animate(float duration)
    {
        float e = 0f;
        while (e < duration)
        {
            e += Time.deltaTime;

            // ポップ：最初のpunchTimeで「大きい→等倍」へ。イーズアウトで気持ちよく着地
            if (punch && punchTime > 0f)
            {
                float k = Mathf.Clamp01(e / punchTime);
                float ease = 1f - (1f - k) * (1f - k); // ease-out quad
                float scale = Mathf.Lerp(punchScale, 1f, ease);
                foreach (TMP_Text l in labels)
                {
                    if (l != null) l.transform.localScale = Vector3.one * scale;
                }
            }

            // フェード：カウント後半40%でスッと消える → 次の数字のポップが際立つ
            if (fadeOut)
            {
                float fadeStart = duration * 0.6f;
                float alpha = (e < fadeStart)
                    ? 1f
                    : 1f - Mathf.Clamp01((e - fadeStart) / (duration - fadeStart));
                foreach (TMP_Text l in labels)
                {
                    if (l != null) l.alpha = alpha;
                }
            }

            yield return null;
        }

        foreach (TMP_Text l in labels)
        {
            if (l != null) l.transform.localScale = Vector3.one;
        }
    }

    /// <summary>次回のPlay()に備えて全ラベルを初期状態へ戻す。</summary>
    private void ResetLabels()
    {
        if (labels == null) return;
        foreach (TMP_Text l in labels)
        {
            if (l == null) continue;
            l.text = string.Empty; // 文字を消す。gameObject.SetActive(false)は自分自身にしか効かないため
            l.color = baseColor;
            l.alpha = 1f;
            l.transform.localScale = Vector3.one;
        }
    }
}