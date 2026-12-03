/*********************************************************************/
// * \file   TrialState.cs
// * \brief  試しの状態：シーンごとに「フラグ・持ち物・立つ位置・色の戻り具合」を名前付きで覚え、その状態から再生する（シーンの作業台 段階 5）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 試しの状態（シーンごと。「部品 3 つ持って台座の前」など、確かめたい所からすぐ始める）
/// </summary>
///
/// ・置き場所は Assets/Data/Debug/試しの状態/&lt;シーン名&gt;.asset（シーンの作業台の「試す」で作る）
/// ・作業台の「ここから再生」で、シーンを開いて再生し、シーンの物が動き出す前にフラグを立て、出てきたら持ち物・位置・色の戻り具合を入れる
/// ・再生中に「今の状態を足す」で、今のフラグ・持ち物・位置をそのまま覚えられる
/// ・ゲームには入らない（エディタで再生したときだけ使う）
[CreateAssetMenu(menuName = "デバッグ/試しの状態", fileName = "試しの状態")]
public class TrialState : ScriptableObject
{
    [System.Serializable]
    public class ItemCount
    {
        [Label("アイテム")] public ItemData item;
        [Label("個数", 1)] public int count = 1;
    }

    [System.Serializable]
    public class Entry
    {
        [Label("名前")] public string name = "新しい状態";
        [Label("メモ")] public string memo = "";
        [Tooltip("ON にするフラグ（ここにないフラグは OFF のまま）")]
        public List<GameFlag> flagsOn = new List<GameFlag>();
        [Tooltip("持たせるアイテム")]
        public List<ItemCount> items = new List<ItemCount>();
        [Label("立つ位置を決める")] public bool usePosition = false;
        [Label("立つ位置")] public Vector2 position;
        [Label("色の戻り具合（-1 ならそのまま）", -1.0f, 1.0f)] public float restore = -1.0f;
    }

    [Label("シーン")]
    public string sceneName = "";

    public List<Entry> entries = new List<Entry>();

    public Entry Find(string name) => entries.Find(e => e.name == name);

#if UNITY_EDITOR
    //=====================================================================
    // 再生のはじめに入れる（エディタだけ）
    //=====================================================================

    /// <summary> 作業台が再生の前に入れる（"&lt;アセットのパス&gt;|&lt;状態の名前&gt;"） </summary>
    public const string PendingKey = "CT.TrialState.Pending";

    private static Entry applying;
    private static float giveUpAt;

    /// <summary> 確かめ用：最後に入れた状態の名前 </summary>
    public static string LastApplied { get; private set; } = "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() { applying = null; LastApplied = ""; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void BeforeSceneLoad()
    {
        string pending = UnityEditor.SessionState.GetString(PendingKey, "");
        if(pending == "") { return; }
        UnityEditor.SessionState.EraseString(PendingKey);
        string[] parts = pending.Split('|');
        if(parts.Length < 2) { return; }
        var set = UnityEditor.AssetDatabase.LoadAssetAtPath<TrialState>(parts[0]);
        Entry e = set != null ? set.Find(parts[1]) : null;
        if(e == null) { Debug.LogWarning("[試しの状態] 見つかりません: " + pending); return; }

        // フラグはシーンの物が動き出す前に（着いたときの場面の条件に効くように）
        foreach(GameFlag f in e.flagsOn) { if(f != null) { GameFlags.Set(f, true); } }
        applying = e;
        giveUpAt = 0.0f;
        var go = new GameObject("試しの状態（再生のはじめ）") { hideFlags = HideFlags.HideAndDontSave };
        DontDestroyOnLoad(go);
        go.AddComponent<Applier>();
        LastApplied = e.name;
        Debug.Log("[試しの状態] 「" + e.name + "」から始めます");
    }

    /// <summary> キャラ・持ち物の仕組みができてから、持ち物・位置・色の戻り具合を入れる </summary>
    private class Applier : MonoBehaviour
    {
        private void Update()
        {
            if(applying == null) { Destroy(gameObject); return; }
            if(giveUpAt == 0.0f) { giveUpAt = Time.realtimeSinceStartup + 5.0f; }
            PlayerSwitchManager m = PlayerSwitchManager.Instance;
            bool ready = InventoryManager.Instance != null && m != null && m.Noah != null;
            if(!ready && Time.realtimeSinceStartup < giveUpAt) { return; }

            if(InventoryManager.Instance != null)
            {
                foreach(ItemCount ic in applying.items)
                {
                    if(ic == null || ic.item == null) { continue; }
                    int lack = ic.count - InventoryManager.Instance.GetCount(ic.item);
                    if(lack > 0) { InventoryManager.Instance.AddItem(ic.item, lack); }
                }
            }
            if(applying.usePosition && m != null) { m.Warp(applying.position, applying.position + new Vector2(-0.6f, 0.0f)); }
            if(applying.restore >= 0.0f) { PresentationDirector.SetRestoreAmount(applying.restore, false, 0.0f); }
            applying = null;
            Destroy(gameObject);
        }
    }
#endif
}
