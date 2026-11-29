/*********************************************************************/
// * \file   CameraShotEventAction.cs
// * \brief  イベントの部品「カメラワーク」：構図の目印を順に映す（寄る・引く・動かす・見上げる・止めて見せる・戻す）
// *
// * \author uh
/*********************************************************************/

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// イベントの部品「カメラワーク」（見上げる・寄る・引く・ゆっくり動かす）
/// </summary>
///
/// ・「ショット」を上から順に映す。ショットごとに、構図の目印（どこを・どの大きさで）・動く秒数・見せる秒数・動き方・揺れ
/// ・驚き＝短い秒数で寄る＋揺れ、寂しさ＝長い秒数でゆっくり引く（一定の速さ）、畏れ＝範囲の外まで上へ動かして見上げる
/// ・最後に「戻す」がオンなら、操作中のキャラを追うカメラへなめらかに戻る。オフなら最後の構図のまま（あとで別の「カメラワーク」で戻す）
/// ・見せている間、プレイヤーを止めたいときは EventSequence の Lock Player をオン
/// ・ロードしたときは何もしない（カメラは一瞬の演出）
public class CameraShotEventAction : EventAction
{
    /// <summary> 何を映すか（番号で保存されるので末尾に足す） </summary>
    public enum Subject
    {
        [InspectorName("構図の目印")] Point = 0,
        [InspectorName("操作中のキャラ（寄り具合だけ変える）")] Player = 1,
    }

    [System.Serializable]
    public class Shot
    {
        [Label("映す物")]
        public Subject subject = Subject.Point;

        [Label("構図の目印")]
        [Tooltip("映す場所と寄り具合（Hierarchy 右クリック > カメラ > 構図の目印）")]
        public CameraShotPoint point;

        [Label("寄り具合（キャラのとき）", 0.2f, 4.0f)]
        [Tooltip("操作中のキャラを映すときの寄り具合（1＝ふだん・2＝寄る・0.6＝引く）")]
        public float playerZoom = 1.5f;

        [Label("動く秒数", 0.0f, 20.0f)]
        [Tooltip("今の構図からこの構図へ動く秒数。0 なら一瞬で切り替わる")]
        public float moveSeconds = 1.2f;

        [Label("見せる秒数", 0.0f, 20.0f)]
        [Tooltip("着いてから、次のショットへ進むまでの秒数")]
        public float holdSeconds = 1.0f;

        [Label("動き方")]
        [Tooltip("なめらか＝ゆっくり始まり止まる。一定の速さ＝寂しさ・余韻のゆっくりした引き")]
        public PresentationCurve curve = PresentationCurve.Smooth;

        [Label("着いたら揺らす（マス）", 0.0f, 1.0f)]
        [Tooltip("着いた瞬間の揺れの大きさ（0 で揺らさない。衝撃 0.3 くらい）")]
        public float shake = 0.0f;
    }

    [SerializeField]
    private List<Shot> shots = new List<Shot>();

    [SerializeField, Label("最後に戻す")]
    [Tooltip("オン：最後のショットのあと、操作中のキャラを追うカメラへ戻す")]
    private bool returnAfter = true;

    [SerializeField, Label("戻る秒数", 0.0f, 10.0f)]
    private float returnSeconds = 1.0f;

    public override void Execute(GameObject gameObject)
    {
        // すべて同時に実行のときは、最初のショットへ動かすだけ
        CameraWork w = CameraWork.Get();
        if(w == null || shots.Count == 0) { return; }
        Begin(w, shots[0]);
    }

    public override IEnumerator Run(GameObject gameObject)
    {
        CameraWork w = CameraWork.Get();
        if(w == null) { yield break; }
        for(int i = 0; i < shots.Count; i++)
        {
            Shot s = shots[i];
            if(s == null) { continue; }
            Begin(w, s);
            yield return Wait(s.moveSeconds);
            if(s.shake > 0.0f) { CameraShake.Shake(s.shake, 0.45f); }
            yield return Wait(s.holdSeconds);
        }
        if(!returnAfter) { yield break; }
        w.Return(returnSeconds, PresentationCurve.Smooth);
        yield return Wait(returnSeconds);
    }

    private static void Begin(CameraWork w, Shot s)
    {
        if(s.subject == Subject.Player)
        {
            PlayerSwitchManager psm = PlayerSwitchManager.Instance;
            Transform t = psm != null && psm.CurrentPlayer != null ? psm.CurrentPlayer.transform : null;
            w.MoveTo(t != null ? (Vector2)t.position : (Vector2)w.transform.position, t, s.playerZoom, false, s.moveSeconds, s.curve);
            return;
        }
        if(s.point == null) { return; }
        w.MoveTo(s.point.transform.position, null, s.point.ShotZoom, s.point.Outside, s.moveSeconds, s.curve);
    }

    private static IEnumerator Wait(float seconds)
    {
        for(float t = 0.0f; t < seconds; t += Time.unscaledDeltaTime) { yield return null; }
    }

#if UNITY_EDITOR
    public List<Shot> EditorShots => shots;
    public void EditorSetReturn(bool r, float seconds) { returnAfter = r; returnSeconds = seconds; }
#endif
}
