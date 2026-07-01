using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// PlaySceneのゲーム開始前に 3→2→1→GO のカウントダウンを出す。
/// カウントが「0(GO)」になった瞬間に OnCountdownFinished を発火するので、
/// そこで曲の再生と判定開始を行う（＝カウント中は曲を止めておく）。
///
/// 使い方:
///   countdown.OnCountdownFinished += BeginGame; // GOで呼ばれる
///   countdown.Play();                           // PlayScene読み込み後に開始
/// </summary>
public class CountdownController : MonoBehaviour
{
    [Header("References")]
    [Tooltip("数字を表示するTextMeshPro（大きく中央に配置）。旧UI Textを使うなら型を差し替え")]
    [SerializeField] private TMP_Text label;

    [Header("Timing")]
    [Tooltip("いくつから数えるか（3なら 3,2,1）")]
    [SerializeField] private int countFrom = 3;
    [Tooltip("1カウントあたりの秒数。曲のBPMに合わせると拍に乗る（120BPM = 0.5）")]
    [SerializeField] private float interval = 1f;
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

    /// <summary>カウントが「0(GO)」になった瞬間に発火。ここで曲・判定をスタートする。</summary>
    public event Action OnCountdownFinished;

    /// <summary>カウントダウン開始。PlayScene読み込み後に呼ぶ。</summary>
    public void Play()
    {
        gameObject.SetActive(true);
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        for (int n = countFrom; n >= 1; n--)
        {
            Show(n.ToString(), countClip);
            yield return new WaitForSeconds(interval);
        }

        // ===== 拍0：この瞬間に曲と判定をスタートさせる =====
        Show(goLabel, goClip);
        OnCountdownFinished?.Invoke();

        yield return new WaitForSeconds(goHold);
        gameObject.SetActive(false);
    }

    private void Show(string text, AudioClip clip)
    {
        if (label) label.text = text;
        if (sfx && clip) sfx.PlayOneShot(clip);
        if (punch && label) StartCoroutine(Punch());
    }

    private IEnumerator Punch()
    {
        Transform t = label.transform;
        float e = 0f;
        while (e < punchTime)
        {
            e += Time.deltaTime;
            float k = 1f - (e / punchTime);              // 1→0
            t.localScale = Vector3.one * (1f + (punchScale - 1f) * k);
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}