// Tiledmap_Stage 用のタイトル（Title.unity の写し。はじめから＝S01）。シーンの名前は重ならないように Title_Tiledmap。何度流しても同じ（写しがあれば欄だけ直す）
// @helpers
const string Path = "Assets/Scenes/Tiledmap_Stage/Title_Tiledmap.unity";
if (UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(Path) == null) UnityEditor.AssetDatabase.CopyAsset("Assets/Scenes/Title.unity", Path);
var scene = OpenSceneSafe(Path);
var menu = UnityEngine.Object.FindAnyObjectByType<TitleMenu>(UnityEngine.FindObjectsInactive.Include);
SetProp(menu, "firstScene", "S01"); SetProp(menu, "firstSpawnPointId", "S01_Entrance");
UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene); UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene);
var list = new System.Collections.Generic.List<UnityEditor.EditorBuildSettingsScene>(UnityEditor.EditorBuildSettings.scenes);
if (!list.Exists(s => s.path == Path)) { list.Add(new UnityEditor.EditorBuildSettingsScene(Path, true)); UnityEditor.EditorBuildSettings.scenes = list.ToArray(); UnityEditor.AssetDatabase.SaveAssets(); }
Log.Append("title -> S01 / build scenes ").Append(list.Count).Append("\n");
return Log.ToString();