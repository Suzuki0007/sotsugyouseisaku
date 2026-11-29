/*********************************************************************/
// * \file   PlayFocusSwitch.cs
// * \brief  テストの再生の間だけ、ゲームビューを「フォーカスを取らずに再生（Play Unfocused）」にする（Unity を前に出さない）。終わったら元に戻す
// *
// * \author uh
/*********************************************************************/

using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// テストの再生の間だけ、ゲームビューのフォーカスを取らない（Claude の道具用。unity-playtest の start.ps1／end.ps1 が呼ぶ）
/// </summary>
///
/// ・ゲームビューの「最大化して再生」「フォーカスして再生」は、再生を始めると Unity のウィンドウを前に出す。ほかの作業をしている人の邪魔になるので、テストの間だけ「フォーカスを取らない」にする
/// ・元の設定は EditorPrefs に覚え、Restore で戻す（ユーザーが自分で遊ぶときの設定は変えない）
/// ・設定の欄は Unity の内部（PlayModeView.enterPlayModeBehavior）なので、リフレクションで読む。見つからなければ何もしない
public static class PlayFocusSwitch
{
    private const string PrefKey = "CT_Claude_PlayModeBehavior";

    /// <summary> フォーカスを取らない設定にする（元の値を覚える）。結果の文字を返す </summary>
    public static string SetUnfocused()
    {
        if(!TryGet(out Type viewType, out PropertyInfo prop, out Type enumType)) { return "play focus: not supported"; }
        UnityEngine.Object[] views = Resources.FindObjectsOfTypeAll(viewType);
        if(views.Length == 0) { return "play focus: no game view"; }
        object current = prop.GetValue(views[0]);
        if(!EditorPrefs.HasKey(PrefKey)) { EditorPrefs.SetString(PrefKey, current.ToString()); }
        object unfocused = Enum.Parse(enumType, "PlayUnfocused");
        foreach(UnityEngine.Object v in views) { prop.SetValue(v, unfocused); }
        return "play focus: " + current + " -> PlayUnfocused";
    }

    /// <summary>
    /// 再生が始まったあとで、元が「最大化して再生」ならゲームビューを Unity の中で最大化する
    /// （撮影の大きさ＝見た目の基準の画像を前と同じにするため。フォーカスは取らない）
    /// </summary>
    public static string MaximizeIfWas()
    {
        if(EditorPrefs.GetString(PrefKey, "") != "PlayMaximized") { return "play focus: not maximized"; }
        if(!TryGet(out Type viewType, out _, out _)) { return "play focus: not supported"; }
        PropertyInfo max = viewType.GetProperty("maximized", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if(max == null) { return "play focus: no maximized"; }
        foreach(UnityEngine.Object v in Resources.FindObjectsOfTypeAll(viewType)) { max.SetValue(v, true); break; }
        return "play focus: game view maximized";
    }

    /// <summary> 覚えた元の設定に戻す（最大化したゲームビューは元の大きさへ） </summary>
    public static string Restore()
    {
        if(!EditorPrefs.HasKey(PrefKey)) { return "play focus: nothing to restore"; }
        string saved = EditorPrefs.GetString(PrefKey);
        EditorPrefs.DeleteKey(PrefKey);
        if(!TryGet(out Type viewType, out PropertyInfo prop, out Type enumType)) { return "play focus: not supported"; }
        PropertyInfo max = viewType.GetProperty("maximized", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
        if(max != null) { foreach(UnityEngine.Object v in Resources.FindObjectsOfTypeAll(viewType)) { if((bool)max.GetValue(v)) { max.SetValue(v, false); } } }
        object value = Enum.Parse(enumType, saved);
        foreach(UnityEngine.Object v in Resources.FindObjectsOfTypeAll(viewType)) { prop.SetValue(v, value); }
        return "play focus: restored " + saved;
    }

    //=====================================================================
    // テストの実行中に前に出たら、元のウィンドウへ返す（撮影などで Unity が前に出るため）
    //=====================================================================

#if UNITY_EDITOR_WIN
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr h);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
#endif

    private static IntPtr remembered = IntPtr.Zero;
    private static double nextCheck;

    /// <summary> 今前にあるウィンドウを覚える（Unity なら覚えない＝ユーザーが Unity を使っている） </summary>
    public static void RememberForeground()
    {
        remembered = IntPtr.Zero;
#if UNITY_EDITOR_WIN
        IntPtr h = GetForegroundWindow();
        if(h != IntPtr.Zero && !IsOwn(h)) { remembered = h; }
#endif
    }

    /// <summary> Unity が前に出ていたら、覚えたウィンドウへ返す（0.5 秒に 1 回だけ見る） </summary>
    public static void KeepForeground()
    {
#if UNITY_EDITOR_WIN
        if(remembered == IntPtr.Zero || EditorApplication.timeSinceStartup < nextCheck) { return; }
        nextCheck = EditorApplication.timeSinceStartup + 0.5;
        IntPtr h = GetForegroundWindow();
        if(h != remembered && IsOwn(h)) { SetForegroundWindow(remembered); }
#endif
    }

    /// <summary> 覚えたウィンドウを忘れる </summary>
    public static void ForgetForeground() { remembered = IntPtr.Zero; }

#if UNITY_EDITOR_WIN
    private static bool IsOwn(IntPtr h)
    {
        GetWindowThreadProcessId(h, out uint pid);
        return pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    }
#endif

    private static bool TryGet(out Type viewType, out PropertyInfo prop, out Type enumType)
    {
        Assembly asm = typeof(EditorWindow).Assembly;
        viewType = asm.GetType("UnityEditor.PlayModeView");
        enumType = asm.GetType("UnityEditor.PlayModeView+EnterPlayModeBehavior");
        prop = viewType != null ? viewType.GetProperty("enterPlayModeBehavior", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance) : null;
        return viewType != null && enumType != null && prop != null;
    }
}
