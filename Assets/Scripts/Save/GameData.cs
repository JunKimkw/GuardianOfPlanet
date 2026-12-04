using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;


// 결제 기록 한 건 (2026-11-29 사용자: 지금부터 유저가 얼마나 결제했는지 알 수 있게)
//  스토어 '데이터 보안'·'앱 개인정보 보호'에 구매 내역 수집을 표시해야 해요 (사용자가 콘솔에서)
[Serializable]
public class PurchaseRecord
{
    public string id;        // 상품 id
    public double price;     // 스토어 현지 가격 (예: 6900)
    public string currency;  // KRW · USD …
    public string tx;        // 거래 번호
    public string time;      // 받은 시각 (UTC, ISO)
}

// 행성 한 판 상태 (행성마다 따로 기억, 2026-11-25 사용자: 마을에 다녀와도 이어 가게)
[Serializable]
public class PlanetRunSave
{
    public int planet;
    public int map = -1;      // 이 맵을 깼을 때 상태 (다음 맵의 출발점)
    public int level;
    public long kills;
    public List<string> augIds = new List<string>();
    public List<int> augLevels = new List<int>();
    public List<string> stackKeys = new List<string>();
    public List<float> stackVals = new List<float>();
    public int left = -1, right = -1;
    public string fusionSlots;
    public bool abyss;        // 심연 차원의 저장 (2026-11-25)
}

[Serializable]
public class GameData
{
    //Player Infor
    public string PlayerName;
    public int lvl;
    public long exp;
    public float AutoShootTime;   // 2026-11-30 부터 = 2배 가속 시간 (초) — 예전 '자동 사냥 시간' 을 그대로 옮겨 써요
    public float Speed25Time;     // 2.5배 가속 시간 (초) — 상점 판매만 (무료로는 안 줘요)
    public bool speedLegacyGranted;   // 예전 영구 2배 산 사람에게 2배 가속 100시간을 줬나
    public bool gameSpeedBought;
    public bool noAdsBought;

    //추가 스탯
    public float Attack_Damage;
    public float Attack_Speed;
    public float Attack_Bullet_Speed;
    public float StunPower;
    public float CriticalChance;
    public float CriticalDamage;
    public float ExtraEXP;
    public float ExtraGold;

    //최종 스탯
    public int requiredLvlindex;

    //GameInfor
    public long Money;
    public int Diamond;
    public long Ores;
    public long parts;
    public float totalPlayedTime;
    public long maxMoney;

    //무기
    public SerializableDictionary<string, int> UpgradeLevel_Weapon;

    //스탯
    public int StatsPoint;
    public int UsedPoint;
    public SerializableDictionary<string, int> Stats_Level;

    //총 처치 수
    public int enemyKilled_Number;
    public SerializableDictionary<string, int> bossKilled_Number;
    public int totalBossKill;
    public long totalKilledEnemy;

    //스테이지 처치수
    public SerializableDictionary<string, bool> Stage_Cleared;
    public SerializableDictionary<string, bool> Planet_Cleared;
    public SerializableDictionary<string, int> Stage_ClearedTime;   // 맵을 깬 횟수 (반복 보상 줄이기, 2026-11-25: 예전엔 저장 안 돼서 껐다 켜면 0)

    //장비
    public SerializableDictionary<string, int> Equip_Amount;

    public SerializableDictionary<string, int> Equip_Level;
    public SerializableDictionary<string, bool> Equip_IsEquiped;
    public SerializableDictionary<string, string> Equip_SetData;
    public int currentSetIndex;

    //장비 스탯
    public SerializableDictionary<string, string> Equip_UpgradeIndex;

    //-------강화석
    public SerializableDictionary<string, int> UpgradeStone_Amount;

    //-------재료
    public SerializableDictionary<string, int> Loot_Amount;

    //도감
    public SerializableDictionary<string, int> Collection_KilledAmount;
    public SerializableDictionary<string, int> Collection_Grade;
    public SerializableDictionary<string, int> Collection_EarnDiamond;

    //출석보상
    public int DailyGachaTime;
    public int Ticket;
    public int adsPerDay;

    //Daily
    public bool DailyRewarded;
    public int ResetTimeDaily;
    public float PlayedTimeDaily;
    public int killedEnemyDaily;
    public int killedBossDaily;
    public int GachaDaily;
    public int TowerAdventureDaily;
    public int IronworkTradeDaily;
    public int OremineDaily;
    public int UnminedOreDaily;
    public int InfiniteStageDaily;

    //Weekly
    public bool WeeklyRewarded;
    public int ResetTimeWeekly;
    public float PlayedTimeWeekly;
    public int killedEnemyWeekly;
    public int killedBossWeekly;
    public int GachaWeekly;
    public int OremineWeekly;
    public int UnminedOreWeekly;
    public int DailyQuestClearWeekly;
    public int InfiniteStageWeekly;

    //Quest
    public int GachaTimeQuest;
    public int TowerAdventureQuest;
    public int OreMinedQuest;
    public int UnminedOreQuest;

    public SerializableDictionary<string, int> currentQuest;
    public SerializableDictionary<string, bool> AchieveCondition;
    public SerializableDictionary<string, bool> CompletedTab;

    //Gacha
    public int NormalBoughtCount;
    public int SpecialBoughtCount;
    public int StoneBoughtCount;

    public int NormalGachaTicket;
    public int SpecialGachaTicket;
    public int StoneGachaTicket;

    //Tower
    public string towerTime;
    public float LeftTravelTime;
    public int lastTravelTower;
    public bool isTraveling;
    public bool playerRewarded;
    public int towerAdsPerDay;
    public int towerAdsTime;

    //Drill
    public SerializableDictionary<string, int> DrillLevel;
    public SerializableDictionary<string, int> DrillDamage;

    //Trait
    public SerializableDictionary<string, int> TraitLevel;

    //Miner
    public SerializableDictionary<string, int> MinerLevel;

    //Stone Shop
    public SerializableDictionary<string, int> railShopLevel;
    public SerializableDictionary<string, long> minedStoneAmount;
    public SerializableDictionary<string, long> possessedOre;
    public SerializableDictionary<string, long> unminedOre;
    public SerializableDictionary<string, int> railDrill_DamageLevel;
    public SerializableDictionary<string, int> railDrill_AttackSpeedLevel;
    public SerializableDictionary<string, int> railDrill_luckLevel;

    public int Clicklevel;

    //Buffs
    public SerializableDictionary<string, int> buffLevel;

    //Infinite Stage
    public int StageIndex;

    //DailyAttendance
    public int RewardIndex;

    //Dungeon
    public int DungeonTicket;
    public int LimitExtraDungeonTicket;
    public int ResetTimeDailyDungeon;

    //UserIcon
    public SerializableDictionary<string, bool> isUnlocked_Icon;
    public SerializableDictionary<string, bool> isSelected_Icon;

    //Shop Data
    public SerializableDictionary<string, bool> Shop_isBought;
    public SerializableDictionary<string, bool> Shop_isActivate;
    public SerializableDictionary<string, string> Shop_leftTime;

    //Notification
    public SerializableDictionary<string, bool> notification_Bool;
    public string newUserDailyGift_LastDate;
    public bool newUserGiftBool;

    //Auto Exchange Bool
    public bool autoExchangerBought;
    public int autoExchangeIndexBool;
    public SerializableDictionary<string, bool> autoSelectedRailBool;
    public bool firstTimeGame;

    //---- 리마스터: 원정 / 증강 / 환생 (0 = 예전 세이브, 마이그레이션 필요)
    public int expeditionVersion;
    public List<string> augIds;
    public List<int> augLevels;
    public long expKills;
    public int expBossKills;
    public float expSoulStack;
    public float expSlaughterStack;
    public float expWraithStack;
    public List<string> expStackKeys;   // 리마스터 증강 누적 값 (용광로, 변이, 맹세 등)
    public List<float> expStackVals;
    public int expBlessing;          // -1 없음, 0 연쇄, 1 저주, 2 증식
    public int expRerollBag;
    public int expPity;
    public int expExtraWeapon;       // -1 없음
    public string expRoulette;       // 기본총 룰렛 결과 (2026-11-25, 칸 id 를 , 로)
    public string expFusionSlots;    // 합체로 흡수된 B → 그 칸의 새 무기 ("B:새무기;…", 숫자는 SideWeapon). 비면 없음
    public bool expLoadoutSet;
    public int expLoadoutLeft;
    public int expLoadoutRight;
    public bool expPendingSetup;
    public string freeRerollDate;
    public long savedAtUtcTicks;   // 마지막 저장 시각 (UTC Ticks). 클라우드·기기 파일 중 최신 고르기 (2026-11-28)
    public int freeRerollsUsed;
    public int adRerollsUsed;
    public long stardust;
    public List<int> rebirthTree;
    public int bestExpeditionStage;
    public int rebirthCount;
    public int aug3Rebirths;            // 증강 v3 인정 환생 수 (최고 기록의 90% 이상 · 첫 환생은 늘) — 해금 (2026-12-02 6단계)
    public int aug3LastTopKw;           // 지난 원정에서 가장 많이 모은 키워드 (AugTag + 1, 0 = 없음) — 주 키워드 기본값
    public List<string> aug3Seen;
    public List<string> augDex, augDexClaimed;   // 증강 도감: 한 번이라도 얻은 증강 · 보상 받은 것 (2026-12-04, 환생해도 남아요)
    public string aug3Seed;             // 데메테르의 씨앗: 다음 원정에 ★1 로 줄 증강 id (12-02)       // 원정 창에서 본 열린 증강 (새로 열린 카드 빨간 점)
    public List<int> rankRewardClaimed;
    public List<PurchaseRecord> purchaseLog;   // 결제 기록 (IAPManager, 2026-11-29~)   // 랭킹 등급 첫 도달 보상을 받은 등급 (0 은하 ~ 3 행성, 2026-11-29)
    public long pendingMigrationStardust;
    public int expPendingStartStage;   // 환생 후 출발 대기 중이면 출발 스테이지 (0 = 없음)
    public int expStartStage;          // 이번 원정을 출발한 스테이지 (환생 조건, 2026-12-01). 0 = 예전 저장 → 1
    public int expRunTop;              // 이번 원정에서 올라간 가장 높은 스테이지 (추락 뒤 다시 깬 스테이지는 보상 없음, 2026-12-01 증강 v3 2단계). 0 = 없음
    public int expPendingPulls, expPendingRoulettes;   // 아직 안 띄운 증강 뽑기 · 기본총 룰렛 (2026-11-30 소행성대에 있는 동안 쌓아 둬요)
    public List<PlanetRunSave> planetRuns;
    public List<int> abyssCleared;       // 깬 심연 맵 (행성 × 1000 + 맵) (2026-11-25 차원)
    public List<int> abyssClearKeys, abyssClearVals;   // 심연 맵마다 깬 횟수 (반복 보상 줄이기)
    public List<int> abyssConquered;     // 심연 정복한 행성 (그 행성 무기 피해 +20% 영구)
    public List<int> parallelBonus;      // 첫 완주 보너스를 받은 평행 행성   // 행성마다 모은 증강·무기·레벨 (2026-11-25, PlanetRun.cs)
    public List<EquipItemSave> equipItems;   // 장비 가방 (2026-11-25, 장비 하나씩). null = 예전 저장 → EquipBag.Load 가 종류별 개수에서 만들어요
    public int enhGuardTickets;              // 강화 보호권 장수 (2026-12-02, EnhanceRules · 저장은 EquipBag.Save/Load)
    public int bagExtra;                     // 다이아로 늘린 가방 칸 수 (2026-12-04, EquipBag.Extra · 0 = 안 늘림)
    public List<int> jobLevels, jobPicks;   // 무기 전직 (2026-11-26, WeaponJob). null = 예전 저장 → 특성 광석을 돌려줘요
    public List<int> clearedGates;      // 처음 이긴 신의 관문 번호 (스테이지/50). null = 아직 기록 없음(예전 세이브)
    // 소행성대 (2026-11-30, AsteroidZone): 진열대 · 보관함 (광석 코드 = 종류 × 1000 + 배율 × 100) · 상점 단계 · 받을 것 [우주석, 강화석 6등급] · 마지막 계산 시각(UTC) · 기록
    public List<int> astOreSlots, astOreInv, astUp;
    public List<double> astPend;
    public long astLastUtc, astBroken, astRare;
    public List<int> astSpecialG;   // 등급별 성운 광석 (2026-12-01)
    public int astMeteor;
    public int astHardUse;   // 소행성 강화: 지금 쓰는 단계 (2026-12-01, 산 단계 안에서 ◀ ▶ 로 낮추고 올려요)
    public List<int> astMetLogKind, astMetLogCode; public List<long> astMetLogAmt;   // 운석 '최근 얻은 것' (2026-12-01 사용자 "껐다 켜도 표시되게")    // 운석 (2026-12-01, 가방에서 깨요)
    public int astSpecial;   // 성운 광석 (전설 · 고대 장비 강화 재료, 소행성대에서만)

    //Default values
    public GameData()
    {
        PlayerName = "";

        //기본 총 지급
        Money = 0;
        maxMoney = 500;
        Diamond = 0;
        Ores = 0;
        parts = 0;
        lvl = 1;
        exp = 0;
        AutoShootTime = 0;
        Speed25Time = 0;
        speedLegacyGranted = false;

        gameSpeedBought = false;
        noAdsBought = false;

        //추가 스탯
        Attack_Damage = 10;
        Attack_Speed = 0;
        Attack_Bullet_Speed = 0;
        StunPower = 0;
        CriticalChance = 0;
        CriticalDamage = 0;
        ExtraEXP = 0;
        ExtraGold = 0;

        requiredLvlindex = 0;
        totalPlayedTime = 0;

        //무기
        UpgradeLevel_Weapon = new SerializableDictionary<string, int>();

        //스탯
        StatsPoint = 0;
        UsedPoint = 0;
        Stats_Level = new SerializableDictionary<string, int>();

        //총 처치 수
        enemyKilled_Number = 0;
        bossKilled_Number = new SerializableDictionary<string, int>();
        totalBossKill = 0;
        totalKilledEnemy = 0;

        //스테이지 처치 수
        Stage_Cleared = new SerializableDictionary<string, bool>();
        Planet_Cleared = new SerializableDictionary<string, bool>();
        Stage_ClearedTime = new SerializableDictionary<string, int>();

        //장비
        Equip_Amount = new SerializableDictionary<string, int>();
        Equip_Level = new SerializableDictionary<string, int>();
        Equip_IsEquiped = new SerializableDictionary<string, bool>();
        Equip_SetData = new SerializableDictionary<string, string>();
        currentSetIndex = 0;

        //장비 스탯
        Equip_UpgradeIndex = new SerializableDictionary<string, string>();

        //-----강화석
        UpgradeStone_Amount = new SerializableDictionary<string, int>();

        //-----재료
        Loot_Amount = new SerializableDictionary<string, int>();

        //도감
        Collection_KilledAmount = new SerializableDictionary<string, int>();
        Collection_Grade = new SerializableDictionary<string, int>();
        Collection_EarnDiamond = new SerializableDictionary<string, int>();

        //출석보상
        DailyGachaTime = DateTime.Now.DayOfYear;
        Ticket = 1;
        adsPerDay = 0;

        //Daily
        DailyRewarded = false;
        ResetTimeDaily = DateTime.Now.DayOfYear;
        PlayedTimeDaily = 0;
        killedEnemyDaily = 0;
        killedBossDaily = 0;
        GachaDaily = 0;
        TowerAdventureDaily = 0;
        IronworkTradeDaily = 0;
        OremineDaily = 0;
        UnminedOreDaily = 0;
        InfiniteStageDaily = 0;

        //Weekly
        WeeklyRewarded = false;
        ResetTimeWeekly = DateTime.Now.DayOfYear;
        PlayedTimeWeekly = 0;
        killedEnemyWeekly = 0;
        killedBossWeekly = 0;
        GachaWeekly = 0;
        OremineWeekly = 0;
        UnminedOreWeekly = 0;
        DailyQuestClearWeekly = 0;
        InfiniteStageWeekly = 0;

        //Quest
        GachaTimeQuest = 0;
        TowerAdventureQuest = 0;
        OreMinedQuest = 0;
        UnminedOreQuest = 0;

        currentQuest = new SerializableDictionary<string, int>();
        AchieveCondition = new SerializableDictionary<string, bool>();
        CompletedTab = new SerializableDictionary<string, bool>();

        //Gacha
        NormalBoughtCount = 0;
        SpecialBoughtCount = 0;
        StoneBoughtCount = 0;

        NormalGachaTicket = 0;
        SpecialGachaTicket = 0;
        StoneGachaTicket = 0;

        //Tower
        towerTime = SaveTime.Format(DateTime.UtcNow);
        LeftTravelTime = 0;
        lastTravelTower = 0;
        isTraveling = false;
        playerRewarded = false;
        towerAdsPerDay = 0;
        towerAdsTime = 0;

        //Drill
        DrillLevel = new SerializableDictionary<string, int>();
        DrillDamage = new SerializableDictionary<string, int>();

        //Trait
        TraitLevel = new SerializableDictionary<string, int>();

        //Miner
        MinerLevel = new SerializableDictionary<string, int>();

        //Rail
        railShopLevel = new SerializableDictionary<string, int>();
        minedStoneAmount = new SerializableDictionary<string, long>();
        possessedOre = new SerializableDictionary<string, long>();
        unminedOre = new SerializableDictionary<string, long>();
        railDrill_DamageLevel = new SerializableDictionary<string, int>();
        railDrill_AttackSpeedLevel = new SerializableDictionary<string, int>();
        railDrill_luckLevel = new SerializableDictionary<string, int>();

        Clicklevel = 1;

        //Buff
        buffLevel = new SerializableDictionary<string, int>();

        //Infinite Stage
        StageIndex = 1;

        //Reward Attendance
        RewardIndex = 0;

        //DungeonTicket
        DungeonTicket = 3;
        LimitExtraDungeonTicket = 0;
        ResetTimeDailyDungeon = DateTime.Now.DayOfYear;

        //UserIcon
        isUnlocked_Icon = new SerializableDictionary<string, bool>();
        isSelected_Icon = new SerializableDictionary<string, bool>();

        //Shop Data
        Shop_isBought = new SerializableDictionary<string, bool>();
        Shop_isActivate = new SerializableDictionary<string, bool>();
        Shop_leftTime = new SerializableDictionary<string, string>();

        //Notification
        notification_Bool = new SerializableDictionary<string, bool>();
        newUserDailyGift_LastDate = "";
        newUserGiftBool = false;

        //Auto Exchange
        autoExchangerBought = false;
        autoExchangeIndexBool = 1;
        autoSelectedRailBool = new SerializableDictionary<string, bool>();
        firstTimeGame = true;

        //리마스터: 버전 0이면 AugmentManager가 처음 불러올 때 초기화/마이그레이션해요.
        //(예전 세이브를 JsonUtility로 읽을 때 생성자 값이 남는지와 상관없이 같은 경로로 처리)
        expeditionVersion = 0;
        augIds = new List<string>();
        augLevels = new List<int>();
        expBlessing = -1;
        expExtraWeapon = -1;
        expLoadoutLeft = -1;
        expLoadoutRight = -1;
        freeRerollDate = "";
        rebirthTree = new List<int>();
        expStackKeys = new List<string>();
        expStackVals = new List<float>();
    }
}
