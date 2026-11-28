using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Hierarchy 정리 (2026-11-28 사용자: "필요 없는 object 다 해 줘" → 지우기는 사용자가 직접 누르게)
// - 후보 = tools/hierarchy_audit.js 로 찾은 '꺼져 있고 장면의 아무것도 가리키지 않는' 묶음 (코드에 이름이 나오는 건 뺐어요)
// - 메뉴 1 = 보기만 (콘솔 + 선택), 메뉴 2 = 묻고 지우기 (Ctrl+Z 로 되돌릴 수 있어요, 장면 저장은 직접)
public static class HierarchyCleanup
{
    static readonly string[] Candidates = {
        "Canvas/Tabs Above Buttons/Notification/Update Info",   // 15개, 예전 업데이트 안내 (꺼짐)
        "Canvas/Lobby/Middle/Lab",                               // 3개, 연구소 버튼 (꺼짐, 연구소 화면도 꺼짐)
        "Canvas/TestButton",                                     // 2개, 예전 테스트 버튼 (꺼짐)
        "PlayerService/Clouds/CloudCode",                        // 1개 (꺼짐)
    };

    static GameObject FindPath(string path)
    {
        var parts = path.Split('/');
        for(int s = 0; s < SceneManager.sceneCount; s++) {
            foreach(var root in SceneManager.GetSceneAt(s).GetRootGameObjects()) {
                if(root.name != parts[0]) continue;
                var t = parts.Length == 1 ? root.transform : root.transform.Find(string.Join("/", parts, 1, parts.Length - 1));
                if(t != null) return t.gameObject;
            }
        }
        return null;
    }

    static int Count(Transform t) { int n = 1; foreach(Transform c in t) n += Count(c); return n; }

    [MenuItem("우주수호자/Hierarchy 정리/1. 지울 후보 보기 (지우지 않아요)")]
    static void Show()
    {
        var sb = new StringBuilder("[Hierarchy 정리] 지울 후보\n");
        var sel = new List<Object>();
        foreach(var p in Candidates) {
            var go = FindPath(p);
            if(go == null) { sb.AppendLine($"  (없음) {p}"); continue; }
            sb.AppendLine($"  {Count(go.transform)}개  {(go.activeSelf ? "[켜져 있음! 확인 필요] " : "")}{p}");
            sel.Add(go);
        }
        Debug.Log(sb.ToString());
        Selection.objects = sel.ToArray();
    }

    [MenuItem("우주수호자/Hierarchy 정리/2. 후보 지우기 (Ctrl+Z 가능)")]
    static void Delete()
    {
        var list = new List<GameObject>();
        int total = 0;
        foreach(var p in Candidates) { var go = FindPath(p); if(go != null && !go.activeSelf) { list.Add(go); total += Count(go.transform); } }
        if(list.Count == 0) { EditorUtility.DisplayDialog("Hierarchy 정리", "지울 후보가 없어요 (이미 지웠거나 켜져 있어요).", "확인"); return; }
        if(!EditorUtility.DisplayDialog("Hierarchy 정리", $"꺼져 있고 아무도 쓰지 않는 묶음 {list.Count}개 (오브젝트 {total}개)를 지울까요?\nCtrl+Z 로 되돌릴 수 있고, 장면 저장은 직접 해요.", "지우기", "취소")) return;
        Undo.SetCurrentGroupName("Hierarchy 정리");
        foreach(var go in list) { var sc = go.scene; Undo.DestroyObjectImmediate(go); EditorSceneManager.MarkSceneDirty(sc); }
        Debug.Log($"[Hierarchy 정리] {list.Count}묶음 · {total}개 지움 (Ctrl+Z 로 되돌리기, 장면 저장은 직접)");
    }
}
