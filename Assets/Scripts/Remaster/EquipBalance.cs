using System.Collections.Generic;
using UnityEngine;

// 장비의 힘 다시 맞추기 (2026-11-25 사용자 결정, 장비_설계서.md 1장)
// 시뮬레이터 tools/equip_balance.js 와 같은 계산이에요. 프리팹 숫자(baseOption)는 그대로 두고 여기서 새 능력치를 만들어요.
//  1. 장비마다 '원래 힘' = 공격력% + 깡공/5000 + 공속 a/(1-a) + 치명 확률/100 + 치명 피해 × 0.3
//  2. 같은 등급·같은 부위 안에서 원래 힘 순서로 품질 q (0 = 가장 나쁨 ~ 1 = 가장 좋음)
//  3. 5칸 목표 배율 M(q): q 0 → 이전 등급 평균, 0.5 → 그 등급 평균, 1 → 다음 등급 평균 × 0.95
//  4. 장비 1개의 몫 p = (M − 1) / 5 × 보정 k(q) 를 원래 능력치 비율대로 나눠요. 깡공은 공격력%로 합쳐요
//  5. 장비 공격력%는 최종 피해에 곱해요 (WeaponBase.HitDamage × DamageMul) → 언제 끼든 효과가 같아요
// 강화: 단계마다 오르는 비율 r 을 (1 + r)^α − 1 로 줄여서, 20강(중간 운)에 능력치가 equip_upgrade_max 배가 되게 해요
public static class EquipBalance
{
    static readonly float[] AVG = { 1.2f, 1.5f, 2f, 3f, 4.5f, 7f };
    const float NEXT_OF_TOP = 10f;
    const float CD_W = 0.3f, FLAT_W = 1f / 5000f;
    static readonly float[] AS_CAP = { 0.03f, 0.05f, 0.07f, 0.09f, 0.11f, 0.13f };     // 장비 하나 공속 최대 (넘는 몫은 공격력%로)
    static readonly float[] GOLD_CAP = { 0.05f, 0.1f, 0.2f, 0.35f, 0.5f, 0.8f };      // 골드·경험치% 최대 (원래 있던 장비만)
    // 탄속 → 방어 관통, 기절 → 보스 피해 (2026-11-25 사용자 승인 '4·C'). 원래 그 능력치가 있던 장비만, 등급별 최대 × (0.6 + 0.4 × 품질)
    static readonly float[] PEN_CAP = { 0.03f, 0.05f, 0.08f, 0.12f, 0.16f, 0.2f };    // 방어 관통 (0.1 = 10%, BulletSpeed 칸에 저장)
    static readonly float[] BOSS_CAP = { 5f, 8f, 12f, 18f, 25f, 35f };                // 보스 피해 % (StunPercent 칸에 저장, 1 = 1%)
    // 보정 k: 등급마다 q = 0 · 0.5 · 1 에서 5칸 배율이 목표가 되게 시뮬레이터로 찾은 값 (node tools/equip_balance.js 마지막 줄)
    // 잠재력(×1.0~2.0)은 Equips.cs 에서 가운데 값 1.5 로 나눠 평균 ×1 이라 이 값 그대로 맞아요 (2026-11-26 확인)
    static readonly float[,] KQ = {
        { 0.8321f, 0.928f, 1.0551f }, { 0.7271f, 0.8044f, 0.9317f }, { 0.7444f, 0.7551f, 0.8662f },
        { 0.6974f, 0.6695f, 0.7545f }, { 0.6692f, 0.7117f, 0.7905f }, { 0.6037f, 0.6302f, 0.8117f } };

    static float Lo(int g) => g == 0 ? 1.1f : AVG[g - 1];
    static float Hi(int g) => 0.95f * (g == 5 ? NEXT_OF_TOP : AVG[g + 1]);
    public static float TargetMul(int g, float q) => q < 0.5f ? Lo(g) + (AVG[g] - Lo(g)) * q / 0.5f : AVG[g] + (Hi(g) - AVG[g]) * (q - 0.5f) / 0.5f;
    static float K(int g, float q) => q < 0.5f ? KQ[g, 0] + (KQ[g, 1] - KQ[g, 0]) * q / 0.5f : KQ[g, 1] + (KQ[g, 2] - KQ[g, 1]) * (q - 0.5f) / 0.5f;

    // 장비 공격력% → 최종 피해 배율 (낀 장비 5칸 합)
    public static double DamageMul => EquipingManager.Instance != null ? 1.0 + EquipingManager.Instance.Attack_DamagePercent_Equip : 1.0;

    // 방어 관통 합 (0~0.9): 장비 + 능력치 '방어 관통'(옛 탄속 칸, 레벨당 탄속 값 × stat_pen_mul)
    public static float Pen {
        get {
            float p = EquipingManager.Instance != null ? EquipingManager.Instance.Bullet_Speed_Equip : 0f;
            if(StatsManager.instance != null) p = Armor.Stack(p, StatsManager.instance.getStatAmount(StatsData.TypeofStat.Attack_Bullet_Speed) * Tuning.Get("stat_pen_mul", 0.2f));
            return Mathf.Clamp01(p);   // 곱으로 합쳐서 100% 에 안 닿아요 (예전 90% 상한 뺌)
        }
    }
    // 보스 피해 배율: 장비 + 능력치 '보스 피해'(옛 기절 칸, 레벨당 기절 값 × stat_boss_mul) — % 단위
    public static double BossMul {
        get {
            float b = EquipingManager.Instance != null ? EquipingManager.Instance.StunPower_Equip : 0f;
            if(StatsManager.instance != null) b += StatsManager.instance.getStatAmount(StatsData.TypeofStat.StunPercent) * Tuning.Get("stat_boss_mul", 1.5f);
            return 1.0 + Mathf.Max(0f, b) / 100.0;
        }
    }

    // 화면 글자 바꾸기 (씬 파일은 그대로, 시작할 때 한 번)
    static readonly Dictionary<string, string> Relabels = new Dictionary<string, string> {
        { "총알속도(%)", "방어 관통(%)" }, { "스턴 확률(%)", "보스 피해(%)" },
        { "총알속도", "방어 관통" }, { "스턴 확률", "보스 피해" },
        { "정말 진화하시겠습니까?", "정말 합성하시겠습니까?" } };   // 장비 합성 (2026-11-26)
    // 장비 새 이름 (2026-12-04, 300종 이름 바꿈): 옛 TMP 글꼴들은 정해진 글자만 들어 있어서 (고정 아틀라스) 새 이름의 글자가 네모로 나올 수 있어요
    //  → 어느 글꼴이든 없는 글자는 미원 동적 글꼴로 그리게, TMP 전체 대비 글꼴 목록 맨 뒤에 하나 넣어요 (시작할 때 한 번)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void GlyphFallback()
    {
        try {
            var list = TMPro.TMP_Settings.fallbackFontAssets;
            if(list == null) { list = new List<TMPro.TMP_FontAsset>(); TMPro.TMP_Settings.fallbackFontAssets = list; }
            list.RemoveAll(x => x == null || x.name == "MiwonFallback");   // 에디터에서 지난 플레이 때 넣은 것
            var src = Resources.Load<Font>("Fonts/MiwonDyn");
            if(src == null) return;
            var fb = TMPro.TMP_FontAsset.CreateFontAsset(src, 72, 8, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048, TMPro.AtlasPopulationMode.Dynamic, true);
            if(fb == null) return;
            fb.name = "MiwonFallback";
            list.Add(fb);
        } catch(System.Exception e) { Debug.LogWarning("[EquipBalance] 대비 글꼴 넣기 실패: " + e.Message); }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void RelabelScene()
    {
        foreach(var t in Resources.FindObjectsOfTypeAll<TMPro.TMP_Text>()) {
            if(t == null || !t.gameObject.scene.IsValid()) continue;   // 씬에 있는 것만 (프리팹 원본은 건드리지 않아요)
            if(t.text != null && Relabels.TryGetValue(t.text.Trim(), out var nt)) t.text = nt;
        }
    }

    // ── 품질 q (같은 등급·부위 안 순위) ──
    static Dictionary<string, float> quality;
    static string KeyOf(Equips e) => string.IsNullOrEmpty(e.id) ? e.EquipName : e.id;

    struct Eq { public float d, a, c, cd; public float Sum => d + a + c + cd; }
    static Eq EqOf(options o) => new Eq {
        d = o.damagePercent + o.damage * FLAT_W,
        a = o.AttackSpeed > 0 ? o.AttackSpeed / Mathf.Max(0.05f, 1 - o.AttackSpeed) : 0,
        c = o.CritChance / 100f,
        cd = o.CritDamage * CD_W };

    static void BuildQuality()
    {
        quality = new Dictionary<string, float>();
        var all = Resources.LoadAll<Equips>("Prefab/Equips");
        var groups = new Dictionary<int, List<Equips>>();
        foreach(var e in all) {
            if(e == null || e.baseOption == null || e.baseOption.option == null) continue;
            int key = (int)e.Grade * 10 + (int)e.TypeOfEquip;
            if(!groups.TryGetValue(key, out var list)) groups[key] = list = new List<Equips>();
            list.Add(e);
        }
        foreach(var list in groups.Values) {
            list.Sort((x, y) => EqOf(x.baseOption.option).Sum.CompareTo(EqOf(y.baseOption.option).Sum));
            for(int k = 0; k < list.Count; k++)
                quality[KeyOf(list[k])] = list.Count > 1 ? k / (float)(list.Count - 1) : 0.5f;
        }
    }

    public static float QualityOf(Equips e)
    {
        if(quality == null) BuildQuality();
        return quality.TryGetValue(KeyOf(e), out float q) ? q : 0.5f;
    }

    // ── 장비 능력치 v3 (2026-12-04 사용자 "잠재력만 유지시킨 상태로 나머지 규칙 다 무시하고 네 입맛대로") ──
    // 시뮬 tools/equip_v3_sim.js 와 같은 계산. equip_v3 0 = 아래 예전 계산 (Of 의 나머지)
    //  1. 모든 장비 = 공격력 (5칸을 더해서 최종 피해 × (1 + 합)) + 부위 고유 능력치 (등급마다 정해진 작은 값)
    //     반지 = 공격력만 (가장 큼) · 목걸이 = + 치명타 확률·피해 · 유물 = + 공격 속도 · 별의 핵 = + 보스 피해·방어 관통 · 고서 = 공격력 조금 + 골드·경험치
    //  2. 장비 다 꼈을 때 피해 (일반 적 · 같은 등급·품질 5칸) = 1 + (등급 평균 − 1) × 2^((품질 − 0.5) × 0.8)
    //     등급 평균 1.3 · 2.5 · 5 · 10 · 20 · 40 (등급 하나 = ×2) · 늘어나는 몫이 한 등급 안 ×0.76 ~ ×1.32 → 품질이 가장 좋은 에픽 < 가장 나쁜 유니크
    //  3. 공격력 합 = 목표 ÷ (치명 배율 × 공속 배율) − 1 을 부위 무게 (반지 1.3 · 목걸이·유물·별의 핵 0.8 · 고서 0.3) 로 나눠요
    //  4. 고유 능력치 = 등급 표 × (0.8 + 0.4 × 품질) · 골드·경험치 = 등급 표 × (0.6 + 0.4 × 품질)
    //  5. 그 뒤 잠재력 ×0.5~1.5 (Equips.PotMul) · 강화는 공격력 곡선 그대로, 고유 능력치는 부드러운 곡선 (EnhanceRules.StepGain sig)
    public static bool V3 => Tuning.Get("equip_v3", 1f) > 0f;
    static readonly float[] V3_AVG = { 1.3f, 2.5f, 5f, 10f, 20f, 40f };
    static readonly float[] V3_AS = { 0.03f, 0.05f, 0.08f, 0.11f, 0.15f, 0.20f };     // 공격 속도 (발사 간격 × (1 − a))
    static readonly float[] V3_CC = { 3f, 5f, 8f, 12f, 16f, 20f };                     // 치명타 확률 %
    static readonly float[] V3_CD = { 0.10f, 0.20f, 0.30f, 0.45f, 0.60f, 0.80f };     // 치명타 피해 (1 = 100%)
    static readonly float[] V3_BOSS = { 3f, 6f, 10f, 15f, 20f, 30f };                  // 보스 피해 %
    static readonly float[] V3_PEN = { 0.02f, 0.04f, 0.06f, 0.09f, 0.12f, 0.15f };    // 방어 관통
    static readonly float[] V3_UTIL = { 0.05f, 0.10f, 0.20f, 0.35f, 0.50f, 0.80f };   // 골드·경험치
    const float V3_CD0 = 0.27f;   // 씬 Player 기본 치명 피해 (목표 계산용)

    // 품질 차이는 '장비로 늘어나는 몫'(평균 − 1)에 곱해요 — 배율 전체에 곱하면 일반 낮은 품질이 ×1 아래로 내려가 공격력 0 이 됐어요 (12-04)
    public static float V3Target(int g, float q) =>
        1f + (Tuning.Get("equip_v3_avg_" + g, V3_AVG[g]) - 1f) * Mathf.Pow(2f, (q - 0.5f) * Tuning.Get("equip_v3_q_spread", 0.8f));
    static float V3W(Equips.Type t)
    {
        switch(t) {
            case Equips.Type.Ring: return Tuning.Get("equip_v3_w_ring", 1.3f);
            case Equips.Type.Book: return Tuning.Get("equip_v3_w_book", 0.3f);
            default: return Tuning.Get("equip_v3_w_mid", 0.8f);   // 목걸이 · 유물 · 별의 핵
        }
    }

    static options OfV3(Equips e)
    {
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        float q = QualityOf(e);
        float sig = (0.8f + 0.4f * q) * Tuning.Get("equip_v3_sig_scale", 1f);
        float asv = V3_AS[g] * sig, cc = V3_CC[g] * sig, cd = V3_CD[g] * sig;
        // 같은 등급·품질 5칸을 꼈을 때 치명 · 공속이 맡는 몫을 빼고 남은 만큼 공격력으로
        float critMul = 1f + cc / 100f * (1f + V3_CD0 + cd), asMul = 1f / Mathf.Max(0.05f, 1f - asv);
        float atkSum = Mathf.Max(0f, V3Target(g, q) / (critMul * asMul) - 1f);
        float wSum = V3W(Equips.Type.Ring) + 3f * V3W(Equips.Type.Relics) + V3W(Equips.Type.Book);
        var o = new options { damagePercent = atkSum * V3W(e.TypeOfEquip) / Mathf.Max(0.01f, wSum) };
        switch(e.TypeOfEquip) {
            case Equips.Type.Necklace: o.CritChance = cc; o.CritDamage = cd; break;
            case Equips.Type.Relics: o.AttackSpeed = asv; break;
            case Equips.Type.Accessory:   // 별의 핵
                o.StunPercent = V3_BOSS[g] * sig * Tuning.Get("equip_boss_scale", 1f);
                o.BulletSpeed = V3_PEN[g] * sig * Tuning.Get("equip_pen_scale", 1f);
                break;
            case Equips.Type.Book:
                float u = V3_UTIL[g] * (0.6f + 0.4f * q) * Tuning.Get("equip_v3_util_scale", 1f);
                o.ExtraMoney = u; o.ExtraEXP = u; break;
        }
        o.damagePercent *= Tuning.Get("equip_power_scale", 1f);
        return o;
    }
    // 강화에서 부드러운 곡선을 쓰는 고유 능력치
    public static bool IsSignature(Upgrade_StatsPrefab.StatsType t) =>
        t == Upgrade_StatsPrefab.StatsType.AttackSpeed || t == Upgrade_StatsPrefab.StatsType.CritChance || t == Upgrade_StatsPrefab.StatsType.CritDamage
        || t == Upgrade_StatsPrefab.StatsType.StunPercent || t == Upgrade_StatsPrefab.StatsType.BulletSpeed;

    // ── 장비 능력치 v4 (2026-12-04 사용자: "한 부위에 한 능력치 몰빵은 싫어" → 장비마다 고정 조합 + 얻을 때 랜덤 1개) ──
    // 시뮬 tools/equip_v4_sim.js (작업 폴더) 와 같은 계산 · 조합 = Resources/EquipCombos.txt (tools/equip_combo.js 가 만들어요)
    //  1. 같은 등급·품질 5칸 목표 = V3Target (일반 1.3 · 레어 2.5 · 에픽 5 · 유니크 10 · 전설 20 · 고대 40)
    //  2. 장비 하나의 힘 B = ln 목표 / 5 · 전투 줄마다 b = K[등급] × B / 줄 수 (고정 + 랜덤 1줄 · 고서는 전투 6줄) → 줄 값 v = e^b − 1
    //  3. 공격력 +v · 공속 (발사 속도, 줄끼리 더함) +v × 0.417 · 보스 +v × 0.5 · 관통 v × 0.5 · 치명 확률 v / 1.77 · 치명 피해 v / 0.3
    //     골드·경험치 (고서 고정 · 유물 랜덤) = 등급 표 × 0.5 × (0.6 + 0.4 × 품질)
    //  4. 랜덤 1줄 후보 (고정에 있는 건 빠짐 · 공격력 없음): 반지 공속·치명 확률·치명 피해·관통 / 목걸이 치명 확률·치명 피해·보스·공속
    //     유물 골드 10%·경험치 10%·공속·보스·관통 / 별의 핵 보스·관통·치명 피해·치명 확률 / 고서 없음 (모든 능력치가 고정)
    //  5. 강화 = 장비 힘 기준: 줄의 b × R(L), R = 1 + C[등급] × ln m(L) / ln 등급 평균 (m = enh_mul 곡선 +10 ×1.25 · +15 ×2.2 · +20 ×4)
    //     → 5칸 모두 +15 면 전체 약 ×2.2 (한 등급 위) · +20 약 ×4 (두 등급 위)
    //  6. 공속 가장 센 경우 (고대 · 품질 최고 · 잠재력 ×1.5 · +20 · 5칸 모두 공속) = 딱 +300% (= 상한 발사 ×4) → 넘치지 않아요
    public static bool V4 => Tuning.Get("equip_v4", 1f) > 0f;
    public const int S_ATK = 1, S_AS = 2, S_PEN = 3, S_CC = 4, S_CD = 5, S_BOSS = 6, S_EXP = 7, S_GOLD = 8;   // options 칸 순서 (EquipBag.StatCount)
    static readonly float[] V4_K = { 2.554f, 2.242f, 2.133f, 2.153f, 2.163f, 2.38f };    // node tools/equip_v4_sim.js 마지막 줄 K
    static readonly float[] V4_C = { 0.818f, 0.873f, 0.942f, 1.034f, 1.252f, 1.451f };   // 같은 줄 C (강화)
    const float V4_AS_W = 0.417f, V4_BOSS_W = 0.5f, V4_PEN_W = 0.5f, V4_CD0 = 0.27f, V4_CD_REF = 0.5f, V4_CC_REF = 0.3f;
    // 랜덤 후보 (Equips.Type 순서: Ring · Necklace · Book · Accessory(별의 핵) · Relics(유물))
    static readonly int[][] V4_POOL = {
        new[] { S_AS, S_CC, S_CD, S_PEN }, new[] { S_CC, S_CD, S_BOSS, S_AS }, new int[0],
        new[] { S_BOSS, S_PEN, S_CD, S_CC }, new[] { S_GOLD, S_EXP, S_AS, S_BOSS, S_PEN } };

    static Dictionary<string, int[]> combos;
    static int StatOfKey(string k)
    {
        switch(k.Trim()) {
            case "atk": return S_ATK; case "as": return S_AS; case "pen": return S_PEN; case "cc": return S_CC;
            case "cd": return S_CD; case "boss": return S_BOSS; case "exp": return S_EXP; case "gold": return S_GOLD;
        }
        return -1;
    }
    // 이 장비 종류의 고정 능력치 (없으면 null → v3 계산)
    public static int[] ComboOf(Equips e)
    {
        if(combos == null) {
            combos = new Dictionary<string, int[]>();
            var ta = Resources.Load<TextAsset>("EquipCombos");
            if(ta != null) foreach(var raw in ta.text.Split('\n')) {
                var line = raw.Trim();
                if(line.Length == 0 || line.StartsWith("#")) continue;
                int tab = line.IndexOf('\t');
                if(tab <= 0) continue;
                var list = new List<int>();
                foreach(var k in line.Substring(tab + 1).Split(',')) { int s = StatOfKey(k); if(s > 0 && !list.Contains(s)) list.Add(s); }
                combos[line.Substring(0, tab)] = list.ToArray();
            }
        }
        return e != null && e.id != null && combos.TryGetValue(e.id, out var c) ? c : null;
    }

    // 얻을 때 랜덤 1줄 고르기 (-1 = 없음 · 고서). 유물은 골드 10% · 경험치 10% · 나머지는 같은 확률
    public static int RollExtra(Equips e)
    {
        var fixedS = ComboOf(e);
        int t = Mathf.Clamp((int)e.TypeOfEquip, 0, 4);
        var pool = new List<int>();
        foreach(int s in V4_POOL[t]) if(fixedS == null || System.Array.IndexOf(fixedS, s) < 0) pool.Add(s);
        if(pool.Count == 0) return -1;
        if(e.TypeOfEquip == Equips.Type.Relics) {
            float r = Random.value, pu = Tuning.Get("equip_v4_util_chance", 0.1f);
            if(pool.Contains(S_GOLD) && r < pu) return S_GOLD;
            if(pool.Contains(S_EXP) && r < pu * 2f) return S_EXP;
            pool.Remove(S_GOLD); pool.Remove(S_EXP);
            if(pool.Count == 0) return -1;
        }
        return pool[Random.Range(0, pool.Count)];
    }

    // 전투 줄 하나의 log 힘 b (강화 전)
    static float V4B(Equips e, int[] combo)
    {
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        int n;
        if(e.TypeOfEquip == Equips.Type.Book) { n = 0; foreach(int s in combo) if(s != S_GOLD && s != S_EXP) n++; }
        else n = combo.Length + 1;   // 랜덤 1줄 자리까지 (도감 칸처럼 랜덤이 없어도 고정 줄 값은 같게)
        float B = Mathf.Log(Mathf.Max(1.0001f, V3Target(g, QualityOf(e)))) / 5f;
        return Tuning.Get("equip_v4_k_" + g, V4_K[g]) * Tuning.Get("equip_power_scale", 1f) * B / Mathf.Max(1, n);
    }
    static void V4Add(options o, int s, float v, float util)
    {
        switch(s) {
            case S_ATK: o.damagePercent += v; break;
            case S_AS: o.AttackSpeed += v * Tuning.Get("equip_v4_as_w", V4_AS_W); break;
            case S_PEN: o.BulletSpeed += v * V4_PEN_W * Tuning.Get("equip_pen_scale", 1f); break;
            case S_CC: o.CritChance += v / (1f + V4_CD0 + V4_CD_REF) * 100f; break;
            case S_CD: o.CritDamage += v / V4_CC_REF; break;
            case S_BOSS: o.StunPercent += v * V4_BOSS_W * 100f * Tuning.Get("equip_boss_scale", 1f); break;
            case S_GOLD: o.ExtraMoney += util; break;
            case S_EXP: o.ExtraEXP += util; break;
        }
    }
    static options OfV4(Equips e, int[] combo)
    {
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        float q = QualityOf(e);
        float v = Mathf.Exp(V4B(e, combo)) - 1f;
        float util = V3_UTIL[g] * 0.5f * (0.6f + 0.4f * q) * Tuning.Get("equip_v3_util_scale", 1f);
        var o = new options();
        foreach(int s in combo) V4Add(o, s, v, util);
        if(e.extraStat > 0 && System.Array.IndexOf(combo, e.extraStat) < 0) V4Add(o, e.extraStat, v, util);
        return o;
    }
    // 강화: level 성 → level + 1 성 에서 줄 값이 몇 배로 − 1 (모든 전투 줄 같음 · 골드·경험치는 예전 곡선)
    static float EnhM(int L)
    {
        float m10 = Mathf.Max(1f, Tuning.Get("enh_mul_10", 1.25f)), m15 = Mathf.Max(m10, Tuning.Get("enh_mul_15", 2.2f)), m20 = Mathf.Max(m15, Tuning.Get("enh_mul_20", 4f));
        if(L <= 10) return Mathf.Pow(m10, L / 10f);
        if(L <= 15) return m10 * Mathf.Pow(m15 / m10, (L - 10) / 5f);
        return m15 * Mathf.Pow(m20 / m15, Mathf.Min(L - 15, 5) / 5f);
    }
    public static float V4EnhStep(Equips e, int level)
    {
        var combo = ComboOf(e);
        if(combo == null) return 0f;
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        float b = V4B(e, combo), lnAvg = Mathf.Log(Mathf.Max(1.01f, Tuning.Get("equip_v3_avg_" + g, V3_AVG[g])));
        float c = Tuning.Get("equip_v4_c_" + g, V4_C[g]);
        System.Func<int, float> f = L => Mathf.Exp(b * (1f + c * Mathf.Log(EnhM(L)) / lnAvg)) - 1f;
        float f0 = f(level), f1 = f(level + 1);
        return f0 > 0f ? f1 / f0 - 1f : 0f;
    }
    // 장비 공속 (발사 속도 +x%, 줄끼리 더함) → 게임 공속 a (발사 간격 × (1 − a)): ×(1 + x) = 1 / (1 − a)
    public static float AsToGame(float x) => V4 ? 1f - 1f / (1f + Mathf.Max(0f, x)) : x;
    // 게임 공속 a → 화면 표시 (v4 = 발사 속도 +%)
    public static float AsShown(float a) => V4 ? 1f / Mathf.Max(0.01f, 1f - a) - 1f : a;

    // 강화 전 새 능력치 (탄속·기절은 원래 값 그대로)
    public static options Of(Equips e)
    {
        if(V4) { var combo = ComboOf(e); if(combo != null) return OfV4(e, combo); }
        if(V3) return OfV3(e);
        var src = e.baseOption.option;
        int g = Mathf.Clamp((int)e.Grade, 0, 5);
        float q = QualityOf(e);
        float p = (TargetMul(g, q) - 1f) / 5f * K(g, q) * Tuning.Get("equip_power_scale", 1f);
        var eq = EqOf(src);
        float sum = eq.Sum;
        float sd = sum > 0 ? eq.d / sum : 1f, sa = sum > 0 ? eq.a / sum : 0f, sc = sum > 0 ? eq.c / sum : 0f, scd = sum > 0 ? eq.cd / sum : 0f;
        float aspd = Mathf.Min(p * sa, AS_CAP[g]);
        float util = GOLD_CAP[g] * (0.6f + 0.4f * q);
        return new options {
            damage = 0,
            // 공속 몫이 상한 안이면 p·sa − aspd 가 0 인데 계산 찌꺼기(1e-9)가 남아 '데미지 +0%' 줄이 보였어요 (2026-11-26) → 아주 작으면 0
            damagePercent = p * (sd + sa) - aspd < 1e-4f ? 0f : p * (sd + sa) - aspd,
            AttackSpeed = aspd,
            BulletSpeed = src.BulletSpeed > 0 ? PEN_CAP[g] * (0.6f + 0.4f * q) * Tuning.Get("equip_pen_scale", 1f) : 0,
            CritChance = p * sc * 100f,
            CritDamage = p * scd / CD_W,
            StunPercent = src.StunPercent > 0 ? BOSS_CAP[g] * (0.6f + 0.4f * q) * Tuning.Get("equip_boss_scale", 1f) : 0,
            ExtraEXP = src.ExtraEXP > 0 ? util : 0,
            ExtraMoney = src.ExtraMoney > 0 ? util : 0,
        };
    }

    // ── 강화 ──
    static readonly Dictionary<int, float> alphaCache = new Dictionary<int, float>();
    // raw(level) = 원래 강화표 (EquipUpgradeManager). 20강을 중간 운으로 했을 때 능력치 배율이 목표가 되는 α
    public static float UpgradeAlpha(Upgrade_StatsPrefab.StatsType type, Equips.MaterialClass grade, System.Func<int, List<float>> raw)
    {
        bool util = type == Upgrade_StatsPrefab.StatsType.ExtraMoney || type == Upgrade_StatsPrefab.StatsType.ExtraEXP;
        float target = util ? Tuning.Get("equip_upgrade_max_gold", 1.3f) : Tuning.Get("equip_upgrade_max", 1.3f);
        int key = (int)type * 100 + (int)grade * 10 + (util ? 1 : 0);
        float a;
#if !UNITY_EDITOR
        if(alphaCache.TryGetValue(key, out a)) return a;   // 에디터는 tuning.txt 가 바뀔 수 있어서 매번 계산
#endif
        double lnG = 0;
        for(int i = 0; i < 20; i++) {
            var t = raw(i);
            if(t == null || t.Count == 0) continue;
            lnG += System.Math.Log(1 + t[t.Count / 2]);
        }
        a = lnG > 0 ? (float)(System.Math.Log(Mathf.Max(1f, target)) / lnG) : 1f;
        alphaCache[key] = a;
        return a;
    }

    public static List<float> Compress(List<float> rawRates, float alpha)
    {
        var o = new List<float>(rawRates.Count);
        foreach(float r in rawRates) o.Add((float)(System.Math.Pow(1 + r, alpha) - 1));
        return o;
    }
}
