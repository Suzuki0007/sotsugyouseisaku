// S05「壊れた音楽生物を直す」：Stage1_4W をそのまま写し、写しの出口だけ S04_3（分かれ道）へ変える。元の Stage1_4W は読むだけで変えない。元を直したらこのレシピを流し直す
// @helpers
const string Src = "Assets/Scenes/Stage1_4W.unity", Dst = "Assets/Scenes/Tiledmap_Stage/S05.unity";
OpenSceneSafe("Assets/Scenes/Tiledmap_Stage/S01.unity");   // 写す先を開いたまま上書きしない
System.IO.File.Copy(Src, Dst, true); UnityEditor.AssetDatabase.ImportAsset(Dst, UnityEditor.ImportAssetOptions.ForceUpdate);
var sc = OpenSceneSafe(Dst); int n = 0;
foreach (var root in sc.GetRootGameObjects()) foreach (var a in root.GetComponentsInChildren<SceneChangeEventAction>(true)) { var so = new UnityEditor.SerializedObject(a); if (so.FindProperty("sceneName").stringValue != "Stage1_4") continue; so.FindProperty("sceneName").stringValue = "S04_3"; so.FindProperty("spawnPointId").stringValue = "S04_3_FromWest"; so.ApplyModifiedPropertiesWithoutUndo(); n++; }
if (n != 1) throw new System.Exception("exit count " + n);
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(sc); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(sc);
var bs = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>(UnityEditor.EditorBuildSettings.scenes); if (!bs.Exists(s => s.path == Dst)) { bs.Add(new UnityEditor.EditorBuildSettingsScene(Dst, true)); UnityEditor.EditorBuildSettings.scenes = bs.ToArray(); }
return "copied; exits changed: " + n;