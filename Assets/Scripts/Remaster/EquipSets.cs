using System.Collections.Generic;
using UnityEngine;
using TMPro;

// 장비 세트 효과 (2026-11-25 사용자 승인 'B': 예전엔 화면에만 있고 효과가 없었어요)
// - 같은 세트 장비를 2·3·4·5개 끼면 효과가 커져요. 세트 크기 = 그 세트 장비가 들어가는 부위 수 (같은 부위 둘이면 하나로 세요)
// - 세트마다 주제 능력치 하나 (아래 Defs 표) · 2026-11-26 사용자 "세트효과 밸런스도 맞춰 주라" → 주제끼리 같은 세기
// 2026-12-03 세트 다시 묶기 (사용자 A): 그리스 신화 이야기대로 45세트 · 장비 144개 (한 세트 = 한 등급 · 2~5부위 · 전설 = 행성 신 14)
//   → 12-03 사용자 B ("그래야 조합이 많아지니까"): 한 세트 안 등급 2칸까지 섞기 · 49세트 · 장비 187개 (세트 등급 = 가장 많은 등급, 아래 Build)
//   → 12-03 초반 세트 10 (사용자 "초반에 더 많이 쓸만한 에픽 레어 일반 섞은 세트 더 만들어 주라"): 일반 7 · 레어 2 · 에픽 1 · 59세트 · 장비 230개
//     일반 등급에 없던 효과 6종 (공격 속도 · 치명 확률 · 치명 피해 · 보스 피해 · 방어 관통 · 골드) 을 하나씩 + 일반 조각 둘로 시작하는 레어 세트 (테티스 · 아르카스)
//   묶음·이름·주제는 tools/set_groups.js 가 정하고 점검해요 (node tools/set_groups.js cs 로 아래 표를 만들어요 · 손으로 고치지 않아요)
// 2026-12-03 효과 크기 v4 (사용자 'C' · 시뮬 tools/set_balance_v4.js — node tools/set_balance_v4.js check 로 이 파일과 같은지 봐요)
//   R = 그 등급 '보통 5칸' 배율 (EquipBalance.V3Target 가운데 품질: 일반 1.3 · 레어 2.5 · 에픽 5 · 유니크 10 · 전설 20 · 고대 40) ^ (몫 × equip_set_scale / 10)
//   몫 = 2개 0.5 · 3개 1 · 4개 1.5 · 5개 2 → 5개를 다 모으면 같은 등급 장비 1개를 더 낀 만큼 (전설 2개 ×1.16 · 3개 ×1.35 · 고대 5개 ×2.09)
//   주제마다 그 등급 보통 5칸 (LOAD = v4 장비 · 랜덤 줄 · 잠재력 보통) 에서 같은 R 이 되는 값 — 공격력 · 공격 속도 (v4 장비 공속과 같은
//   '발사 속도 +x%' 단위 · 예전엔 단위가 달라 약했어요) · 치명 확률 · 치명 피해 / 보스 피해 = 보스에게 1 + 1.5 (R − 1) / 방어 관통 = 보스에게
//   보스 세트와 같게 / 골드 · 경험치 = 예전 값 그대로 (경제 설계 때 다시)
//   주제 4개 바꿈 (사용자 "그렇게 해줘"): v4 장비가 높은 등급에서 관통 · 치명 확률을 이미 거의 채워서 그 주제는 못 커요
//   → 우라노스 치명 확률 → 보스 피해 · 케르베로스 관통 → 공격력 · 아테나 관통 → 경험치 · 헤파이스토스 관통 → 골드 (set_groups.js 점검 ⑮)
public static class EquipSets
{
    public enum Theme { Damage, AttackSpeed, Crit, CritDamage, Boss, Pen, Gold, Exp }

    // 세트 이름 · 주제 (등급 높은 것부터, tools/set_groups.js cs 출력 그대로)
    static readonly Dictionary<Equips.SetType, (string name, Theme theme)> Defs = new Dictionary<Equips.SetType, (string, Theme)> {
        // 고대
        { Equips.SetType.Zeus_Set, ("제우스", Theme.Damage) }, { Equips.SetType.Kronos_Set, ("크로노스", Theme.AttackSpeed) }, { Equips.SetType.Chaos_Set, ("카오스", Theme.CritDamage) },
        { Equips.SetType.Hades_Set, ("하데스", Theme.Boss) }, { Equips.SetType.Uranus_Set, ("우라노스", Theme.Boss) },
        // 전설
        { Equips.SetType.Poseidon_Set, ("포세이돈", Theme.Boss) }, { Equips.SetType.Apollo_Set, ("아폴론", Theme.Crit) }, { Equips.SetType.Ares_Set, ("아레스", Theme.Damage) },
        { Equips.SetType.Boreas_Set, ("보레아스", Theme.AttackSpeed) }, { Equips.SetType.Nyx_Set, ("닉스", Theme.CritDamage) }, { Equips.SetType.Aphrodite_Set, ("아프로디테", Theme.CritDamage) },
        { Equips.SetType.Artemis_Set, ("아르테미스", Theme.AttackSpeed) }, { Equips.SetType.Pan_Set, ("판", Theme.Exp) }, { Equips.SetType.Dionysus_Set, ("디오니소스", Theme.Damage) },
        { Equips.SetType.Hecate_Set, ("헤카테", Theme.Crit) }, { Equips.SetType.Demeter_Set, ("데메테르", Theme.Gold) }, { Equips.SetType.Gaea_Set, ("가이아", Theme.Boss) },
        { Equips.SetType.Hephaistus_Set, ("헤파이스토스", Theme.Gold) }, { Equips.SetType.Atena_Set, ("아테나", Theme.Exp) },
        // 유니크
        { Equips.SetType.Hercules_Set, ("헤라클레스", Theme.Damage) }, { Equips.SetType.Typhon_Set, ("티폰", Theme.Boss) }, { Equips.SetType.Cerberus_Set, ("케르베로스", Theme.Damage) },
        { Equips.SetType.Witch_Set, ("마녀", Theme.CritDamage) }, { Equips.SetType.Helen_Set, ("헬레네", Theme.Crit) }, { Equips.SetType.Pandora_Set, ("판도라", Theme.Gold) },
        { Equips.SetType.Chimera_Set, ("키마이라", Theme.CritDamage) }, { Equips.SetType.Hydra_Set, ("히드라", Theme.AttackSpeed) },
        // 에픽
        { Equips.SetType.Orpheus_Set, ("오르페우스", Theme.CritDamage) }, { Equips.SetType.Odysseus_Set, ("오디세우스", Theme.Boss) }, { Equips.SetType.Orion_Set, ("오리온", Theme.AttackSpeed) },
        { Equips.SetType.Perseus_Set, ("페르세우스", Theme.Damage) }, { Equips.SetType.Labyrinth_Set, ("미궁", Theme.Pen) }, { Equips.SetType.Icarus_Set, ("이카로스", Theme.Exp) },
        { Equips.SetType.Iris_Set, ("이리스", Theme.Crit) }, { Equips.SetType.Andromeda_Set, ("안드로메다", Theme.Crit) }, { Equips.SetType.Phoenix_Set, ("불사조", Theme.Exp) },
        { Equips.SetType.Jason_Set, ("이아손", Theme.Gold) }, { Equips.SetType.Alcides_Set, ("알키데스", Theme.Damage) },
        // 레어
        { Equips.SetType.Griffin_Set, ("그리핀", Theme.Damage) }, { Equips.SetType.Argo_Set, ("아르고호", Theme.Exp) }, { Equips.SetType.Minotaur_Set, ("미노타우로스", Theme.Boss) },
        { Equips.SetType.Sphinx_Set, ("스핑크스", Theme.Pen) }, { Equips.SetType.Satyr_Set, ("사티로스", Theme.Exp) }, { Equips.SetType.Siren_Set, ("세이렌", Theme.Crit) },
        { Equips.SetType.Nymph_Set, ("님프", Theme.Gold) }, { Equips.SetType.Circe_Set, ("키르케", Theme.CritDamage) }, { Equips.SetType.Centaur_Set, ("켄타우로스", Theme.AttackSpeed) },
        { Equips.SetType.Cyclops_Set, ("키클롭스", Theme.Pen) }, { Equips.SetType.Thetis_Set, ("테티스", Theme.Damage) }, { Equips.SetType.Arcas_Set, ("아르카스", Theme.Boss) },
        // 일반
        { Equips.SetType.Beginner_Set, ("견습 수호대", Theme.Damage) }, { Equips.SetType.Selene_Set, ("셀레네", Theme.Exp) }, { Equips.SetType.Phaethon_Set, ("파에톤", Theme.CritDamage) },
        { Equips.SetType.Harpy_Set, ("하피", Theme.AttackSpeed) }, { Equips.SetType.Amalthea_Set, ("아말테이아", Theme.Gold) }, { Equips.SetType.Laelaps_Set, ("라이라프스", Theme.Crit) },
        { Equips.SetType.Persephone_Set, ("페르세포네", Theme.Boss) }, { Equips.SetType.Mechanic_Set, ("정비반", Theme.Pen) }, { Equips.SetType.Muse_Set, ("뮤즈", Theme.AttackSpeed) },
    };
    // "제우스 세트" (EquipManager.setSetNameInKorean 도 이걸 불러요). 표에 없으면 빈칸
    public static string KoreanName(Equips.SetType t) => Defs.TryGetValue(t, out var d) ? d.name + " 세트" : "";

    // 세트 정보 (프리팹에서 한 번): 부위 수, 세트 등급
    // 2026-12-03 사용자 B ("세트는 B 로 해줘 · 그래야 조합이 많아지니까"): 한 세트 안 등급 차이 2칸까지 섞여요
    //  세트 등급 = 조각 등급 중 가장 많은 것 (같으면 낮은 쪽 · tools/set_groups.js 와 같은 규칙) = 효과 크기 기준
    //  (예전 평균 등급이면 낮은 조각을 넣은 세트가 약해져서 바꿈) · 낮은 조각은 그 단계에선 손해라 성장용, 높은 조각은 덤
    struct Info { public int size; public float grade; }
    static Dictionary<Equips.SetType, Info> infos;
    static void Build()
    {
        infos = new Dictionary<Equips.SetType, Info>();
        var slots = new Dictionary<Equips.SetType, HashSet<int>>();
        var gcnt = new Dictionary<Equips.SetType, int[]>();
        foreach(var e in Resources.LoadAll<Equips>("Prefab/Equips")) {
            if(e == null || e.setType == Equips.SetType.None) continue;
            if(!slots.ContainsKey(e.setType)) { slots[e.setType] = new HashSet<int>(); gcnt[e.setType] = new int[6]; }
            slots[e.setType].Add((int)e.TypeOfEquip);
            gcnt[e.setType][Mathf.Clamp((int)e.Grade, 0, 5)]++;
        }
        foreach(var k in slots.Keys) {
            int best = 0;
            for(int g = 1; g < 6; g++) if(gcnt[k][g] > gcnt[k][best]) best = g;   // 같으면 낮은 쪽
            infos[k] = new Info { size = slots[k].Count, grade = best };
        }
    }
    static Info InfoOf(Equips.SetType t) { if(infos == null) Build(); return infos.TryGetValue(t, out var i) ? i : new Info { size = 0, grade = 0 }; }
    public static int SizeOf(Equips.SetType t) => InfoOf(t).size;
    // 세트 등급 (0 일반 ~ 5 고대) — 가방 '세트' 정렬이 세트끼리 모이게
    public static int GradeOf(Equips.SetType t) => Mathf.RoundToInt(InfoOf(t).grade);

    static float Share(int n) => n >= 5 ? 2f : n == 4 ? 1.5f : n == 3 ? 1f : n == 2 ? 0.5f : 0f;
    // 공격력 세트가 그 등급 보통 5칸을 몇 배로 만드나 (R): 등급 배율^(몫 × equip_set_scale / 10) · 등급 사이 (평균 등급) 는 log 로 이어요
    static float RofGrade(float gr, float share)
    {
        int lo = Mathf.Clamp(Mathf.FloorToInt(gr), 0, 5), hi = Mathf.Min(5, lo + 1);
        float lnT = Mathf.Lerp(Mathf.Log(Mathf.Max(1.0001f, EquipBalance.V3Target(lo, 0.5f))), Mathf.Log(Mathf.Max(1.0001f, EquipBalance.V3Target(hi, 0.5f))), gr - lo);
        return Mathf.Exp(lnT * share * Tuning.Get("equip_set_scale", 1f) / 10f);
    }
    // 세트 세기 (세트 띠 · 추천에서 어느 세트가 센지 비교만): R − 1
    public static float Power(Equips.SetType t, int n) { var i = InfoOf(t); float s = Share(Mathf.Min(n, i.size)); return s > 0f ? RofGrade(i.grade, s) - 1f : 0f; }

    // 등급마다 v4 '보통 5칸' 평균 합 (node tools/set_balance_v4.js load 출력 그대로 · 장비 v4 숫자가 바뀌면 다시)
    //  공격력 · 발사 속도 · 치명 확률 (0~1) · 치명 피해 · 보스 피해 (0~1) · 방어 관통
    static readonly float[,] LOAD = {
        { 0.0842f, 0.0482f, 0.0709f, 0.4166f, 0.0584f, 0.0583f },   // 일반
        { 0.2885f, 0.1596f, 0.2168f, 1.3276f, 0.196f, 0.1607f },   // 레어
        { 0.5553f, 0.2603f, 0.3772f, 2.0646f, 0.3352f, 0.2815f },   // 에픽
        { 0.8782f, 0.4186f, 0.4996f, 2.8191f, 0.5195f, 0.4367f },   // 유니크
        { 1.1617f, 0.5552f, 0.6821f, 3.9455f, 0.6773f, 0.6052f },   // 전설
        { 1.6946f, 0.8113f, 0.8218f, 5.3099f, 1.2023f, 0.8361f },   // 고대
    };
    static readonly float[] GOLD_ONE = { 0.05f, 0.1f, 0.2f, 0.35f, 0.5f, 0.8f };   // 골드 · 경험치 세트 (예전 값 그대로 · 경제 설계 때 다시)
    // 시뮬과 같은 모델 숫자: 기본 치명 피해 (EquipBalance V4_CD0 = 씬 Player) · 1발 ÷ 적 체력 · 무기 관통 평균 (tools/equip_v4_sim.js 와 같게)
    const float CD0 = 0.27f, HIT = 1f / 15f, WPEN = 0.3f;
    static float Lerp6(float[] a, float gr) { int lo = Mathf.Clamp(Mathf.FloorToInt(gr), 0, 5), hi = Mathf.Min(5, lo + 1); return Mathf.Lerp(a[lo], a[hi], gr - lo); }
    static float Load(int k, float gr) { int lo = Mathf.Clamp(Mathf.FloorToInt(gr), 0, 5), hi = Mathf.Min(5, lo + 1); return Mathf.Lerp(LOAD[lo, k], LOAD[hi, k], gr - lo); }

    // n 개 낀 효과 (EquipingManager 단위: 공격력 · 관통 · 골드 · 경험치 0.1 = 10% · 공속 = v4 발사 속도 0.1 = +10% · 치명 확률 · 보스 피해 = % · 치명 피해 1 = 100%)
    //  = 아래 계산 값을 반올림 (2026-12-03 사용자 "10의 거듭제곱 단위로 반올림 · 203.3% 처럼 소수점이 나와 난잡해") → 화면 숫자 = 실제 효과 (추천 계산도 이 값)
    public static float ValueOf(Equips.SetType t, int n) => Nice(ThemeOf(t), RawValueOf(t, n));
    // 보이는 % 를 유효 숫자 equip_set_round 자리로: 2 = 203.3 → 200 · 54.6 → 55 · 5.7 → 6 (1% 아래 자리는 늘 없애요)
    //  1 = 200 · 50 · 6 (거칠어서 오르페우스 4개 · 5개가 둘 다 200% 가 돼요) · 0 = 반올림 안 함
    static float Nice(Theme th, float v)
    {
        int digits = Mathf.RoundToInt(Tuning.Get("equip_set_round", 2f));
        if(digits <= 0 || v <= 0f) return v;
        float mul = th == Theme.Crit || th == Theme.Boss ? 1f : 100f;   // 보이는 % 단위로 (Fmt 와 같게)
        float p = v * mul, unit = Mathf.Max(1f, Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(p)) - digits + 1));
        return Mathf.Max(1f, Mathf.Floor(p / unit + 0.5f) * unit) / mul;   // 반올림 (.5 는 올림) · 아주 작아도 1%
    }
    static float RawValueOf(Equips.SetType t, int n)
    {
        var info = InfoOf(t);
        float s = Share(Mathf.Min(n, info.size)), gr = info.grade;
        if(s <= 0f) return 0f;
        var th = ThemeOf(t);
        if(th == Theme.Gold || th == Theme.Exp) return Lerp6(GOLD_ONE, gr) * 0.8f * s * Tuning.Get("equip_set_scale", 1f);
        float R = RofGrade(gr, s), bx = Tuning.Get("equip_set_boss_x", 1.5f);
        float D = Load(0, gr), A = Load(1, gr), C = Mathf.Max(0.01f, Load(2, gr)), CD = Load(3, gr), Bo = Load(4, gr), P = Load(5, gr);
        float cm = 1f + CD0 + CD, critMul = 1f + C * cm;   // 보통 5칸의 치명 배율 = 1 + 확률 × (1 + 0.27 + 치명 피해)
        switch(th) {
            case Theme.Damage: return (R - 1f) * (1f + D);
            case Theme.AttackSpeed: {
                // 발사 속도 (1 + 합) 가 R 배 · 상한 (player_as_cap 0.75 = 발사 ×4) 까지
                float room = Mathf.Max(0f, 1f / Mathf.Max(0.05f, 1f - Tuning.Get("player_as_cap", 0.75f)) - 1f - A);
                float x = Mathf.Clamp((R - 1f) * (1f + A), 0f, room);
                return EquipBalance.V4 ? x : 1f - 1f / (1f + x);   // v4 를 끄면 (equip_v4 0) 예전 공속 단위로
            }
            case Theme.Crit: return Mathf.Clamp((R - 1f) * critMul / cm, 0f, Mathf.Max(0f, 1f - C)) * 100f;   // 100% 까지
            case Theme.CritDamage: return (R - 1f) * critMul / C;
            case Theme.Boss: return bx * (R - 1f) * (1f + Bo) * 100f;
            case Theme.Pen: {
                // 받는 피해 = 피해² / (피해 + 방어력 × (1 − 관통)) · 1발 = 적 체력 1/15 · 보스 방어력 (armor_ratio_end × armor_boss_mul) 에서
                //  보스 세트와 같은 오름 (1 + 1.5 (R − 1)) 이 되는 관통 · 장비 관통이 쓸모 있는 끝 (무기 0.3 + 장비 0.6 = 0.9) 까지
                float arm = Mathf.Max(1e-4f, Tuning.Get("armor_ratio_end", 0.05f) * Tuning.Get("armor_boss_mul", 3f));
                float want = 1f + bx * (R - 1f), x0 = 1f - Mathf.Min(0.9f, WPEN + P);
                float x1 = Mathf.Max(0.1f, ((HIT + arm * x0) / want - HIT) / arm);   // 관통 뒤 남는 방어력 비율
                return Mathf.Clamp(1f - x1 - WPEN - P, 0f, Mathf.Max(0f, 0.9f - WPEN - P));
            }
        }
        return 0f;
    }

    public static Theme ThemeOf(Equips.SetType t) => Defs.TryGetValue(t, out var d) ? d.theme : Theme.Damage;

    // 낀 장비에서 세트별 개수
    static readonly Dictionary<Equips.SetType, int> counts = new Dictionary<Equips.SetType, int>();
    static readonly HashSet<(Equips.SetType, int)> worn = new HashSet<(Equips.SetType, int)>();   // 낀 (세트, 부위)
    public static bool IsWorn(Equips.SetType t, int part) => worn.Contains((t, part));
    public static int EquippedCount(Equips.SetType t) => counts.TryGetValue(t, out int n) ? n : 0;

    // EquipingManager.setEquipDamage 끝에서 불러요
    public static void Apply(EquipingManager m, params EquipingData[] slots)
    {
        counts.Clear(); worn.Clear();
        var seen = new HashSet<int>();
        foreach(var s in slots) {
            if(s == null || s.equipment == null || s.equipment.equipData == null) continue;
            var e = s.equipment.equipData;
            if(e.setType == Equips.SetType.None || !seen.Add((int)e.TypeOfEquip)) continue;
            counts[e.setType] = EquippedCount(e.setType) + 1;
            worn.Add((e.setType, (int)e.TypeOfEquip));
        }
        foreach(var kv in counts) {
            if(kv.Value < 2) continue;
            float v = ValueOf(kv.Key, kv.Value);
            switch(ThemeOf(kv.Key)) {
                case Theme.Damage: m.Attack_DamagePercent_Equip += v; break;
                case Theme.AttackSpeed: m.Attack_Speed_Equip += v; break;
                case Theme.Crit: m.Critical_Chance_Equip += v; break;
                case Theme.CritDamage: m.Critical_Damage_Equip += v; break;
                case Theme.Boss: m.StunPower_Equip += v; break;      // 보스 피해 칸 (EquipBalance.BossMul)
                case Theme.Pen: m.Bullet_Speed_Equip = Armor.Stack(m.Bullet_Speed_Equip, v); break;    // 방어 관통 칸 (EquipBalance.Pen)
                case Theme.Gold: m.ExtraGold_Equip += v; break;
                case Theme.Exp: m.ExtraEXP_Equip += v; break;
            }
        }
    }

    static string Name(Theme th) => th switch {
        Theme.Damage => "공격력", Theme.AttackSpeed => "공격 속도", Theme.Crit => "치명 확률", Theme.CritDamage => "치명 피해",
        Theme.Boss => "보스 피해", Theme.Pen => "방어 관통", Theme.Gold => "골드", _ => "경험치" };
    static string Fmt(Theme th, float v) => th == Theme.Crit || th == Theme.Boss ? $"+{v:0.#}%" : $"+{v * 100f:0.#}%";

    // 장비 창 한 줄: "하데스 세트 2/4 · 2개 공격력 +12% · 4개 +36%"
    public static string Summary(Equips e)
    {
        if(e == null || e.setType == Equips.SetType.None) return "";
        int size = SizeOf(e.setType);
        if(size < 2) return "";
        var th = ThemeOf(e.setType);
        string name = KoreanName(e.setType);
        int now = EquippedCount(e.setType);
        var parts = new List<string>();
        for(int n = 2; n <= size; n++) {
            string seg = $"{n}개 {Fmt(th, ValueOf(e.setType, n))}";
            parts.Add(n == now ? $"<color=#ffd23f>{seg}</color>" : seg);
        }
        return $"{name} {now}/{size} · {Name(th)} " + string.Join(" · ", parts);
    }

    // ---- 장비 창 위 '지금 낀 세트' 띠 (2026-11-26 사용자 B안, 그리기는 EquipSetBarUI.cs)
    // 예전 이름판 아래 세트 줄은 없앴어요 (EquipManager 가 부르는 두 함수는 이제 아무것도 안 해요)
    public static void ShowUnder(TextMeshProUGUI nameText, Equips e) { }
    public static void Hide() { }

    // 가장 많이 낀 세트 (같으면 효과가 큰 쪽). 없으면 false
    public static bool Best(out Equips.SetType t, out int now)
    {
        t = Equips.SetType.None; now = 0; float bp = -1f;
        foreach(var kv in counts) {
            if(SizeOf(kv.Key) < 2) continue;
            float p = Power(kv.Key, Mathf.Max(2, kv.Value));
            if(kv.Value > now || (kv.Value == now && p > bp)) { t = kv.Key; now = kv.Value; bp = p; }
        }
        return now > 0;
    }
    // 두 번째로 많이 낀 세트 (2026-12-04 사용자 A "세트 2개 보여 주기 = 띠 두 줄"): first 가 아닌 세트 중 min 개 이상 낀 것 · 같은 개수면 효과가 큰 것
    //  장비 창 띠는 min 1 (사용자 "한 줄밖에 안 떠" → 1개만 낀 세트도 '2개부터 …' 로) · 정보 창은 켜진 세트만 (2)
    public static bool Second(Equips.SetType first, out Equips.SetType t, out int now, int min = 2)
    {
        t = Equips.SetType.None; now = 0; float bp = -1f;
        foreach(var kv in counts) {
            if(kv.Key == first || kv.Value < min || SizeOf(kv.Key) < 2) continue;
            float p = Power(kv.Key, kv.Value);
            if(kv.Value > now || (kv.Value == now && p > bp)) { t = kv.Key; now = kv.Value; bp = p; }
        }
        return now >= min;
    }
    // 세트 창 부위 칸: 부위 순서대로 (부위 번호, 그 세트 장비 그림)
    // owned = 그 부위의 이 세트 장비를 하나라도 가방에 가졌나 (2026-11-26 사용자: 안 가진 장비는 검게)
    public static List<(int part, Sprite sprite, bool owned, Equips.MaterialClass grade)> Pieces(Equips.SetType t)
    {
        var map = new SortedDictionary<int, (Sprite sp, bool owned, Equips.MaterialClass g)>();
        foreach(var e in Resources.LoadAll<Equips>("Prefab/Equips")) {
            if(e == null || e.setType != t) continue;
            int p = (int)e.TypeOfEquip;
            bool has = EquipBag.CountOf(e) > 0;
            if(!map.TryGetValue(p, out var v)) map[p] = (e.Sprite_Equip, has, e.Grade);
            else if(has && !v.owned) map[p] = (e.Sprite_Equip, true, e.Grade);   // 가진 쪽 그림으로
        }
        var list = new List<(int, Sprite, bool, Equips.MaterialClass)>();
        foreach(var kv in map) list.Add((kv.Key, kv.Value.sp, kv.Value.owned, kv.Value.g));
        return list;
    }
    // 가방에 있는 그 세트·부위 장비 중 안 낀 것 하나 (강화 높은 것, 잠재력 좋은 것부터) — 세트 창에서 눌러 찾기
    public static EquipFrame OwnedPiece(Equips.SetType t, int part)
    {
        var em = EquipManager.Instance;
        if(em == null || em.All_Equips == null) return null;
        EquipFrame best = null;
        foreach(var f in em.All_Equips) {
            if(f == null || f.equipData == null || f.equipData.setType != t || (int)f.equipData.TypeOfEquip != part || EquipBag.IsEquipped(f)) continue;
            if(best == null || f.equipData.Level > best.equipData.Level || (f.equipData.Level == best.equipData.Level && f.equipData.Quality01 > best.equipData.Quality01)) best = f;
        }
        return best;
    }
    public static string ThemeName(Equips.SetType t) => Name(ThemeOf(t));
    public static string SetName(Equips.SetType t) => KoreanName(t);
    // n 개 효과: "공격력 +53.8%"
    public static string TierText(Equips.SetType t, int n) { var th = ThemeOf(t); return $"{Name(th)} {Fmt(th, ValueOf(t, n))}"; }
    // 숫자만: "+107.5%"
    public static string TierValue(Equips.SetType t, int n) { var th = ThemeOf(t); return Fmt(th, ValueOf(t, n)); }
}
