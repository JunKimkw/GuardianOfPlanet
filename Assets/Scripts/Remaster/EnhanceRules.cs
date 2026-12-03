using System.Collections.Generic;
using UnityEngine;

// 장비 강화 규칙 v2 (2026-12-02 사용자 "+15 이상은 엄청 어렵게" → "20 15 10 5 3 으로 해 줘 · 강화 보호권이 있으니까 이렇게 낮게")
//  확률 (꽉 채웠을 때, 지금 → v2):
//   0~12성은 그대로 (100 · 90 · 80 · 75 · 70 · 65 · 60 · 60 · 60 · 50 · 50 · 50 · 50)
//   13→14 45 → 30 · 14→15 45 → 20 · 15→16 45 → 20 · 16→17 40 → 15 · 17→18 30 → 10 · 18→19 20 → 5 · 19→20 10 → 3
//  15성 안전 지점: 15성에서 실패하면 그대로 (16성 이상에서 실패하면 1성 내려가도 15 밑으로는 안 가요). 10성 이하는 예전처럼 안 떨어져요
//  0성에서 평균 시도 (정확한 계산, 작업 폴더 scratchpad enh_mono.js): 보호권 없이 +15 50 → 118 · +18 177 → 483 · +19 488 → 6,678 · +20 3,293 → 20만 7천
//   강화 보호권(하락을 막아 줘요)을 늘 쓰면 +15 29번 (보호권 8장) · +18 51번 (23장) · +20 104번 (74장) → +19 · +20 은 보호권이 길 (얼마나 주고 파는지는 경제 단계)
//  찬스 타임 · 실패 보너스는 넣지 않아요 (사용자 "+15 이상은 엄청 어렵게")
//  Tuning: enh_v2 0 = 예전 표 · 하락 · enh_p_<성> = 그 성에서 다음 성 확률 (예: enh_p_19 = 19→20) · enh_safe_star 15 (0 = 안전 지점 없음)
public static class EnhanceRules
{
    public static bool V2 => Tuning.Get("enh_v2", 1f) > 0f;
    static readonly float[] P = { 100, 90, 80, 75, 70, 65, 60, 60, 60, 50, 50, 50, 50, 30, 20, 20, 15, 10, 5, 3 };

    // star 성 → star + 1 성 성공 확률 (%) — 강화석을 꽉 채웠을 때 (실제 = 이 값 × 채운 비율, EquipUpgradeManager.UpgradeEquip)
    public static float Success(int star) => Mathf.Clamp(Tuning.Get("enh_p_" + star, P[Mathf.Clamp(star, 0, P.Length - 1)]), 0f, 100f);

    public static int SafeStar => Mathf.RoundToInt(Tuning.Get("enh_safe_star", 15f));

    // 지금 star 성에서 실패하면 1성 내려가나 (예전: 10성 넘으면 늘)
    public static bool DropsOnFail(int star) => star > 10 && !(V2 && SafeStar > 0 && star == SafeStar);

    // ---- 강화 능력치 곡선 v2 (2026-12-02 사용자 "10성부터는 리스크가 있는 만큼 좋은 스탯" → "나 로 하자, 15성까지 노력했으면 그 정도는 강해져야지")
    //  장비 능력치 배율 (중간 운): +10 ×1.25 · +15 ×2.2 · +20 ×4.0 (예전 +10 ×1.10 · +15 ×1.17 · +20 ×1.30 = equip_upgrade_max 1.3)
    //  한 번 성공할 때 (중간 칸): 0~10성 +2.3% · 11~15성 +12.0% · 16~20성 +12.7% — 구간 안에선 똑같이 (기하평균)
    //  강화 칸 5개(슬롯머신)의 퍼짐은 원래 표 비율 그대로: 칸 = 원래 칸 × (목표 ÷ 원래 가운데 칸)
    //  골드 · 경험치는 예전 그대로 (equip_upgrade_max_gold) · 이미 강화한 장비도 강화 기록으로 다시 계산돼서 바로 바뀌어요 (Equips.setExtraOptionStats)
    //  Tuning enh_mul_10 · enh_mul_15 · enh_mul_20 (enh_v2 0 = 예전 곡선)
    public static bool IsUtil(Upgrade_StatsPrefab.StatsType t) => t == Upgrade_StatsPrefab.StatsType.ExtraMoney || t == Upgrade_StatsPrefab.StatsType.ExtraEXP;
    // level 성 → level + 1 성 에서 능력치가 몇 배로 (중간 칸) − 1
    //  sig = 장비 능력치 v3 고유 능력치 (공속 · 치명 · 보스 · 관통): 부드러운 곡선 enh_sig_10 · 15 · 20 (×1.05 · ×1.15 · ×1.3) → 5칸이 서로 곱해져 터지지 않게 (2026-12-04)
    public static float StepGain(int level, bool sig = false)
    {
        float m10 = Mathf.Max(1f, sig ? Tuning.Get("enh_sig_10", 1.05f) : Tuning.Get("enh_mul_10", 1.25f));
        float m15 = Mathf.Max(m10, sig ? Tuning.Get("enh_sig_15", 1.15f) : Tuning.Get("enh_mul_15", 2.2f));
        float m20 = Mathf.Max(m15, sig ? Tuning.Get("enh_sig_20", 1.3f) : Tuning.Get("enh_mul_20", 4f));
        if(level < 10) return Mathf.Pow(m10, 0.1f) - 1f;
        if(level < 15) return Mathf.Pow(m15 / m10, 0.2f) - 1f;
        return Mathf.Pow(m20 / m15, 0.2f) - 1f;
    }
    // 원래 강화표 한 단계 (5칸) → 새 곡선 (가운데 칸 = StepGain, 나머지는 원래 비율대로)
    public static List<float> ScaleToCurve(List<float> raw, int level, bool sig = false) => ScaleToGain(raw, StepGain(level, sig));
    // 가운데 칸 = g, 나머지 칸은 원래 표 비율대로 (장비 능력치 v4 는 EquipBalance.V4EnhStep 이 g 를 줘요)
    public static List<float> ScaleToGain(List<float> raw, float g)
    {
        var o = new List<float>(raw != null ? raw.Count : 0);
        if(raw == null || raw.Count == 0) return o;
        float med = raw[raw.Count / 2];
        foreach(float r in raw) o.Add(med > 0f ? r * g / med : g);
        return o;
    }

    // ---- 강화 보호권 (2026-12-02 사용자 "A 가 좋다": 확인 창 보호권 줄 + 스위치, EquipUpgradeConfirmUI)
    //  켜 두고 강화해서 실패하면 1성 내려가는 대신 보호권 1장 — 실제로 떨어질 뻔했을 때만 써요 (성공하면 안 써요)
    //  막아 준 실패는 하락이 아니에요. 얻는 곳은 아직 없음 (경제 단계에서 · 시험은 Tuning dev_guard_req)
    public static int Tickets;        // 가진 장수 (GameData.enhGuardTickets ← EquipBag.Save/Load)
    public static bool LastGuarded;   // 방금 강화에서 보호권으로 지켰나 (결과 화면 한 줄) — 강화할 때마다 처음에 false
    public static bool GuardOn {      // 스위치 (이 기기에서 기억)
        get { try { return PlayerPrefs.GetInt("enh_guard_on", 0) == 1; } catch { return false; } }
        set { try { PlayerPrefs.SetInt("enh_guard_on", value ? 1 : 0); } catch { } }
    }
    // 실패했을 때 (지금 star 성): 떨어질 단계 + 스위치 켬 + 장수 있음 → 1장 쓰고 true (안 떨어져요)
    public static bool TryGuard(int star)
    {
        if(!DropsOnFail(star) || !GuardOn || Tickets <= 0) return false;
        Tickets--;
        LastGuarded = true;
        Debug.Log($"[강화] 보호권으로 {star}성을 지켰어요 · 남은 {Tickets}장");
        return true;
    }
}
