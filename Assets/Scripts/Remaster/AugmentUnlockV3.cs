using System.Collections.Generic;
using UnityEngine;

// 증강 v3 6단계 (2026-12-02): 열림 · 출발 보너스 (증강_재설계_v3.md '열리는 방법' · '주 키워드 · 출발 보너스')
//  열림은 따로 저장하지 않고 기록에서 계산해요: 인정 환생 수 · 깬 관문 · 행성 클리어 · 보스 도감. 개발용 Tuning aug_unlock_all 1 = 모두 열림
//  인정 환생 = 최고 기록의 90% 이상까지 간 환생 (첫 환생은 늘 인정) — 새 저장 칸 GameData.aug3Rebirths
//  주 키워드 = 원정 준비 창 축복 칸에서 고른 키워드 (열린 신 = 축복 ×2 + 주 키워드 · 잠긴 신 = 주 키워드만 · 안 고르거나 풍요 = 지난 원정에서 가장 많이 모은 키워드)
public partial class AugmentManager
{
    // 인정 환생 2번째부터 1장씩 (순서대로) — 키워드마다 첫 다리가 먼저
    static readonly string[] RebirthUnlockOrder = {
        "critbolt", "frostveil", "soulhaste", "lightrod", "crisis", "souldischarge", "bellows", "trophy",
        "icicle", "tundra", "shieldcurrent", "siege", "indomitable", "soulhunter", "secondhand", "drive",
        "weakspot", "supercond", "coil", "temper", "armor", "mass", "rewind", "ambush",
    };
    // 신의 관문 첫 돌파 (관문 번호 → 카드). 축복은 BlessingGate 그대로
    static readonly Dictionary<string, int> GateUnlock = new Dictionary<string, int> {
        { "godsgift", 1 }, { "artemis", 2 }, { "guidestar", 3 }, { "anvil", 4 }, { "hecate", 5 }, { "elite", 6 }, { "forbidden", 7 }, { "apollo", 8 },
        { "demeter", 9 }, { "northwind", 10 }, { "berserker", 11 }, { "barrier", 12 }, { "omen", 13 }, { "scales", 14 }, { "zeus", 15 }, { "timecompress", 16 },
        { "bossrush", 17 }, { "bounty", 18 }, { "twinstar", 19 }, { "chronos", 20 }, { "onewell", 21 }, { "omnivore", 23 }, { "rewrite", 26 }, { "hourglass", 30 },
    };

    int aug3Rebirths;        // 인정 환생 수 (저장)
    int aug3LastTopKw;       // 지난 원정에서 가장 많이 모은 키워드 (+1, 0 = 없음 · 저장)
    readonly HashSet<string> aug3Seen = new HashSet<string>();   // 원정 창에서 본 열린 카드 (새로 열린 카드 빨간 점, 저장)
    public int RecognizedRebirths => aug3Rebirths;

    static bool UnlockAll => Tuning.Get("aug_unlock_all", 0f) > 0f;
    public bool UnlockedV3(AugmentDef d)
    {
        if(d == null) return false;
        if(!AugmentDefs.V3 || d.open || UnlockAll || d.tag == AugTag.Weapon || d.planetOnly) return true;
        int i = System.Array.IndexOf(RebirthUnlockOrder, d.id);
        if(i >= 0) return aug3Rebirths - 1 > i;   // 인정 환생 2번째 = 첫 장
        if(GateUnlock.TryGetValue(d.id, out int g)) return clearedGates.Contains(g);
        if(d.id == "extraarms") return PlanetsClearedCount() >= 3;
        if(d.id == "laststar") return BossGoldCount() >= 6;
        return true;
    }
    // 키워드 창 · 고르기 창에 보여 줄 여는 조건
    public string UnlockText(AugmentDef d)
    {
        if(d == null || UnlockedV3(d)) return "";
        int i = System.Array.IndexOf(RebirthUnlockOrder, d.id);
        if(i >= 0) return $"인정 환생 {i + 2}번에 열려요 (지금 {aug3Rebirths}번)";
        if(GateUnlock.TryGetValue(d.id, out int g)) return $"{g}번째 신의 관문 첫 돌파 ({ExpeditionZones.PlanetName(g - 1)})";
        if(d.id == "extraarms") return $"행성 3곳 클리어 (지금 {PlanetsClearedCount()}곳)";
        if(d.id == "laststar") return $"보스 도감 골드 등급 6종 (지금 {BossGoldCount()}종)";
        return "";
    }
    static int PlanetsClearedCount()
    {
        var sm = StageManager.instance;
        if(sm == null || sm.planets == null) return 0;
        int n = 0;
        foreach(var p in sm.planets) if(p != null && p.PlanetCleared) n++;
        return n;
    }
    static int BossGoldCount()
    {
        var cm = CollectionManager.Instance;
        if(cm == null || cm.CollectionDatas == null) return 0;
        int n = 0;
        foreach(var c in cm.CollectionDatas) if(c != null && c._typeofEnemy == CollectionData.typeofEnemy.boss && c.grade >= CollectionData.Grade.Gold) n++;
        return n;
    }

    // 새로 열린 카드 이름 (기록이 바뀌기 전 열림 목록과 비교) — 관문 첫 돌파 · 환생 알림 끝에 한 줄
    HashSet<string> UnlockSnapshot()
    {
        var s = new HashSet<string>();
        if(!AugmentDefs.V3) return s;
        foreach(var d in AugmentDefs.All) if(UnlockedV3(d)) s.Add(d.id);
        return s;
    }
    string NewUnlockLine(HashSet<string> before)
    {
        if(!AugmentDefs.V3 || before == null) return "";
        var names = new List<string>();
        foreach(var d in AugmentDefs.All) if(!before.Contains(d.id) && UnlockedV3(d)) names.Add(d.name);
        return names.Count > 0 ? "\n새 증강: " + string.Join(" · ", names) : "";
    }
    // 원정 창 증강 칸 빨간 점: 열렸는데 아직 원정 창에서 못 본 카드가 있으면
    //  (매 프레임 불려서 1초마다만 다시 세요)
    float unseenAt = -9f; bool unseenCache;
    public bool HasUnseenUnlock
    {
        get {
            if(!AugmentDefs.V3 || UnlockAll) return false;
            if(Time.unscaledTime - unseenAt < 1f) return unseenCache;
            unseenAt = Time.unscaledTime; unseenCache = false;
            foreach(var d in AugmentDefs.All) if(!d.open && d.tag != AugTag.Weapon && !d.planetOnly && UnlockedV3(d) && !aug3Seen.Contains(d.id)) { unseenCache = true; break; }
            return unseenCache;
        }
    }
    public void MarkUnlocksSeen() { foreach(var d in AugmentDefs.All) if(!d.open && UnlockedV3(d)) aug3Seen.Add(d.id); unseenAt = -9f; }

    // 환생할 때: 인정 환생 · 지난 원정에서 가장 많이 모은 키워드 (ResetExpeditionState 전에)
    void NoteRebirthV3()
    {
        if(!AugmentDefs.V3) return;
        bool recognized = rebirthCount == 0 || CurrentStage >= Mathf.CeilToInt(bestStage * Tuning.Get("aug_rebirth_recog", 0.9f));
        if(recognized) aug3Rebirths++;
        AugTag? top = null; int topN = 0;
        foreach(var t in AugmentDefs.MainTags) if(TagCount(t) > topN) { topN = TagCount(t); top = t; }
        aug3LastTopKw = top.HasValue ? (int)top.Value + 1 : 0;
        Debug.Log($"[증강 v3] 환생 {(recognized ? "인정" : "인정 안 됨 (최고 기록의 90% 아래)")} → 인정 환생 {aug3Rebirths}번 · 지난 키워드 {(top.HasValue ? AugmentDefs.TagName(top.Value) : "없음")}");
    }

    // 환생 창 한 줄: 이번 환생이 인정되는지 · 아니면 몇 스테이지 더 (최고 기록의 90%)
    public string RebirthRecogLine(int stage)
    {
        bool more = aug3Rebirths - 1 < RebirthUnlockOrder.Length;   // 아직 환생으로 열 카드가 남았어요
        if(!more) return "환생으로 여는 증강은 모두 열렸어요";
        int need = rebirthCount == 0 ? 0 : Mathf.CeilToInt(bestStage * Tuning.Get("aug_rebirth_recog", 0.9f));
        if(stage >= need) return $"이번 환생은 증강 해금에 들어가요 (인정 환생 {aug3Rebirths} → {aug3Rebirths + 1}번)";
        return $"증강 해금까지 {need - stage:N0}스테이지 (최고 기록의 90% · {need:N0})";
    }
    // 환생 창 B 알약 (2026-12-02 사용자 "B 로 해 줘" — 긴 줄 대신 짧게): 1 = 초록 (인정 환생) · 2 = 회색 (아직) · 0 = 안 보임 (환생 증강 다 열림)
    //  인정 환생 2번째부터 1장씩 열려요 (첫 환생은 늘 인정이지만 여는 카드는 없어요 — UnlockedV3 와 같은 규칙)
    public (int kind, string text) RebirthRecogChip(int stage)
    {
        if(aug3Rebirths - 1 >= RebirthUnlockOrder.Length) return (0, null);
        int need = rebirthCount == 0 ? 0 : Mathf.CeilToInt(bestStage * Tuning.Get("aug_rebirth_recog", 0.9f));
        if(stage >= need) return (1, $"인정 환생 {aug3Rebirths + 1}번째" + (aug3Rebirths >= 1 ? " · 새 증강 1장이 열려요" : ""));
        return (2, $"증강 해금까지 {need - stage:N0}스테이지 더");
    }

    // 축복 (열린 신만 ×2) · 주 키워드 (잠긴 신도 · 풍요 · 없음이면 지난 원정 키워드)
    //  (2026-12-02 축복 없앰 — BlessingsOn 0 이면 2배 · 고른 신 둘 다 안 써요, 주 키워드 = 지난 원정 키워드만)
    bool BlessingOnV3 => BlessingsOn && blessing >= 0 && BlessingUnlocked((AugTag)blessing);
    AugTag? StartKeywordV3()
    {
        if(BlessingsOn && blessing >= 0 && (AugTag)blessing != AugTag.Treasure && AugmentDefs.IsKeywordV3Public((AugTag)blessing)) return (AugTag)blessing;
        return aug3LastTopKw > 0 ? (AugTag)(aug3LastTopKw - 1) : (AugTag?)null;
    }
    // 건너뛴 고르기 1개: 주 키워드 카드 (다리 포함) 안 가진 것 → 레벨업 → 다 최대면 아무거나 (풍요 포함) · 등급은 평소처럼 · 규칙은 안 들어와요
    AugmentDef RollStartV3(AugTag? kw, int minGrade)
    {
        AugmentDef d = null;
        if(kw.HasValue) d = RollV3(out _, minGrade, kw);
        return d ?? RollV3(out _, minGrade, null);
    }
    // 첫 선물 (환생 트리 2번): 주 키워드에서 · 3레벨 = 그 신의 전설 (잠겼으면 그 키워드 금 2장)
    void GrantFirstGiftV3(int treeLv, List<string> got)
    {
        var kw = StartKeywordV3();
        if(treeLv >= 3 && kw.HasValue) {
            var legend = AugmentDefs.All.Find(x => x.tag == kw.Value && x.grade == AugGrade.Prism);
            if(legend != null && UnlockedV3(legend) && Level(legend.id) == 0) { Apply(legend, false); got.Add(legend.name); return; }
            for(int i = 0; i < 2; i++) { var g = RollStartV3(kw, (int)AugGrade.Gold); if(g != null) { Apply(g, false); got.Add(g.name); } }
            return;
        }
        var d = RollStartV3(kw, treeLv - 1);
        if(d != null) { Apply(d, false); got.Add(d.name); }
    }
}
