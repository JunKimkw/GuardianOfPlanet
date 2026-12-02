using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;
using System;

public class DungeonManager : MonoBehaviour, IDataPersistence
{
    public static DungeonManager instance;

    [Header("Dungeons Data")]
    public List<DungeonData> DungeonDatas;

    [Header("player health")]
    int playerHealth;

    [Header("Dungeon UIs")]
    public TextMeshProUGUI DungeonHealth;
    public TextMeshProUGUI DungeonRemainEnemy;

    [Header("Gameobjects")]
    public TransformTab transform_tab;

    [Header("Dungeon Enemy Info")]
    public GameObject MapInfoTab;
    public Transform EnemiesParent;
    public TextMeshProUGUI TotalEnemyText;
    public TextMeshProUGUI StageInfoTitle;

    public Image EnemyInfo_Image;
    public TextMeshProUGUI Health_Text;
    public TextMeshProUGUI Movement_Text;
    public TextMeshProUGUI Stun_Text;

    [Header("#--Daily Ticket")]
    public int DungeonTicket;

    [Header("#--ResultTab")]
    public GameObject Result_VictoryTab;
    public GameObject Result_DefeatTab;
    public TextMeshProUGUI GoldPriceText;
    public TextMeshProUGUI EXPPriceText;
    public GameObject[] stonePriceObj;

    [Header("Error Tab")]
    public GameObject ErrorTab;

    [Header("#-----Pause Tab")]
    public GameObject PauseTab;
    public TextMeshProUGUI pauseTab_CurentStage;

    DungeonData currentDungeon;
    public string ResultName => currentDungeon != null ? (currentDungeon.DungeonName + " " + currentDungeon.DungeonDifficulty).Trim() : "던전";   // 결과 창 A 줄 (12-02, ResultOverlayUI)
    bool SpawningEnemy;
    int TotalKilledEnemy;
    int KilledEnemy;
    int SpawnedEnemy;
    int enemySpawnIndex;

    //Daily ExtraDungeonTicket Limit
    int LimitExtraDungeonTicket;
    public int ExtraTicketsToday => LimitExtraDungeonTicket;   // 오늘 더 받은 입장권 수 (리마스터 안내 창 "오늘 N / 3", 2026-11-28)

    private void Awake()
    {
        instance = this;
    }

    public void MapSelected(DungeonData data)
    {
        MapInfoTab.SetActive(true);

        for(int i = 0; i < EnemiesParent.childCount; i++)
            EnemiesParent.GetChild(i).gameObject.SetActive(false);
        StageInfoTitle.text = DungeonNames.Show(data.DungeonName);
        TotalEnemyText.text = "출현 몬스터: " + data.getTotalEnemy() + "마리";

        for(int i = 0; i < data.DungeonEnimes.Length; i++) {
            CreateMapInfo(data.DungeonEnimes[i], data.DungeonEnimes[i].RawImage, data.DungeonEnimes[i]._typeofEnemy == Enemy.typeofEnemy.DungeonBoss);
        }
    }

    public void CreateMapInfo(Enemy enemyData, Sprite EnemyImage, bool isBoss)
    {
        for(int i = 0; i < EnemiesParent.childCount; i++) {
            if(!EnemiesParent.GetChild(i).gameObject.activeSelf) {
                EnemiesParent.GetChild(i).GetComponent<LabMonsterData>().setMonsterData(enemyData, isBoss);
                EnemiesParent.GetChild(i).gameObject.SetActive(true);
                EnemiesParent.GetChild(i).transform.GetChild(0).GetComponent<Image>().sprite = EnemyImage;
                break;
            }
        }
    }

    public void setMapInfoStats(Enemy data)
    {
        EnemyInfo_Image.sprite = data.RawImage;
        Health_Text.text = data.EnemyHealth.ToString("N0");
        Movement_Text.text = data.enemyMovingSpeed.ToString("F2");
        Stun_Text.text = data.StunResistence + "%";
    }

    public void DebugResetExtraTickets() { LimitExtraDungeonTicket = 0; setDungeonTicketText(); }   // [개발] T 키: 오늘 받은 입장권 횟수 0 (DungeonSheetUI.cs)

    public void setDungeonTicketText()
    {
        for(int i = 0; i < DungeonDatas.Count; i++) {
            DungeonDatas[i].DungeonTicket.text = DungeonTicket + "/3";
            DungeonDatas[i].DungeonEnterButton.interactable = DungeonTicket > 0;
            DungeonDatas[i].DungeonTicektBuyButton.interactable = LimitExtraDungeonTicket < 3;
        }
    }

    public void RewardByAds()
    {
        DungeonTicket++;
        LimitExtraDungeonTicket++;
        setDungeonTicketText();
    }

    public void RewardByDiamond()
    {
        if(GameManager.GetDiamond() >= 100) {
            GameManager.SetDiamond(-100);
            DungeonTicket++;
            LimitExtraDungeonTicket++;
        } else {
            ErrorTab.SetActive(true);
        }
        setDungeonTicketText();
    }

    public void Pausestage()
    {
        PauseTab.SetActive(true);
        pauseTab_CurentStage.text = DungeonNames.Show(currentDungeon.DungeonName);
    }

    //Dungeon Algorithm Related
    public async void EnterDungeon(DungeonData data)
    {
        if(DungeonTicket <= 0) {
            return;
        }

        //Sound
        SoundManager.Instance.playMusic(SoundManager.MusicType.DungeonBGM);

        //Turn Infinite Stage Off
        InfiniteStage.Instance.PauseInfiniteStage();

        currentDungeon = data;

        WeaponManager.instance.shootType = WeaponManager.ShootType.AutoShoot;
        TransformTab.instance.gameObject.SetActive(true);
        TransformTab.instance.startFading(DungeonNames.Show(data.DungeonName));

        //Default the values
        KilledEnemy = 0;
        SpawnedEnemy = 0;
        TotalKilledEnemy = 0;
        playerHealth = data.playerhealth + PlanetBuffManager.DungeonExtraLife();   // 행성 버프 트리 '던전 목숨' (2026-11-30)

        DungeonRemainEnemy.text = (currentDungeon.getTotalEnemy() - KilledEnemy).ToString();
        DungeonHealth.text = playerHealth.ToString();


        await Task.Delay(TransformTab.CoverMs(1500));   // 전환 화면이 다 덮인 뒤 (새 T2 = 약 0.35초)

        GridManager.instance.ToDungeon();
        await Task.Delay(2000);
        StartSpawningEnemy();
    }

    public void StartSpawningEnemy()
    {
        SpawningEnemy = true;
        enemySpawnIndex = 0;
        StartCoroutine(spawnEnemy());
    }

    IEnumerator spawnEnemy()
    {
        while(SpawningEnemy) {
            if(SpawnedEnemy < currentDungeon.spawnAmount[enemySpawnIndex]) {
                yield return new WaitForSeconds(currentDungeon.spawnTime[enemySpawnIndex]);
                EnemyManager.Instance.CreateDungeonEnemy(currentDungeon.DungeonEnimes[enemySpawnIndex], Enemy.typeofEnemy.Dungeon);
                SpawnedEnemy++;
            } else {
                yield return new WaitForSecondsRealtime(1);
                if(KilledEnemy >= currentDungeon.spawnAmount[enemySpawnIndex]) {
                    yield return new WaitForSeconds(2);
                    SpawnedEnemy = 0;
                    KilledEnemy = 0;
                    if(enemySpawnIndex < currentDungeon.DungeonEnimes.Length - 2) {
                        enemySpawnIndex++;
                    } else {
                        enemySpawnIndex++;
                        EnemyManager.Instance.CreateDungeonEnemy(currentDungeon.DungeonEnimes[enemySpawnIndex], Enemy.typeofEnemy.DungeonBoss);
                        break;
                    }
                }
            }
        }
    }

    public static void EnemyHit()
    {
        instance.playerHealth--;
        instance.SpawnedEnemy--;
        instance.DungeonHealth.text = instance.playerHealth.ToString();
        if(instance.playerHealth <= 0) {
            instance.dungeonFailed();
            GameManager.instance.PauseGame();
        }
    }

    public static void EnemyDeadNormal()
    {
        instance.KilledEnemy++;
        instance.TotalKilledEnemy++;

        instance.DungeonRemainEnemy.text = (instance.currentDungeon.getTotalEnemy() - instance.TotalKilledEnemy).ToString();
    }
    public static void EnemyDeadBoss()
    {
        instance.dungeonClear();
    }

    public void GiveUP()
    {
        EnemyManager.Instance.removeAllDungeonEnemies();
        dungeonFailed();
    }
    public void dungeonFailed()
    {
        SoundManager.Instance.musicSource.Stop();
        SoundManager.Instance.playDefeat();

        StopAllCoroutines();
        EnemyManager.Instance.removeAllDungeonEnemies();
        GameManager.instance.PauseGame();
        Result_DefeatTab.SetActive(true);
        RemasterUI.ShowTabResult(false, Result_DefeatTab, ResultName + " 실패", false);   // 결과 창 A (12-02)

        setDungeonTicketText();
    }
    public void dungeonClear()
    {
        SoundManager.Instance.musicSource.Stop();
        SoundManager.Instance.playVictory();

        StopAllCoroutines();
        EnemyManager.Instance.removeAllDungeonEnemies();
        GameManager.instance.PauseGame();


        Result_VictoryTab.SetActive(true);
        RemasterUI.ShowTabResult(true, Result_VictoryTab, ResultName + " 클리어", false);   // 결과 창 A (12-02)
        // 행성 버프 '던전 보상' (2026-11-30 · PlanetBuffManager.DungeonRewardMul)
        long dGold = PlanetBuffManager.DungeonGold(currentDungeon.PriceGold);
        int dExp = PlanetBuffManager.DungeonInt(currentDungeon.PriceEXP), dStone = PlanetBuffManager.DungeonInt(currentDungeon.PriceStoneAmount);
        if(PlanetBuffManager.Lucky("dg2x", 0.05f)) { dGold *= 2; dExp *= 2; dStone *= 2; }   // 행성 버프 트리 '행운의 던전' (2026-11-30)
        GoldPriceText.text = GameManager.MoneyString(dGold);
        EXPPriceText.text = GameManager.MoneyString(dExp);

        for(int i = 0; i < stonePriceObj.Length; i++) {
            stonePriceObj[i].SetActive(((int)currentDungeon.DungeonPriceStone.stoneGrade) == i);
        }

        // 깬 기록 (새 던전 창의 '소탕', 2026-11-26)
        PlayerPrefs.SetInt("dungeon_clear_" + currentDungeon.DungeonName, 1);

        //Dungeon button
        DungeonTicket--;
        setDungeonTicketText();

        //Adding
        GameManager.SetMoney(dGold);
        GameManager.Enemy_Dead_Player_EXP_UP(dExp);
        UpgradeStoneManager.instance.addStone(currentDungeon.DungeonPriceStone, dStone);
    }

    public void LoadData(GameData data)
    {
        DungeonTicket = data.DungeonTicket;
        LimitExtraDungeonTicket = data.LimitExtraDungeonTicket;
    }

    public void SaveData(GameData data)
    {
        //Daily Time and Weekly Time
        if(data.ResetTimeDailyDungeon != 0) {
            if(DateTime.Now.DayOfYear - data.ResetTimeDailyDungeon != 0) {
                LimitExtraDungeonTicket = 0;
                DungeonTicket = 3 + PlanetBuffManager.DungeonExtraTickets();   // 행성 버프 트리 '던전 입장권' (2026-11-30)
                data.ResetTimeDailyDungeon = DateTime.Now.DayOfYear;
            }
        } else {
            LimitExtraDungeonTicket = 0;
            DungeonTicket = 3 + PlanetBuffManager.DungeonExtraTickets();
            data.ResetTimeDailyDungeon = DateTime.Now.DayOfYear;   // 2026-11-28: 이게 빠져서 옛 저장은 저장할 때마다(5초) 입장권이 3장으로 돌아갔어요
        }


        data.DungeonTicket = DungeonTicket;
        data.LimitExtraDungeonTicket = LimitExtraDungeonTicket;

        setDungeonTicketText();
    }
}
