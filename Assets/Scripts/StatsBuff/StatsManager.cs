using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class StatsManager : MonoBehaviour, IDataPersistence
{
    public static StatsManager instance;
    public List<StatsData> statsDatas;
    public TextMeshProUGUI statPointText;
    int[] requiredStats_per_level = { 1, 2, 4, 8, 10, 15, 20, 25, 30, 35, 50, 65, 85, 95, 110, 130, 150, 200, 250, 300, 350, 400, 450, 500, 1000, 2000, 3000, 4000, 5000, 6000, 10000 };
    public int statPoint;
    public int UsedPoint;
    public GameObject Reset_Error;
    public GameObject LackPoint_Error;

    public Button ResetButton;

    [Header("#----Stats Pop Up")]
    [Space(6)]
    public GameObject StatsUpgrade_Popup;
    public TextMeshProUGUI Text_StatsPopup;

    public GameObject ExclamationMark;

    StatsData selectedStatsData;

    private void Start()
    {
        instance = this;

        InvokeRepeating("setStatsPointUI", 0, 0.05f);
        InvokeRepeating("checkExclamationMark", 0, 1f);
    }

    public void checkExclamationMark()
    {
        ExclamationMark.SetActive(false);
        if(LevelBonusOn) return;   // 레벨 보너스 = 쓸 포인트가 없어요 (포인트가 쌓여도 빨간 점 안 띄워요)
        // 2026-11-30 빨간 점 점검: 최대 레벨 스탯이 있으면 범위를 넘어 1초마다 예외가 났어요 → NextCost 로 (최대 = -1 은 건너뜀)
        for(int i = 0; i < statsDatas.Count; i ++)
        {
            int lv = statsDatas[i]._statsLevel;
            if(lv >= 0 && lv < requiredStats_per_level.Length && statPoint >= requiredStats_per_level[lv])
                ExclamationMark.SetActive(true);
        }
    }

    public void UpgradeStats(StatsData data)
    {
        if(statPoint >= requiredStats_per_level[data._statsLevel]) {
            selectedStatsData = data;
            Text_StatsPopup.text = "보유 중인 스탯: " + statPoint + "\n" + "필요 스탯: " + requiredStats_per_level[data._statsLevel];
            StatsUpgrade_Popup.SetActive(true);
        } else
            LackPoint_Error.SetActive(true);
    }

    public void popUP_UpgradeStats()
    {
        statPoint -= requiredStats_per_level[selectedStatsData._statsLevel];
        UsedPoint += requiredStats_per_level[selectedStatsData._statsLevel];
        selectedStatsData.UpgradeStat();
        setStatsPointUI();
    }

    // 새 정보 창 (2026-11-28, Remaster/InfoSheetUI.cs): 다음 레벨에 필요한 포인트 (-1 = 최대) · 확인 창 없이 바로 올리기
    public StatsData DataOf(StatsData.TypeofStat t) => statsDatas.Find(x => x != null && x._typeOfStat == t);
    public int NextCost(StatsData.TypeofStat t)
    {
        var d = DataOf(t);
        if(d == null || d._statsLevel >= requiredStats_per_level.Length) return -1;
        return requiredStats_per_level[d._statsLevel];
    }
    public bool UpgradeDirect(StatsData.TypeofStat t)
    {
        var d = DataOf(t);
        int c = NextCost(t);
        if(d == null || c < 0 || statPoint < c) return false;
        statPoint -= c;
        UsedPoint += c;
        d.UpgradeStat();
        setStatsPointUI();
        return true;
    }

    // ---- 레벨 보너스 (2026-12-02 사용자 B안: "능력치 주는 곳이 안 그래도 많은데" + "유저 레벨이 오르는 merit 는 필요해")
    //  포인트를 골라 찍는 건 없애고, 레벨이 오르면 공격력이 저절로 올라요. 이미 찍은 포인트는 안 옮겨요 (사용자 "이미 찍은 사람은 아쉬운 거지 그냥 없애")
    //  값 = '그 레벨까지 받은 포인트를 전부 데미지에 찍은 것' — 밸런스 시뮬레이터(sim/sim.js damageStatPct(statPointsAt))가 가정한 값과 같아요
    //   + 계단 사이를 부드럽게 (다음 칸까지 모은 만큼) → 레벨이 오를 때마다 조금씩 올라요
    //  나머지 능력치(공격 속도 · 치명 · 스턴 · 골드 · 경험치 …)는 0 · level_bonus 0 = 예전 능력치 포인트 · level_bonus_mul = 배율
    public static bool LevelBonusOn => Tuning.Get("level_bonus", 1f) > 0f;
    static readonly int[] LbCost = { 1, 2, 4, 8, 10, 15, 20, 25, 30, 35, 50, 65, 85, 95, 110, 130, 150, 200, 250, 300, 350, 400, 450, 500, 1000, 2000, 3000, 4000, 5000, 6000, 10000 };   // = requiredStats_per_level
    public static long PointsAt(int lvl)   // Player.setStats 와 같은 규칙: 30레벨부터 레벨당 1 · 500부터 3 · 750부터 6 · 900부터 10
    {
        long p = 0;
        if(lvl >= 30) p += lvl - 29;
        if(lvl >= 500) p += 2L * (lvl - 499);
        if(lvl >= 750) p += 3L * (lvl - 749);
        if(lvl >= 900) p += 4L * (lvl - 899);
        return p;
    }
    static int lbLvl = -1; static float lbMul = -1f, lbVal;
    public static float LevelBonusAt(int lvl)   // 공격력 + (0.37 = +37%)
    {
        float mul = Tuning.Get("level_bonus_mul", 1f);
        if(lvl == lbLvl && mul == lbMul) return lbVal;
        double pts = PointsAt(lvl); int lv = 0;
        while(lv < LbCost.Length && pts >= LbCost[lv]) { pts -= LbCost[lv]; lv++; }
        double frac = lv < LbCost.Length ? pts / LbCost[lv] : 0.0;
        lbLvl = lvl; lbMul = mul; lbVal = (float)((lv + frac) * 0.05) * mul;
        return lbVal;
    }

    public float getStatAmount(StatsData.TypeofStat data)
    {
        if(LevelBonusOn) return data == StatsData.TypeofStat.Damage && Player.instance != null ? LevelBonusAt(Player.instance.Lvl) : 0f;
        for(int i = 0; i < statsDatas.Count; i++) {
            if(statsDatas[i]._typeOfStat == data)
                return statsDatas[i].getStat();
        }
        return 0;
    }

    public int getStatLevel(StatsData.TypeofStat data)
    {
        for(int i = 0; i < statsDatas.Count; i++) {
            if(statsDatas[i]._typeOfStat == data)
                return statsDatas[i]._statsLevel;
        }
        return 0;
    }

    public void Reset()
    {
        if(GameManager.GetMoney() >= 100000000) {
            GameManager.SetMoney(-100000000);
            statPoint += UsedPoint;
            UsedPoint = 0;
            for(int i = 0; i < statsDatas.Count; i++) {
                statsDatas[i]._statsLevel = 0;            
            }
            setStatsPointUI();
        } else {
            Reset_Error.gameObject.SetActive(true);
        }
    }

    public void setStatsPointUI()
    {
        statPointText.text = statPoint.ToString();

        foreach(StatsData s in statsDatas) {
            s.setStatUI();
        }

        ResetButton.interactable = UsedPoint > 0;
    }

    public void LoadData(GameData data)
    {
        for(int i = 0; i < statsDatas.Count; i++) {
            data.Stats_Level.TryGetValue(statsDatas[i].id, out int value);
            statsDatas[i]._statsLevel = value;
        }

        this.statPoint = data.StatsPoint;
        this.UsedPoint = data.UsedPoint;
    }

    public void SaveData(GameData data)
    {
        for(int i = 0; i < statsDatas.Count; i++) {
            if(data.Stats_Level.ContainsKey(statsDatas[i].id)) {
                data.Stats_Level.Remove(statsDatas[i].id);
            }
            data.Stats_Level.Add(statsDatas[i].id, statsDatas[i]._statsLevel);

        }


        data.StatsPoint = this.statPoint;
        data.UsedPoint = this.UsedPoint;
    }
}
