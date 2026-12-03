using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using Unity.Services.Authentication;

public class Player : MonoBehaviour, IDataPersistence
{
    [Header("Instance")]
    public static Player instance;

    public float AutoShootTime;
    [Header("PlayerInfor")]
    public string PlayerName;
    public string PlayerID;

    [Header("레벨")]
    [Space(5)]
    public int Lvl;

    [Header("경험치")]
    [Space(5)]
    public long exp;

    [Header("공격력 0.xxx")]
    [Space(5)]
    public float Attack_Damage;

    [Header("총 공격력 증가")]
    [Space(5)]

    [Header("공격속도 0 ~ 1 (%로 감소)")]
    [Range(0, 1)]
    [Space(5)]
    public float Attack_Speed;

    [Header("총알속도 0 ~ 1 (%로 감소)")]
    [Range(0, 10)]
    [Space(5)]
    public float Attack_Bullet_Speed;

    [Header("스턴확률 (%)")]
    [Space(5)]
    public float StunPower;

    [Header("전투력")]
    [Space(5)]
    public long TotalDamagePower;

    [Header("치명타 확률 (%)")]
    [Space(5)]
    public float CriticalChance;

    [Header("치명타 데미지 (0.xxx (1% = 0.01))")]
    [Space(5)]
    public float CriticalDamage;

    [Header("추가 경험치 (0.xxx (1% = 0.01))")]
    [Space(5)]
    public float ExtraEXP;

    [Header("추가 골드 (0.xxx (1% = 0.01))")]
    [Space(5)]
    public float ExtraGold;

    [Header("최종 스탯")]
    public long FinalAttack_Damage;
    public float FinalAttack_SpeedPercent;
    public float FinalAttack_Bullet_SpeedPercent;
    public float FinalStunPower;
    public float FinalCriticalChance;
    public float FinalCriticalDamage;
    [System.NonSerialized] public float RawCriticalChance;   // 능력치 · 장비 치명타 확률을 100 에서 자르기 전 값 (2026-12-01 증강 v3 1단계)
    public float FinalExtraEXP; 
    public float FinalExtraGold;

    [Header("Player Stats")]
    public int StatGiven_lvl;

    [Header("다음 레벨 경험치 Index")]
    //레벨업 관련
    public Slider expbar;
    public TextMeshProUGUI LevelText;
    public TextMeshProUGUI currentEXPText;
    public Sprite[] levelMarkSprites;
    public Image levelMarkImage;


    public int requiredLvlindex;
    // Update is called once per frame
    long previousTotalDamagePower;

    [Header("총 획득 경험치")]
    public long expTotal;

    // 리마스터: 증강 보너스를 뺀 공격력 (전투력·리더보드용)
    [HideInInspector] public long BaseAttack_Damage;
    long lastSentDamagePower = -1;
    float nextLeaderboardSendTime;

    private void Awake()
    {
        instance = this;
    }
    void Update()
    {
        previousTotalDamagePower = TotalDamagePower;

        calculateValues();

        // 경험치가 이미 필요량 이상이면 레벨업만 처리 (예전에는 경험치를 한 번 더 더해서 두 배로 받던 문제)
        int safety = 0;
        while(exp >= getEXPRequired() && safety++ < 100) {
            exp -= getEXPRequired();
            LevelUp();
        }



        // 전투력은 영구 성장 기준 (원정 증강의 일시 보너스는 제외)
        //  power_formula 1 = 새 식 (2026-11-29, ComputePower) · 0 = 예전 식 (사실상 공격력 × 5)
        if(Tuning.Get("power_formula", 1f) > 0f) TotalDamagePower = ComputePower();
        else TotalDamagePower = (long)((BaseAttack_Damage * 5 * EquipBalance.DamageMul) + (FinalAttack_SpeedPercent * 20) + (FinalAttack_Bullet_SpeedPercent * 10) + (FinalStunPower * 15) + (FinalCriticalChance * 15) + (FinalCriticalDamage * 50) + (WeaponManager.instance.getTotalWeaponLevel() * 10));

        // 리더보드 전송은 값이 바뀌었을 때만, 최소 30초 간격으로 (요청 폭주 방지)
        if(TotalDamagePower != lastSentDamagePower && Time.unscaledTime >= nextLeaderboardSendTime) {
            if(AuthenticationService.Instance.IsSignedIn) {
                LeaderBoardManager.Instance.AddTotalDamageScore(TotalDamagePower);
                lastSentDamagePower = TotalDamagePower;
                nextLeaderboardSendTime = Time.unscaledTime + 30f;
            }
        }
        if(Lvl > 1500) {
            expbar.maxValue = 1;
            expbar.value = expbar.maxValue;
            currentEXPText.text = "MAX";
            LevelText.text = "1,500";
            levelMarkImage.sprite = levelMarkSprites[2];
        } else {
            expbar.maxValue = getEXPRequired();
            expbar.value = exp;
            currentEXPText.text = (long)expbar.value + "/" + (long)expbar.maxValue;
            LevelText.text = Lvl.ToString("N0");
            levelMarkImage.sprite = Lvl >= 500 ? levelMarkSprites[1] : levelMarkSprites[0];
        }
    }


    public long getEXPRequired()
    {
        long total = 10;

        if(Lvl >= 0) {
            total += Lvl * 5;
        }

        if(Lvl >= 100) {
            total += (Lvl - 100) * 500;
        }

        if(Lvl >= 200) {
            total += (Lvl - 200) * 2500;
        }

        if(Lvl >= 300) {
            total += (Lvl - 300) * 12500;
        }

        if(Lvl >= 400) {
            total += (Lvl - 400) * 50000;
        }

        if(Lvl >= 500) {
            total += (Lvl - 500) * 100000;
        }

        if(Lvl >= 600) {
            total += (Lvl - 600) * 300000;
        }

        if(Lvl >= 700) {
            total += (Lvl - 700) * 1000000;
        }

        if(Lvl >= 800) {
            total += (Lvl - 800) * 5000000;
        }

        if(Lvl >= 900) {
            total += (Lvl - 900) * 10000000;
        }

        if(Lvl >= 1000) {
            total += (Lvl - 1000) * 15000000;
        }

        if(Lvl >= 1100) {
            total += (Lvl - 1100) * 30000000;
        }

        if(Lvl >= 1200) {
            total += (Lvl - 1200) * 50000000;
        }

        if(Lvl >= 1300) {
            total += (Lvl - 1300) * 100000000;
        }

        if(Lvl >= 1400) {
            total += (Lvl - 1400) * 300000000;
        }


        return total;
    }

    public static float GetStatsByType(Upgrade_StatsPrefab.StatsType type)
    {
        switch(type) {
            case Upgrade_StatsPrefab.StatsType.Damage:
                return instance.FinalAttack_Damage;
            case Upgrade_StatsPrefab.StatsType.AttackSpeed:
                return instance.FinalAttack_SpeedPercent;
            case Upgrade_StatsPrefab.StatsType.BulletSpeed:
                return instance.FinalAttack_Bullet_SpeedPercent;
            case Upgrade_StatsPrefab.StatsType.CritChance:
                return instance.FinalCriticalChance;
            case Upgrade_StatsPrefab.StatsType.CritDamage:
                return instance.FinalCriticalDamage;
            case Upgrade_StatsPrefab.StatsType.StunPercent:
                return instance.FinalStunPower;
            case Upgrade_StatsPrefab.StatsType.ExtraEXP:
                return instance.FinalExtraEXP;
            case Upgrade_StatsPrefab.StatsType.ExtraMoney:
                return instance.FinalExtraGold;
        }
        return 0;
    }

    // 전투력 = 영구 성장만으로 낼 수 있는 1초 피해 추정 (2026-11-29 사용자 "전투력 계산방식을 바꿔 줘")
    //  예전 식은 사실상 공격력 × 5 라 별의 가호 · 무기 강화 · 개조 · 치명 · 공속이 거의 안 들어갔어요
    //  - 공격 A = 증강 없는 공격력 × 별의 가호 (환생 나무, 영구)
    //  - 무기마다 1발 = (A + 기본 × 패시브 배율) × 무기 비율 × 장비 공격력% × 심연 정복 × 개조 피해 (WeaponBase.HitDamage 에서 원정 증강만 뺀 것)
    //    → 1초에 1발로 봐요 (무기 비율이 무기 사이 1초 피해를 맞춰 놨어요. 기본총은 장전 1초)
    //  - 기본총 + 가진 보조 무기 중 센 2개 (원정 보조 칸 2개) · 공속 ÷ (1 − 공속) · 치명 × (1 + 확률 × (1 + 치명 피해))
    //  - 던전 필요 값(RequiredDPS)도 1초 피해 기준이라 그대로 비교해요. 전체 크기는 power_scale
    //  - 추천 장착(Remaster/EquipRecommend.cs Eval)이 같은 식으로 장비 조합을 비교해요 — 여기를 바꾸면 거기도 같이 (에디터는 다르면 경고)
    long ComputePower()
    {
        var wm = WeaponManager.instance;
        if(wm == null) return 0;
        double star = AugmentManager.Instance != null ? AugmentManager.Instance.StarPowerMultiplier : 1.0;
        double a = BaseAttack_Damage * star, eq = EquipBalance.DamageMul;
        double main = 0, s1 = 0, s2 = 0;
        foreach(var w in wm.Weapons) {
            if(w == null) continue;
            bool isMain = w is MainWeapon;
            if(!isMain && w.UpgradeLevel <= 0) continue;   // 안 가진 무기
            double hit = (a + (double)w.BaseDamage * w.DamageMultiplier) * WeaponBase.Ratio(w.Side) * eq
                       * AugmentManager.AbyssWeaponMul(w.Side) * (1.0 + WeaponJob.Level(w.JobType) * WeaponJob.DamagePer);
            if(isMain) main = hit;
            else if(hit > s1) { s2 = s1; s1 = hit; }
            else if(hit > s2) s2 = hit;
        }
        double asp = 1.0 / (1.0 - Mathf.Clamp(FinalAttack_SpeedPercent, 0f, 0.75f));
        double crit = 1.0 + Mathf.Clamp01(FinalCriticalChance / 100f) * (1.0 + FinalCriticalDamage);
        return WeaponBase.ClampDamage((main + s1 + s2) * asp * crit * Tuning.Get("power_scale", 1f));
    }

    void calculateValues()
    {
        //Final Damage
        float augmentDamage = AugmentManager.Instance != null ? AugmentManager.Instance.DamageMultiplier : 1f;
        // 장비 공격력%는 여기 말고 최종 피해에 곱해요 (2026-11-25 장비 다시 맞추기, EquipBalance.DamageMul → WeaponBase.HitDamage). 장비 깡공은 공격력%로 합쳐져서 0
        BaseAttack_Damage = (long)((EquipingManager.Instance.Attack_Damage_Equip + Attack_Damage) * (1 + StatsManager.instance.getStatAmount(StatsData.TypeofStat.Damage)));
        FinalAttack_Damage = (long)(BaseAttack_Damage * (double)augmentDamage);
        // 장비 공속 v4 (2026-12-04): 장비 줄은 '발사 속도 +x%' 를 더한 값 → 게임 공속 a 로 바꿔요 (EquipBalance.AsToGame · v4 아니면 그대로)
        FinalAttack_SpeedPercent = (Attack_Speed + EquipBalance.AsToGame(EquipingManager.Instance.Attack_Speed_Equip) + StatsManager.instance.getStatAmount(StatsData.TypeofStat.Attack_Speed));
        // 장비·능력치의 탄속·기절은 2026-11-25 부터 '방어 관통'·'보스 피해'예요 (EquipBalance.Pen / BossMul). 여기선 빼요
        FinalAttack_Bullet_SpeedPercent = Attack_Bullet_Speed;
        FinalStunPower = StunPower;   // 행성 버프는 2026-11-25 부터 경제만
        FinalCriticalChance = CriticalChance + EquipingManager.Instance.Critical_Chance_Equip + StatsManager.instance.getStatAmount(StatsData.TypeofStat.CritChance);
        RawCriticalChance = Mathf.Max(0f, FinalCriticalChance);   // 100 으로 자르기 전 (증강 새 피해 계산: 넘친 확률 → 치명타 피해)
        FinalCriticalDamage = CriticalDamage + EquipingManager.Instance.Critical_Damage_Equip + StatsManager.instance.getStatAmount(StatsData.TypeofStat.CritDamage);
        FinalExtraEXP = ExtraEXP + EquipingManager.Instance.ExtraEXP_Equip + StatsManager.instance.getStatAmount(StatsData.TypeofStat.ExtraEXP) + PlanetBuffManager.instance.getValue(PlanetBuff.BuffType.EXPIncrease);
        FinalExtraGold = ExtraGold + EquipingManager.Instance.ExtraGold_Equip + StatsManager.instance.getStatAmount(StatsData.TypeofStat.ExtraMoney) + PlanetBuffManager.instance.getValue(PlanetBuff.BuffType.GoldIncrease);

        
        if(FinalAttack_Damage < 10) FinalAttack_Damage = 10;
        if(FinalStunPower < 0) FinalStunPower = 0;
        if(FinalStunPower > 70) FinalStunPower = 70;
        if(FinalCriticalChance < 0) FinalCriticalChance = 0;
        if(FinalCriticalChance > 100) FinalCriticalChance = 100;
        if(FinalCriticalDamage < 0) FinalCriticalDamage = 0;
        if(FinalExtraEXP < 0) FinalExtraEXP = 0;
        if(FinalExtraGold < 0) FinalExtraGold = 0;
        if(FinalAttack_Bullet_SpeedPercent > 4) FinalAttack_Bullet_SpeedPercent = 4;
        // 공속 최대 (2026-11-25): 1 에 가까우면 재장전 시간이 0 이 돼요. 0.75 = 발사 속도 최대 4배
        float asCap = Tuning.Get("player_as_cap", 0.75f);
        if(FinalAttack_SpeedPercent > asCap) FinalAttack_SpeedPercent = asCap;      
    }

    public void PlayerEXPUP(long exp)
    {
        expTotal += exp;
        long remainingExp = exp;

        while(remainingExp > 0) {
            // 이미 필요량을 넘겨 있으면(불러오기 직후 등) 0으로 봐요. 음수면 남은 경험치가 오히려 늘어났어요
            long expRequiredForNextLevel = System.Math.Max(0, getEXPRequired() - this.exp);

            if(remainingExp < expRequiredForNextLevel) {
                this.exp += remainingExp;
                remainingExp = 0;
            } else {
                this.exp = 0;
                remainingExp -= expRequiredForNextLevel;
                LevelUp();
            }
        }
    }



    public void LevelUp()
    {
        Lvl++;
        int lp = PlanetBuffManager.LevelUpParts();   // 행성 버프 트리 '레벨 업 우주석' (2026-11-30)
        if(lp > 0) GameManager.SetParts(lp);
        setAttackDamage();
        setStats();
    }

    public void setStats()
    {
        if(Lvl >= 30) {
            StatsManager.instance.statPoint++;
        }

        if(Lvl >= 500) {
            StatsManager.instance.statPoint += 2;
        }

        if(Lvl >= 750) {
            StatsManager.instance.statPoint += 3;
        }

        if(Lvl >= 900) {
            StatsManager.instance.statPoint += 4;
        }

        StatsManager.instance.setStatsPointUI();
    }

    // 레벨이 주는 기본 공격력 (레벨 → 값, 아래 setAttackDamage 와 같은 식) — 정보 창 '레벨 공격력' 칸이 다음 레벨 값을 미리 보여 줄 때 써요 (2026-12-02)
    public static float LevelAttackAt(int lvl)
    {
        float a = 10 + Mathf.Max(0, lvl);
        if(lvl >= 100) a += (lvl - 100) * 2;
        if(lvl >= 200) a += (lvl - 200) * 4;
        if(lvl >= 300) a += (lvl - 300) * 8;
        if(lvl >= 400) a += (lvl - 400) * 11;
        if(lvl >= 500) a += (lvl - 500) * 15;
        if(lvl >= 600) a += (lvl - 600) * 21;
        if(lvl >= 700) a += (lvl - 700) * 24;
        if(lvl >= 800) a += (lvl - 800) * 27;
        if(lvl >= 900) a += (lvl - 900) * 30;
        return a;
    }

    public void setAttackDamage()
    {
        Attack_Damage = 10;

        if(Lvl >= 0) {
            Attack_Damage += Lvl;
        }

        if(Lvl >= 100) {
            Attack_Damage += (Lvl - 100) * 2;
        }

        if(Lvl >= 200) {
            Attack_Damage += (Lvl - 200) * 4;
        }

        if(Lvl >= 300) {
            Attack_Damage += (Lvl - 300) * 8;
        }

        if(Lvl >= 400) {
            Attack_Damage += (Lvl - 400) * 11;
        }

        if(Lvl >= 500) {
            Attack_Damage += (Lvl - 500) * 15;
        }

        if(Lvl >= 600) {
            Attack_Damage += (Lvl - 600) * 21;
        }

        if(Lvl >= 700) {
            Attack_Damage += (Lvl - 700) * 24;
        }

        // 리마스터: 800·900 구간이 (Lvl - 700)을 기준으로 계산되고 ×100이 붙어 레벨 900에서 공격력이 급상승하던 문제 수정
        if(Lvl >= 800) {
            Attack_Damage += (Lvl - 800) * 27;
        }

        if(Lvl >= 900) {
            Attack_Damage += (Lvl - 900) * 30;
        }
    }

    // 2026-11-30 사용자: 자동 사냥 시간 → 가속 시간. AutoShootTime = 2배 가속 (초) · Speed25Time = 2.5배 가속 (초, 상점만)
    public void addAutoAttackTime_Sec(float time)
    {
        AutoShootTime += time;
    }
    public float Speed25Time;
    public void addSpeed25Time_Sec(float time) { Speed25Time += time; }

    public void LoadData(GameData data)
    {
        // 계정 이름이 진짜 기준 (저장 파일 이름은 예전 기록이라 비었거나 옛 이름일 수 있음)
        PlayerName = UserNameManager.HasName ? UserNameManager.ServerName : data.PlayerName;
        this.Lvl = data.lvl;
        this.exp = data.exp;
        this.AutoShootTime = data.AutoShootTime;
        this.Speed25Time = data.Speed25Time;
        // 예전 영구 2배를 산 사람 → 2배 가속 100시간 (한 번만, 2026-11-30 사용자 "영구 산 사람은 100시간")
        if(data.gameSpeedBought && !data.speedLegacyGranted) {
            this.AutoShootTime += Tuning.Get("speed_legacy_hours", 100f) * 3600f;
            data.speedLegacyGranted = true;
        }

        //추가 스탯
        this.Attack_Damage = data.Attack_Damage;
        this.Attack_Speed = data.Attack_Speed;
        this.Attack_Bullet_Speed = data.Attack_Bullet_Speed;
        this.StunPower = data.StunPower;
        this.CriticalChance = data.CriticalChance;
        this.CriticalDamage = data.CriticalDamage;
        this.ExtraEXP = data.ExtraEXP;
        this.ExtraGold = data.ExtraGold;

        this.requiredLvlindex = data.requiredLvlindex;
        setAttackDamage();
    }

    public void SaveData(GameData data)
    {
        data.PlayerName = PlayerName;
        data.lvl = this.Lvl;
        data.exp = this.exp;
        data.AutoShootTime = this.AutoShootTime;
        data.Speed25Time = this.Speed25Time;


        //추가 스탯
        data.Attack_Damage = this.Attack_Damage;
        data.Attack_Speed = this.Attack_Speed;
        data.Attack_Bullet_Speed = this.Attack_Bullet_Speed;
        data.StunPower = this.StunPower;
        data.CriticalChance = this.CriticalChance;
        data.CriticalDamage = this.CriticalDamage;
        data.ExtraEXP = this.ExtraEXP;
        data.ExtraGold = this.ExtraGold;

        data.requiredLvlindex = this.requiredLvlindex;
    }
}
