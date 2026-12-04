/*********************************************************************/
// * \file   CameraWork.cs
// * \brief  カメラワーク：イベントの間だけ、マップのカメラを決めた場所・大きさ（寄る・引く）へ動かし、終わったら追いかけるカメラへなめらかに戻す
// *
// * \author uh
/*********************************************************************/

using UnityEngine;

/// <summary>
/// カメラワーク（自動。マップのカメラに付く。シーンに置かなくてよい）
/// </summary>
///
/// ・部品「カメラワーク」から使う。寄る・引く・動かす・見上げる（範囲の外まで映す）・止めて見せる・戻す
/// ・追いかけるカメラ（FocusCamera）が位置を決めたあとで上書きする（FocusCamera は変えない）。戻すときは、追いかけるカメラの位置へなめらかに戻る
/// ・揺れ（CameraShake）は描画のときだけずらすので、一緒に使える
/// ・シネマ演出の「寄る」もカメラの大きさを変えるので、同じ場面で両方の「寄る」は使わない（帯だけなら一緒に使える）
[DefaultExecutionOrder(1000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
public class CameraWork : MonoBehaviour
{
    private Camera cam;
    private bool active;          // カメラワーク中（戻し終わるまで）
    private bool returning;
    private Vector3 fromPos, toPos;
    private float fromSize, toSize;
    private float baseSize;       // 始める前のカメラの大きさ
    private float time, duration;
    private PresentationCurve curve;
    private bool free;            // 範囲の外も映す
    private float targetZoom = 1.0f;
    private Vector2 targetPoint;
    private Transform targetFollow;
    private Behaviour pixelPerfect;   // 寄る・引く間だけ止めた Pixel Perfect Camera
    private Rect keptRect;            // 止める前のカメラの写す範囲（4:3 の枠）

    /// <summary> カメラワーク中か（確かめ用） </summary>
    public bool IsActive => active;

    /// <summary> 動き終わったか </summary>
    public bool Arrived => time >= duration;

    /// <summary> 今の寄り具合（1＝ふだん。確かめ用） </summary>
    public float Zoom => cam != null && cam.orthographicSize > 0.0f && baseSize > 0.0f ? baseSize / cam.orthographicSize : 1.0f;

    /// <summary> マップのカメラのカメラワーク（なければ付ける。マップのカメラがなければ null） </summary>
    public static CameraWork Get()
    {
        FocusCamera fc = FindAnyObjectByType<FocusCamera>();
        if(fc == null) { return null; }
        if(!fc.TryGetComponent(out CameraWork w)) { w = fc.gameObject.AddComponent<CameraWork>(); }
        return w;
    }

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    //=====================================================================
    // 公開
    //=====================================================================

    /// <summary>
    /// 決めた場所・寄り具合へ動かす（zoom：1＝ふだん、2＝2 倍に寄る、0.6＝引く。follow があればその物を追う）
    /// </summary>
    public void MoveTo(Vector2 point, Transform follow, float zoom, bool outside, float seconds, PresentationCurve c)
    {
        if(!active) { baseSize = cam.orthographicSize; }
        // Pixel Perfect Camera はカメラの大きさを毎フレーム決めるので、寄る・引く間だけ止める（終わったら戻す）
        if(!Mathf.Approximately(zoom, 1.0f) && pixelPerfect == null && TryGetComponent(out UnityEngine.Rendering.Universal.PixelPerfectCamera ppc) && ppc.enabled)
        {
            pixelPerfect = ppc;
            // 12-04：Pixel Perfect Camera は止めるとカメラの写す範囲（cam.rect）を画面全体に戻す → 4:3 の枠が消えて画面が横に広がり、
            // カメラの止まる端も変わって、戻ったときに 3 マスほどカクッと跳んだ。止める前の範囲を覚えて、止めたあとに書き戻す
            keptRect = cam.rect;
            ppc.enabled = false;
            cam.rect = keptRect;
        }
        active = true;
        returning = false;
        targetPoint = point;
        targetFollow = follow;
        targetZoom = Mathf.Max(0.1f, zoom);
        free = outside;
        fromPos = transform.position;
        fromSize = cam.orthographicSize;
        toSize = baseSize / targetZoom;
        toPos = Target(toSize);
        curve = c;
        time = 0.0f;
        duration = Mathf.Max(0.0f, seconds);
        if(duration <= 0.0f) { Write(toPos, toSize); }
    }

    /// <summary> 追いかけるカメラへ戻す </summary>
    public void Return(float seconds, PresentationCurve c)
    {
        if(!active) { return; }
        returning = true;
        fromPos = transform.position;
        fromSize = cam.orthographicSize;
        curve = c;
        time = 0.0f;
        duration = Mathf.Max(0.0f, seconds);
        if(duration <= 0.0f) { Finish(); }
    }

    /// <summary> すぐやめる（シーンを移る・イベントが止められた） </summary>
    public void Stop()
    {
        if(!active) { return; }
        Finish();
    }

    //=====================================================================
    // 毎フレーム（追いかけるカメラのあと）
    //=====================================================================

    private void LateUpdate()
    {
        if(!active) { return; }
        time += Time.unscaledDeltaTime;
        float k = PresentationEase.Apply(curve, duration > 0.0f ? time / duration : 1.0f);

        if(returning)
        {
            // 追いかけるカメラが今決めた位置（この直前に transform に書いてある）へ
            float size = Mathf.Lerp(fromSize, baseSize, k);
            cam.orthographicSize = size;
            Vector3 follow = transform.position;
            Write(Vector3.Lerp(fromPos, follow, k), size);
            if(time >= duration) { Finish(); }
            return;
        }

        Vector3 goal = targetFollow != null || !free ? Target(toSize) : toPos;
        Write(Vector3.Lerp(fromPos, goal, k), Mathf.Lerp(fromSize, toSize, k));
    }

    private void Finish()
    {
        active = false;
        returning = false;
        cam.orthographicSize = baseSize;
        if(pixelPerfect != null) { pixelPerfect.enabled = true; pixelPerfect = null; }
    }

    private void Write(Vector3 pos, float size)
    {
        pos.z = transform.position.z;
        transform.position = pos;
        cam.orthographicSize = size;
    }

    /// <summary> 目標の位置（範囲の外を映さないなら、その大きさで範囲に収める） </summary>
    private Vector3 Target(float size)
    {
        Vector2 p = targetFollow != null ? (Vector2)targetFollow.position : targetPoint;
        if(!free) { p = Clamp(p, size); }
        return new Vector3(p.x, p.y, transform.position.z);
    }

    private Vector2 Clamp(Vector2 p, float size)
    {
        Rect r;
        CameraArea area = CameraArea.Find(p);
        if(area != null) { r = new Rect(area.Bounds.min, area.Bounds.size); }
        else if(!MapArea.TryGetViewRect(out r)) { return p; }
        float h = size, w = size * cam.aspect;
        float x = r.width < w * 2.0f ? r.center.x : Mathf.Clamp(p.x, r.xMin + w, r.xMax - w);
        float y = r.height < h * 2.0f ? r.center.y : Mathf.Clamp(p.y, r.yMin + h, r.yMax - h);
        return new Vector2(x, y);
    }

    private void OnDisable()
    {
        if(active && cam != null) { Finish(); }
    }
}
