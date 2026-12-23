using UnityEngine; using UnityEditor; using System.Linq;
foreach (var n in new[]{"Game table","Game chair","Game lamp","Prize shelf"}) foreach (var e in new[]{".prefab"," meshes.asset"}) AssetDatabase.DeleteAsset($"Assets/Models/{n}{e}");
string t = "";
foreach (var p in People.Friends) t += Model.Report(People.Build(p), 90000) + "\n";
return t + Model.Report(Host.Build(), 90000);
