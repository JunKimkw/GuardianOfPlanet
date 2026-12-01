using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Hierarchy 정리
//  1차 (2026-11-28): 꺼져 있고 아무도 안 쓰는 묶음
//  2차 (2026-12-01 사용자 "연구소 · 옛 광산 UI · 옛 메인 UI · 타워·Traits 다 차근차근 오류 안 나게"):
//   단계마다 코드를 먼저 고쳐 두었어요 (지운 칸은 건너뛰기 · 타워 쉬는 모드 · 튜토리얼 광산 안내 건너뛰기 · 총알 풀 빈 칸 건너뛰기)
//   밖에서 가리키는 칸 전부 = node tools/scene_group_refs.js <단계> (작업 폴더) · 보고서 Hierarchy_정리_2차.md
//  메뉴: 단계마다 '보기'(콘솔 + 선택, 지우지 않아요) · '지우기'(묻고 지워요, Ctrl+Z 가능, 장면 저장은 직접)
//  튜토리얼(Canvas2/Tutorial) 안의 광산 버튼 · 그림은 지우지 않아요 — 튜토리얼 배열 칸이 빠지면 튜토리얼이 멈춰요 (광산이 없으면 그 단계를 건너뛰어요)
public static class HierarchyCleanup
{
    static readonly (string name, string[] paths)[] Stages = {
        ("0 빈 물건", new[] {
            "Canvas/Lobby/Middle/Lab",                               // 연구소 버튼 (꺼짐)
            "PlayerService/Clouds/CloudCode",                        // (꺼짐)
        }),
        ("1 연구소", new[] {
            "Canvas/LabGUI", "Canvas2/Lab", "Canvas/Lobby/Middle/Lab", "Grids/Grid/Lab", "ScriptsObjects/Managers/LabManager",
        }),
        ("2 특성 (Traits)", new[] {
            "Canvas/Tabs/Traits", "Canvas/Bottom Buttons/Trait Shop",   // 아래 버튼 목록(ButtonGroup.objectsToSwap)의 Traits 칸도 같이 빼요
        }),
        ("3 타워", new[] {
            "Canvas/Tabs Above Buttons/Tower", "Canvas/Tabs Above Buttons/Alerts/Tower Not Opened", "Canvas/Lobby/Middle/Tower",   // TowerManager 는 남겨요 (쉬는 모드 · 밀린 보상)
        }),
        ("4 광산", new[] {
            "Canvas/MineUIs", "Canvas2/Mine", "In Game Objects/Stones(Mine)", "Mine Objects", "ScriptsObjects/Managers/MineManager", "ScriptsObjects/Managers/MinerManager",
            "Canvas/MineTouchScreen", "Grids/Grid/Mine", "Canvas/RailTopSpawn", "Canvas/Lobby/Middle/Mine", "Canvas/Tabs Above Buttons/Achievement/OreEarnTab",
        }),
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

    static List<GameObject> Collect(int stage, StringBuilder sb, out int total)
    {
        var list = new List<GameObject>(); total = 0;
        foreach(var p in Stages[stage].paths) {
            var go = FindPath(p);
            if(go == null) { sb?.AppendLine($"  (없음 · 이미 지웠어요) {p}"); continue; }
            if(list.Contains(go)) continue;
            int n = Count(go.transform); total += n;
            sb?.AppendLine($"  {n}개  {(go.activeSelf ? "(켜짐) " : "")}{p}");
            list.Add(go);
        }
        return list;
    }

    static void Show(int stage)
    {
        var sb = new StringBuilder($"[Hierarchy 정리] {Stages[stage].name} — 지울 묶음\n");
        var list = Collect(stage, sb, out int total);
        sb.AppendLine($"  합계 {list.Count}묶음 · {total}개");
        Debug.Log(sb.ToString());
        Selection.objects = list.ToArray();
    }

    static void Delete(int stage)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) { EditorUtility.DisplayDialog("Hierarchy 정리", "플레이를 멈춘 뒤에 지워 주세요 (플레이 중에 지운 건 남지 않아요).", "확인"); return; }
        var sb = new StringBuilder();
        var list = Collect(stage, sb, out int total);
        if(list.Count == 0) { EditorUtility.DisplayDialog("Hierarchy 정리", $"{Stages[stage].name}: 지울 게 없어요 (이미 지웠어요).", "확인"); return; }
        if(!EditorUtility.DisplayDialog("Hierarchy 정리", $"{Stages[stage].name}\n{list.Count}묶음 · {total}개를 지울까요?\n\n{sb}\nCtrl+Z 로 되돌릴 수 있어요. 장면 저장(Ctrl+S)은 직접 해요.", "지우기", "취소")) return;
        Undo.SetCurrentGroupName("Hierarchy 정리 " + Stages[stage].name);
        int ug = Undo.GetCurrentGroup();
        var del = new HashSet<GameObject>(list);
        // 아래 버튼 목록: 지울 창 칸을 빼요 (버튼 순서 = 창 순서라 Trait Shop 과 Traits 칸을 같이 빼야 장비 · 뽑기가 맞게 열려요)
        foreach(var bg in Object.FindObjectsByType<ButtonGroup>(FindObjectsInactive.Include)) {
            if(bg.objectsToSwap == null) continue;
            bool hit = bg.objectsToSwap.Any(o => o != null && del.Any(d => o.transform.IsChildOf(d.transform)));
            if(!hit) continue;
            Undo.RecordObject(bg, "ButtonGroup 칸 빼기");
            int before = bg.objectsToSwap.Count;
            bg.objectsToSwap.RemoveAll(o => o != null && del.Any(d => o.transform.IsChildOf(d.transform)));
            EditorUtility.SetDirty(bg);
            Debug.Log($"[Hierarchy 정리] {bg.name} 버튼 목록 창 칸 {before} → {bg.objectsToSwap.Count}");
        }
        foreach(var go in list) { if(go == null) continue; var sc = go.scene; Undo.DestroyObjectImmediate(go); EditorSceneManager.MarkSceneDirty(sc); }
        Undo.CollapseUndoOperations(ug);
        Debug.Log($"[Hierarchy 정리] {Stages[stage].name}: {list.Count}묶음 · {total}개 지움 (Ctrl+Z 로 되돌리기, 장면 저장은 직접)\n{sb}");
    }

    [MenuItem("우주수호자/Hierarchy 정리/0 빈 물건 - 보기")] static void S0() => Show(0);
    [MenuItem("우주수호자/Hierarchy 정리/0 빈 물건 - 지우기")] static void D0() => Delete(0);
    [MenuItem("우주수호자/Hierarchy 정리/1 연구소 - 보기")] static void S1() => Show(1);
    [MenuItem("우주수호자/Hierarchy 정리/1 연구소 - 지우기")] static void D1() => Delete(1);
    [MenuItem("우주수호자/Hierarchy 정리/2 특성 (Traits) - 보기")] static void S2() => Show(2);
    [MenuItem("우주수호자/Hierarchy 정리/2 특성 (Traits) - 지우기")] static void D2() => Delete(2);
    [MenuItem("우주수호자/Hierarchy 정리/3 타워 - 보기")] static void S3() => Show(3);
    [MenuItem("우주수호자/Hierarchy 정리/3 타워 - 지우기")] static void D3() => Delete(3);
    [MenuItem("우주수호자/Hierarchy 정리/4 광산 - 보기")] static void S4() => Show(4);
    [MenuItem("우주수호자/Hierarchy 정리/4 광산 - 지우기")] static void D4() => Delete(4);
}
