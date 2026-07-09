using UnityEngine;

/// <summary>
/// PERFECT判定のご褒美演出：ヒット地点から視聴者側へ光の破片を飛ばす。
/// 判定点（カメラから約3m）はすでに画面面（輻輳距離）より手前の「飛び出し空間」なので、
/// そこからさらに手前へ飛ぶ破片は、立体視ディスプレイで一番飛び出して見える瞬間になる。
///
/// HitDetectorから静的メソッドで呼ぶだけ。プレハブ不要（すべてコードで生成）。
/// </summary>
public static class PopOutBurst
{
    const int ParticleCount = 30;
    const float BaseSpeed = 6f;

    public static void Spawn(Vector3 position, Color color)
    {
        Transform cam = FindCamera();
        if (cam == null) return;

        // 破片はカメラ（視聴者）へ向かって飛ばす
        Vector3 dir = (cam.position - position).normalized;

        GameObject go = new GameObject("PopOutBurst");
        go.transform.position = position;
        go.transform.rotation = Quaternion.LookRotation(dir); // コーン形状は+Z方向へ放出される

        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); // 設定が終わるまで止めておく

        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(BaseSpeed * 0.6f, BaseSpeed * 1.4f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.08f);
        main.startColor = color;
        main.gravityModifier = 0.15f; // 少し落ちると「物」らしく見える
        main.maxParticles = ParticleCount;

        ParticleSystem.EmissionModule emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)ParticleCount) });

        ParticleSystem.ShapeModule shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 20f;
        shape.radius = 0.05f;

        // 寿命の終わりへ向けて消えていく（急に消えると立体感の余韻が壊れるため）
        ParticleSystem.ColorOverLifetimeModule col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
        psr.renderMode = ParticleSystemRenderMode.Stretch; // 進行方向に伸びる光の筋にする
        psr.lengthScale = 4f;
        psr.sharedMaterial = NeonDot.SharedMaterial;
        psr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        psr.receiveShadows = false;

        ps.Play();
        Object.Destroy(go, 1.5f);
    }

    static Transform FindCamera()
    {
        // 立体視で左右2カメラ構成のため、MainCameraタグに依存せず現役カメラを拾う（progと同じ方針）
        if (Camera.main != null) return Camera.main.transform;
        Camera[] cams = Camera.allCameras;
        return cams.Length > 0 ? cams[0].transform : null;
    }
}
