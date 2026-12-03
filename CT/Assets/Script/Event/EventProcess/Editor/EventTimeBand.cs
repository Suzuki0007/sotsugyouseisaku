/*********************************************************************/
// * \file   EventTimeBand.cs
// * \brief  流れの「時間の帯」：部品ごとの長さを帯で並べ、端を引っぱって秒数を変える（シーンの作業台 段階 5）
// *
// * \author uh
/*********************************************************************/

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 時間の帯（EventSequence の Inspector の下に出る）
/// </summary>
///
/// ・部品ごとに、始まる時刻と長さを横の帯で見せる（⇉同時の部品は同じ時刻から並ぶ）
/// ・青＝設定から見積もった長さ、緑＝最後に再生したときに測った長さ
/// ・秒数の項目がある部品（待つ・暗転・カメラ・動かす…）は、帯の右の端を引っぱると秒数が変わる（再生中でも。止めたあと残すなら作業台の「直した値を残す」）
public static class EventTimeBand
{
    private static bool open = true;
    private static readonly Color Est = new Color(0.35f, 0.55f, 0.95f, 0.85f);
    private static readonly Color Measured = new Color(0.35f, 0.8f, 0.45f, 0.85f);
    private static readonly Color Edge = new Color(1.0f, 1.0f, 1.0f, 0.9f);

    /// <summary> 部品の長さの見積もり（秒）と、引っぱって変えられる項目（なければ null） </summary>
    public static float Estimate(EventAction a, out SerializedObject so, out SerializedProperty field)
    {
        so = null; field = null;
        if(a == null) { return 0.0f; }
        if(a is DialogueEventAction d) { return d.DirectData != null && d.DirectData.Lines != null ? d.DirectData.Lines.Length * 1.8f : 1.8f; }
        if(a is TalkPickEventAction) { return 3.0f; }
        so = new SerializedObject(a);
        SerializedProperty p = so.GetIterator();
        bool enter = true;
        while(p.NextVisible(enter))
        {
            enter = false;
            if(p.propertyType != SerializedPropertyType.Float) { continue; }
            string n = p.name.ToLowerInvariant();
            string label = ScriptStage.FieldName(a.GetType(), p);
            if(n.Contains("second") || n.Contains("duration") || n == "time" || label.Contains("秒"))
            {
                field = p.Copy();
                return Mathf.Max(0.0f, p.floatValue);
            }
        }
        return 0.0f;
    }

    public static void Draw(EventSequence seq, List<EventAction> list)
    {
        EditorGUILayout.Space(4);
        open = EditorGUILayout.Foldout(open, "時間の帯（青＝見積もり・緑＝最後に測った長さ。帯の右の端を引っぱると秒数が変わる）", true);
        if(!open) { return; }

        int count = list.Count;
        var starts = new float[count];
        var lens = new float[count];
        var fields = new SerializedProperty[count];
        var sos = new SerializedObject[count];
        var measured = new bool[count];
        bool hasMeasure = seq.LastDurations != null && seq.LastDurations.Count == count;

        // 始まる時刻：同時の組は同じ時刻、組は一番長い物が終わってから次
        float t = 0.0f;
        int i = 0;
        while(i < count)
        {
            int end = i + 1;
            while(end < count && list[end] != null && list[end].StartWithPrevious) { end++; }
            float groupLen = 0.0f;
            for(int k = i; k < end; k++)
            {
                lens[k] = Estimate(list[k], out sos[k], out fields[k]);
                if(hasMeasure && seq.LastDurations[k] >= 0.0f) { lens[k] = seq.LastDurations[k]; measured[k] = true; }
                starts[k] = t;
                groupLen = Mathf.Max(groupLen, lens[k]);
            }
            t += groupLen;
            i = end;
        }
        float total = Mathf.Max(t, 0.5f);

        const float labelW = 120.0f, rowH = 16.0f;
        Rect area = GUILayoutUtility.GetRect(10.0f, rowH * count + 18.0f, GUILayout.ExpandWidth(true));
        float barX = area.x + labelW, barW = Mathf.Max(40.0f, area.width - labelW - 4.0f);
        float scale = barW / total;
        EditorGUI.DrawRect(new Rect(barX, area.y, barW, rowH * count), new Color(0.0f, 0.0f, 0.0f, 0.12f));
        // 1 秒ごとの目盛り
        for(int s = 1; s < total; s++) { EditorGUI.DrawRect(new Rect(barX + s * scale, area.y, 1.0f, rowH * count), new Color(1.0f, 1.0f, 1.0f, 0.08f)); }

        Event e = Event.current;
        for(int k = 0; k < count; k++)
        {
            var row = new Rect(area.x, area.y + k * rowH, area.width, rowH);
            string name = list[k] != null ? (k + 1) + ". " + EventActionCatalog.NameOf(list[k].GetType()) : (k + 1) + ".";
            GUI.Label(new Rect(row.x, row.y, labelW - 4.0f, rowH), (list[k] != null && list[k].StartWithPrevious ? "⇉" : "") + name, EditorStyles.miniLabel);
            float x0 = barX + starts[k] * scale;
            float w = Mathf.Max(2.0f, lens[k] * scale);
            var bar = new Rect(x0, row.y + 2.0f, w, rowH - 4.0f);
            EditorGUI.DrawRect(bar, measured[k] ? Measured : Est);
            if(lens[k] > 0.0f && w > 26.0f) { GUI.Label(bar, lens[k].ToString("0.0") + "秒", EditorStyles.miniLabel); }

            if(fields[k] == null || measured[k]) { continue; }
            // 右の端を引っぱる
            var handle = new Rect(bar.xMax - 3.0f, bar.y - 1.0f, 7.0f, bar.height + 2.0f);
            EditorGUI.DrawRect(new Rect(bar.xMax - 1.0f, bar.y, 2.0f, bar.height), Edge);
            EditorGUIUtility.AddCursorRect(handle, MouseCursor.ResizeHorizontal);
            int id = GUIUtility.GetControlID(FocusType.Passive, handle);
            switch(e.GetTypeForControl(id))
            {
                case EventType.MouseDown:
                    if(handle.Contains(e.mousePosition) && e.button == 0) { GUIUtility.hotControl = id; e.Use(); }
                    break;
                case EventType.MouseDrag:
                    if(GUIUtility.hotControl == id)
                    {
                        float sec = Mathf.Max(0.0f, Mathf.Round((e.mousePosition.x - x0) / scale / 0.05f) * 0.05f);
                        sos[k].Update();
                        SerializedProperty f = sos[k].FindProperty(fields[k].propertyPath);
                        f.floatValue = sec;
                        sos[k].ApplyModifiedProperties();
                        e.Use();
                    }
                    break;
                case EventType.MouseUp:
                    if(GUIUtility.hotControl == id) { GUIUtility.hotControl = 0; e.Use(); }
                    break;
            }
        }
        GUI.Label(new Rect(barX, area.y + rowH * count + 1.0f, barW, 16.0f), "合計 約 " + t.ToString("0.0") + " 秒" + (hasMeasure ? "（緑は最後の再生で測った長さ）" : ""), EditorStyles.miniLabel);
    }
}
