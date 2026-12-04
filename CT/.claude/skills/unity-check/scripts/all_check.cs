// check.ps1 -All: everything after the recompile in ONE call (12-04: each call to the Editor costs about 1.1 s).
//   1. scene check (open scenes + project checks; same as scene_check.cs)
//   2. Build Settings: every scene's GUID resolves to a file, the stored path matches it, no duplicates
//      (12-04 merge: a renamed folder left stale paths and one scene silently dropped out of the list)
//   3. quick reference (Docs/早見表（自動）.md) when the line below says true (check.ps1 -QuickRef)
// Does not open or save scenes.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine.SceneManagement;

bool quickRef = false; // @QUICKREF

var sb = new StringBuilder();

// --- 1. scene check
var issues = new List<SceneChecker.Issue>();
var names = new List<string>();
for (int i = 0; i < SceneManager.sceneCount; i++)
{
    var s = SceneManager.GetSceneAt(i);
    if (s.isLoaded) { SceneChecker.CheckScene(s, issues); names.Add(string.IsNullOrEmpty(s.name) ? "(untitled)" : s.name); }
}
SceneChecker.CheckProject(issues);
int e = 0, w = 0, n = 0;
foreach (var it in issues)
{
    if (it.level == SceneChecker.Level.Error) e++;
    else if (it.level == SceneChecker.Level.Warning) w++;
    else n++;
}
sb.AppendLine("== scene check (scenes open in the Editor)");
sb.AppendLine("Scenes: " + string.Join(", ", names));
sb.AppendLine($"Error {e} / Warning {w} / Info {n}");
foreach (var it in issues)
{
    if (it.level == SceneChecker.Level.Info) continue;
    string where = string.IsNullOrEmpty(it.sceneName) ? "(project)" : it.sceneName;
    sb.AppendLine($"[{it.level}] {where} {it.objectPath} : {it.message}");
}

// --- 2. Build Settings
sb.AppendLine("== build settings");
var seen = new HashSet<string>();
int bad = 0;
var list = EditorBuildSettings.scenes;
foreach (var sc in list)
{
    string guid = sc.guid.ToString();
    string real = AssetDatabase.GUIDToAssetPath(sc.guid);
    if (string.IsNullOrEmpty(real) || !System.IO.File.Exists(real)) { sb.AppendLine("[Error] missing scene: " + sc.path + " (" + guid + ")"); bad++; continue; }
    if (real != sc.path) { sb.AppendLine("[Warning] stale path: " + sc.path + " -> " + real + " (fix: reassign EditorBuildSettings.scenes)"); bad++; }
    if (!seen.Add(guid)) { sb.AppendLine("[Warning] listed twice: " + real); bad++; }
}
// the file can hold entries the Editor dropped (12-04: S01 was in the file but not in the Editor's list)
string file = System.IO.File.ReadAllText("ProjectSettings/EditorBuildSettings.asset");
int inFile = System.Text.RegularExpressions.Regex.Matches(file, @"^\s+path:", System.Text.RegularExpressions.RegexOptions.Multiline).Count;
if (inFile != list.Length) { sb.AppendLine("[Warning] the file has " + inFile + " scenes, the Editor " + list.Length + " (an entry was dropped: compare the GUIDs)"); bad++; }
sb.AppendLine(bad == 0 ? ("ok (" + list.Length + " scenes)") : (bad + " problem(s)"));

// --- 3. quick reference
if (quickRef) { sb.AppendLine("== quick reference"); sb.AppendLine(QuickReferenceBuilder.Build()); }

return sb.ToString();
