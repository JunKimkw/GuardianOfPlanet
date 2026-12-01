using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// 강화석 그림 = 유리 코어 큐브 (2026-12-01 사용자 "1 유리 코어 큐브로 게임에 넣어 줘", previews/used/stone_cube3.png · tools/art/stone_core_export.py)
//  예전 그림: 일반 ore_001 · 레어 ore_020 · 에픽 ore_016 · 유니크 ore_003 · 전설 ore_021 · 고대 Pixel_planets 달 (장면 안 강화석 칸 약 90곳에 박혀 있어요)
//  → 장면을 바꾸지 않고, 시작할 때 '예전 강화석 그림을 쓰는 Image' 를 모두 찾아 새 그림 Resources/RemasterUI/stone_core{0 일반 ~ 5 고대} 로 바꿔요
//   예전 그림은 StageManager.stoneObjs (강화석 종류마다 하나, 'Stone Image' · 유니크만 'EquipImage') 에서 읽어요 → 그 그림과 같은 Sprite 만 바꿔요
//   나중에 코드로 만드는 칸(StoneSprite)은 stoneObjs 그림을 읽으니 같이 바뀌어요 · 끄기: Tuning stone_core_icons 0 (다시 시작)
public static class StoneIconSwap
{
    static readonly Dictionary<Sprite, Sprite> map = new Dictionary<Sprite, Sprite>();
    static bool done;

    public static Sprite Core(int grade) => Resources.Load<Sprite>("RemasterUI/stone_core" + Mathf.Clamp(grade, 0, 5));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void OnLoad() { done = false; map.Clear(); Apply(); }

    // 장면이 다 뜬 뒤 한 번 (StageManager 가 없으면 다음에 다시 불러요)
    public static void Apply()
    {
        if(done || Tuning.Get("stone_core_icons", 1f) <= 0f) return;
        var sm = StageManager.instance;
        if(sm == null || sm.stoneObjs == null) return;
        map.Clear();
        for(int i = 0; i < sm.stoneObjs.Length && i < 6; i++) {
            if(sm.stoneObjs[i] == null) continue;
            int grade = 5 - i;   // TypeOfStone 0 고대 ~ 5 일반
            var nw = Core(grade); if(nw == null) continue;
            foreach(var img in sm.stoneObjs[i].GetComponentsInChildren<Image>(true))
                if((img.name == "Stone Image" || img.name == "EquipImage") && img.sprite != null && !map.ContainsKey(img.sprite)) { map[img.sprite] = nw; break; }
        }
        if(map.Count == 0) return;
        int n = 0;
        foreach(var img in Resources.FindObjectsOfTypeAll<Image>()) {
            if(img == null || img.sprite == null || !img.gameObject.scene.IsValid()) continue;
            if(map.TryGetValue(img.sprite, out var to)) { img.sprite = to; img.preserveAspect = true; n++; }
        }
        // 옛 합성 창(MergeManager)은 보상 그림을 배열에서 다시 넣어요 → 배열도 바꿔요
        foreach(var mm in Resources.FindObjectsOfTypeAll<MergeManager>()) {
            if(mm == null || mm.stoneSprites == null || !mm.gameObject.scene.IsValid()) continue;
            for(int i = 0; i < mm.stoneSprites.Length; i++) if(mm.stoneSprites[i] != null && map.TryGetValue(mm.stoneSprites[i], out var to2)) { mm.stoneSprites[i] = to2; n++; }
        }
        done = true;
        Debug.Log($"[강화석 그림] 유리 코어 큐브로 {n}칸 바꿨어요 (예전 그림 {map.Count}종)");
    }
}
