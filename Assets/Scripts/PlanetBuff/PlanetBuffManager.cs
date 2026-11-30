using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlanetBuffManager : MonoBehaviour, IDataPersistence
{
    public static PlanetBuffManager instance;

    public GameObject BuyTab;

    PlanetBuff current;

    public PlanetBuff[] Buffs;

    public Slider stageIconSlider;
    public Image[] StageIcons;
    public Image[] StageIconInner;

    [Header("#----Error Tab")]
    public GameObject ErrorTab;

    [Header("#----Exclamation Mark")]
    public GameObject ExclamationMark;

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        InvokeRepeating("checkLockCover", 0, 0.5f);
    }

    public void checkLockCover()
    {
        for(int i = 1; i < Buffs.Length; i++) {
            Buffs[i].Cover.SetActive(!(Buffs[i - 1].Level >= 5));
        }

        stageIconSlider.maxValue = 70;
        stageIconSlider.value = 0;
        for(int i = 0; i < Buffs.Length; i++) {
            if(Buffs[i].Level >= 5) {
                stageIconSlider.value += 10;
                StageIcons[i].color = new Color(0.07843138f, 0.682353f, 0.9803922f);
                StageIconInner[i].color = new Color(0.2352941f, 1, 1);
            } else if(Buffs[i].Level >= 0 && Buffs[i].Level < 5){
                StageIcons[i].color = new Color(1, 0.8431373f, 0);
                StageIconInner[i].color = new Color(1, 1, 0.4941176f);
                break;
            } else {
                StageIcons[i].color = new Color(0.282353f, 0.2901961f, 0.3960784f);
                StageIconInner[i].color = new Color(0.4862745f, 0.4980392f, 0.6352941f);
                break;
            }
        }

        ExclamationMark.SetActive(false);
        for(int i = 0; i < Buffs.Length; i++) {
            if(!Buffs[i].Cover.activeSelf && !Buffs[i].maxText.activeSelf) {
                if(GameManager.GetParts() >= Buffs[i].getBuffPriceParts()) {
                    ExclamationMark.SetActive(true);
                    break;
                }
            }
        }
    }

    public void OpenBuyTab(PlanetBuff data)
    {
        if(GameManager.GetParts() >= data.getBuffPriceParts()) {
            BuyTab.SetActive(true);
            current = data;
        } else {
            ErrorTab.SetActive(true);
        }
    }

    public void Upgrade()
    {
        current.Upgrade();

        SoundManager.Instance.Invoke("playBuffSFX", SoundManager.Instance.click.length);
    }

    // 경제 버프 (2026-11-25, PlanetBuff.MaxOf 참고)
    static float V(PlanetBuff.BuffType t) => instance != null ? instance.getValue(t) : 0f;
    public static float OfflineBonus => V(PlanetBuff.BuffType.DamageIncrease);
    public static float OfflineExtraHours => V(PlanetBuff.BuffType.AttackSpeedIncrease);
    public static float DustBonus => V(PlanetBuff.BuffType.CritDamageIncrease);
    public static float OreBonus => V(PlanetBuff.BuffType.StunIncrease);
    public static float StoneBonus => V(PlanetBuff.BuffType.CritChanceIncrease);
    public static float TowerTimeCut => Mathf.Clamp(V(PlanetBuff.BuffType.BulletSpeedIncrease), 0f, 0.9f);
    // 상점에서 산 것은 버프를 안 붙여요 (IAPManager.GrantStep 이 켜요, 2026-11-30 — 예전엔 산 강화석에도 '강화석 획득'이 붙었어요)
    public static bool ExactGrant;
    public static long Ore(long n) { if(n <= 0 || ExactGrant) return n; long r = (long)System.Math.Round(n * (1.0 + OreBonus)); return Lucky("matx2", 0.05f) ? r * 2 : r; }
    // 작은 수도 의미 있게: 소수점 몫은 확률로 · 행운의 광석·강화석 (바깥 고리) = 두 배 확률
    public static int Stones(int n) { if(n <= 0 || ExactGrant) return n; float f = n * (1f + StoneBonus); int k = Mathf.FloorToInt(f); k += Random.value < f - k ? 1 : 0; return Lucky("matx2", 0.05f) ? k * 2 : k; }

    // ---- 버프 트리 새 칸 (2026-11-30 사용자 "30칸 트리" · Remaster/BuffTreeUI.cs) — 레벨은 기존 buffLevel 에 "bt_" + 키 로 같이 저장
    public static readonly Dictionary<string, int> TreeLv = new Dictionary<string, int>();
    public static int TreeLevel(string key) => TreeLv.TryGetValue(key, out int v) ? v : 0;
    // 던전 보상: Lv.10 = +20% (Tuning bt_dungeon_max) — 골드 · 경험치 · 강화석
    public static float DungeonRewardMul => 1f + Tuning.Get("bt_dungeon_max", 0.2f) * TreeLevel("dungeon") / 10f;
    public static long DungeonGold(long g) => g <= 0 ? g : (long)System.Math.Round(g * (double)DungeonRewardMul);
    public static int DungeonInt(int n) { if(n <= 0) return n; float f = n * DungeonRewardMul; int k = Mathf.FloorToInt(f); return k + (Random.value < f - k ? 1 : 0); }
    public static int DungeonIntShown(int n) => n <= 0 ? n : Mathf.RoundToInt(n * DungeonRewardMul);
    // 가운데 고리 (2026-11-30 사용자 "안 고리부터 차례로"): 값 = Lv.10 최대 × 레벨 / 10 (Tuning bt_<키>_max) · 소수 몫은 확률로
    static float TreeVal(string key, float max) => Tuning.Get("bt_" + key + "_max", max) * TreeLevel(key) / 10f;
    public static int Chance(float f) { if(f <= 0f) return 0; int k = Mathf.FloorToInt(f); return k + (Random.value < f - k ? 1 : 0); }
    public static float BossGoldMul => 1f + TreeVal("bossgold", 0.3f);     // 보스 골드 +30%
    public static float GateGoldMul => 1f + TreeVal("gategold", 0.3f);     // 관문 골드 +30% (관문 보스)
    public static float BossExpMul => 1f + TreeVal("bossexp", 0.3f);       // 보스 경험치 +30%
    public static int LevelUpParts() => Chance(TreeVal("lvparts", 2f));     // 레벨 업마다 우주석 +2
    public static float PartsMul => 1f + TreeVal("parts", 0.1f);           // 우주석 획득 +10% (돈으로 산 우주석은 빼요)
    public static int GateDust() => Chance(TreeVal("gatedust", 1f));        // 관문 돌파 때 별의 먼지 +1
    public static int BossDust() => Chance(TreeVal("bossdust", 1f));        // 보스 처치 때 별의 먼지 +1
    public static int DungeonExtraTickets() => Chance(TreeVal("dgticket", 1f));   // 하루 던전 입장권 +1 (Lv × 10% 확률 · Lv.10 = 늘 +1)
    public static int DungeonExtraLife() => Chance(TreeVal("dglife", 1f));
    // 바깥 고리 (2026-11-30 사용자 "바깥 고리 버프도 이어서")
    public static bool Lucky(string key, float max) => TreeLevel(key) > 0 && Random.value < TreeVal(key, max);   // 행운의 ○○ = 두 배가 될 확률 (Lv.10 = 5%)
    public static float StageBonusPct => TreeVal("stagebonus", 0.1f);       // 스테이지 보너스: 그 스테이지에서 번 골드의 +10% 를 보스 처치 때 더
    public static float OfflineExpMul => 1f + TreeVal("offexp", 0.2f);      // 쉬는 동안 경험치 +20%
    public static int BossStones() => Chance(TreeVal("bossmat", 1f));        // 보스 강화석: 보스를 잡을 때 일반 강화석 평균 +1
    public static int OfflineStones(double hours) => Chance((float)(TreeVal("offstone", 1f) * hours));   // 쉬는 동안 강화석: 1시간마다 평균 +1
    public static int ReturnGift() => Chance(TreeVal("retgift", 1f));        // 돌아오면 선물: 8시간 넘게 쉬면 일반 뽑기권 +1 (Lv × 10% 확률)
    public static int RecordDust() => Chance(TreeVal("record", 3f));
    public static float SpeedTimeMul => 1f + TreeVal("speedtime", 0.2f);    // 가속 시간 +20% (무료 보상으로 받는 2배 가속만 · 산 것은 그대로)         // 기록 보너스: 최고 기록을 넘기고 환생하면 별의 먼지 평균 +3         // 던전 목숨 +1 (2026-11-30 사용자: 던전엔 시간 제한이 없어서 '던전 시간' 대신 · Lv × 10% 확률 · Lv.10 = 늘 +1)

    public float getValue(PlanetBuff.BuffType type)
    {
        for(int i = 0; i < Buffs.Length; i++) {
            if(Buffs[i].buffType == type) {
                return Buffs[i].value;
            }
        }
        return 0;
    }

    public void LoadData(GameData data)
    {
        for(int i = 0; i < Buffs.Length; i++) {
            data.buffLevel.TryGetValue(Buffs[i].id, out int value);
            Buffs[i].Level = value;
            Buffs[i].ChangeShopSetting();
        }
        TreeLv.Clear();
        foreach(var kv in data.buffLevel) if(kv.Key != null && kv.Key.StartsWith("bt_")) TreeLv[kv.Key.Substring(3)] = kv.Value;
    }

    public void SaveData(GameData data)
    {
        for(int i = 0; i < Buffs.Length; i++) {
            if(data.buffLevel.ContainsKey(Buffs[i].id))
                data.buffLevel.Remove(Buffs[i].id);
            data.buffLevel.Add(Buffs[i].id, Buffs[i].Level);
        }
        foreach(var kv in TreeLv) {
            string k = "bt_" + kv.Key;
            if(data.buffLevel.ContainsKey(k)) data.buffLevel.Remove(k);
            data.buffLevel.Add(k, kv.Value);
        }
    }
}
