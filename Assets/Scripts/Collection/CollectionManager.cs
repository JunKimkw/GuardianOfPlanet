using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class CollectionManager : MonoBehaviour, IDataPersistence
{
    public static CollectionManager Instance;

    [Header("Prefab")]
    [Space(5)]
    public CollectionData Collection_Prefab;
    public List<Enemy> Enemies_Prefab;

    [Header("Transform - Parent")]
    [Space(5)]
    public Transform Parent_Collections;

    [Header("Datas")]
    [Space(5)]
    public List<CollectionData> CollectionDatas;
    public TextMeshProUGUI collectionCollected_text;

    [Header("보상 창")]
    public GameObject DiamondReward_Tab;
    public TextMeshProUGUI DiamondReward_Text;

    [Header("경고 표시")]
    public GameObject ExclamationMark;

    public bool checkingReward;

    bool quitLoop;

    private void Awake()
    {
        Instance = this;

        InvokeRepeating("checkCollectionGUI", 0, 0.5f);
    }

    private void Start()
    {
        foreach(Enemy e in Enemies_Prefab) {
            CreateCollection(e, Parent_Collections);
        }
        // 픽셀 몬스터: 한 자리에 두 종류면 두 번째부터 따로 칸 (2026-12-04 사용자: 도감 그림이 번갈아 바뀌는 게 이상해 → 종류마다 따로 세요)
        //  첫 종류는 원래 칸 (예전 처치 수 그대로) · 새 칸 id = 프리팹 id + "@" + 종류 (저장도 그 id 로)
        foreach(Enemy e in Enemies_Prefab) {
            var kinds = PixelMob.KindsForPrefab(e);
            if(kinds != null) for(int k = 1; k < kinds.Length; k++) CreateCollection(e, Parent_Collections, kinds[k]);
        }
        // 던전 몬스터 (2026-12-04 사용자 "던전 몬스터는 도감에 없다"): 던전마다 일반 4 + 보스 1 · 처치 기준은 CollectionData.Start (dex_dun_*)
        var dm = DungeonManager.instance;
        if(dm != null && dm.DungeonDatas != null)
            foreach(var dd in dm.DungeonDatas) {
                if(dd == null || dd.DungeonEnimes == null) continue;
                int n = 0;
                foreach(var e in dd.DungeonEnimes) if(e != null && !CollectionDatas.Exists(x => x.id == e.id)) CreateDungeonCollection(e, dd, e.name.Contains("Boss") ? 0 : ++n);
            }
    }
    void CreateDungeonCollection(Enemy enemy, DungeonData dd, int normalNo)
    {
        CollectionData _C = Instantiate(Collection_Prefab);
        CollectionDatas.Add(_C);
        _C.transform.SetParent(Parent_Collections, false);
        _C.Collection_MonsterImage.sprite = enemy.RawImage;
        _C.Collection_Stage.text = normalNo == 0 ? "던전 보스" : "던전 몬스터 " + normalNo;
        _C.id = enemy.id;
        _C.dungeon = true;
        _C._typeofEnemy = normalNo == 0 ? CollectionData.typeofEnemy.boss : CollectionData.typeofEnemy.normal;
        _C.Boss_Obj.SetActive(normalNo == 0);
    }
    public void CreateCollection(Enemy enemy, Transform Parent, string kind = null)
    {
        CollectionData _C = Instantiate(Collection_Prefab);
        CollectionDatas.Add(_C);
        _C.transform.SetParent(Parent, false);
        _C.Collection_MonsterImage.sprite = enemy.RawImage;
        _C.Collection_Stage.text = FindStageName(enemy);
        _C.id = kind == null ? enemy.id : enemy.id + "@" + kind;

        if(enemy._typeofEnemy == Enemy.typeofEnemy.normal) {
            _C._typeofEnemy = CollectionData.typeofEnemy.normal;
            _C.Boss_Obj.SetActive(false);
        } else {
            _C._typeofEnemy = CollectionData.typeofEnemy.boss;
            _C.Boss_Obj.SetActive(true);
        }
    }

    public string FindStageName(Enemy enemy)
    {
        if(enemy._typeofEnemy == Enemy.typeofEnemy.normal) {
            for(int i = 0; i < StageManager.instance.planets.Count; i++) {
                for(int x = 0; x < StageManager.instance.planets[i].StagesOfThisPlanet.Length; x++) {
                    for(int j = 0; j < StageManager.instance.planets[i].StagesOfThisPlanet[x].enemiesPrefab.Length; j++) {
                        if(StageManager.instance.planets[i].StagesOfThisPlanet[x].enemiesPrefab[j] == enemy)
                            return StageManager.instance.planets[i].PlanetName + " " + StageManager.instance.planets[i].StagesOfThisPlanet[x].StageName;

                    }
                }
            }
        } else if(enemy._typeofEnemy == Enemy.typeofEnemy.boss) {
            for(int i = 0; i < StageManager.instance.planets.Count; i++) {
                for(int x = 0; x < StageManager.instance.planets[i].StagesOfThisPlanet.Length; x++) {
                    for(int j = 0; j < StageManager.instance.planets[i].StagesOfThisPlanet[x].bossPrefab.Length; j++) {
                        if(StageManager.instance.planets[i].StagesOfThisPlanet[x].bossPrefab[j] == enemy)
                            return StageManager.instance.planets[i].PlanetName + " " + StageManager.instance.planets[i].StagesOfThisPlanet[x].StageName;

                    }
                }
            }
        }
        return "";
    }

    public void addEnemyKilled(Enemy enemy)
    {
        {   // 던전 몬스터도 세요 (2026-12-04 · 예전엔 던전 일반 적을 건너뛰었어요)
            var c = CollectionDatas.Find(x => x.id == enemy.id);
            // 픽셀 몬스터 두 번째 종류면 그 종류 칸 (2026-12-04, 위 Start)
            var pm = enemy.GetComponent<PixelMob>();
            if(pm != null && !string.IsNullOrEmpty(pm.KindName)) { var kc = CollectionDatas.Find(x => x.id == enemy.id + "@" + pm.KindName); if(kc != null) c = kc; }
            if(c != null) c.Killed_Num++;
        }
        checkCollectionGUI();
    }

    public void checkCollectionGUI()
    {
        //Check KilledNum
        for(int i = 0; i < CollectionDatas.Count; i++) {
            CollectionDatas[i].checkEarnDiamond();
        }

        ExclamationMark.SetActive(false);
        for(int i = 0; i < CollectionDatas.Count; i++) {
            for(int j = 0; j < CollectionDatas[i].EarnDiamond.Length; j++) {
                if(CollectionDatas[i].EarnDiamond[j] == 1) {
                    ExclamationMark.SetActive(true);
                    break;
                }
            }
        }

        quitLoop = false;
        // (2026-11-27) 새 도감 창 A 는 '받기' 버튼으로 모아 받아요 → 예전처럼 0.5초마다 하나씩 저절로 주지 않아요
        //  (예전 방식은 새 창에서 메시지가 줄줄이 쌓였어요). 2026-11-27 원래 도감 창으로 돌려서 기본 1 = 예전처럼 저절로, 0 = 새 창 받기 버튼용
        //  (2026-11-28) 새 도감 판(collection_sheet 1)은 '받기' 버튼으로 한 번에 받아요 → 저절로 주기는 꺼요. 저절로 주기는 보상 창이 도감 창 안에 있어서,
        //  도감 창이 닫혀 있으면 안 보이는 보상 창이 켜진 채로 남아 그 뒤 보상이 멈췄어요 (사용자: 도감 다이아 보상이 안 받아져요)
        if(!DiamondReward_Tab.activeSelf && Tuning.Get("collection_auto_claim", 1f) > 0f && Tuning.Get("collection_sheet", 1f) <= 0f) {
            for(int i = 0; i < CollectionDatas.Count; i++) {
                for(int j = 0; j < CollectionDatas[i].EarnDiamond.Length; j++) {
                    if(CollectionDatas[i].EarnDiamond[j] == 1) {
                        if(j == 0) {
                            EarnDiamond(20);
                        } else if(j == 1) {
                            EarnDiamond(40);
                        } else if(j == 2) {
                            EarnDiamond(75);
                        } else if(j == 3) {
                            EarnDiamond(100);
                        } else if(j == 4) {
                            EarnDiamond(150);
                        } else if(j == 5) {
                            EarnDiamond(300);
                        }
                        CollectionDatas[i].EarnDiamond[j] = 2;
                        quitLoop = true;
                        break;
                    }
                }

                if(quitLoop)
                    break;
            }
        }


        //Check User Icon
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i]._typeofEnemy == CollectionData.typeofEnemy.boss && !CollectionDatas[i].dungeon) {
                if(CollectionDatas[i].grade != CollectionData.Grade.Unknown) {
                    UserIconManager.Instance.unlockBossIcon(CollectionDatas[i].id);
                }
            }
        }

        int count = 0;
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].grade == CollectionData.Grade.Master) {
                count++;
            }
        }
        collectionCollected_text.text = count + "/" + CollectionDatas.Count;
    }


    public void EarnDiamond(int diaAmount)
    {
        GameManager.SetDiamond(diaAmount);
        DiamondReward_Text.text = diaAmount + "개";
        DiamondReward_Tab.SetActive(true);
    }

    public int getHigherGradeCollectionFoundAmount(CollectionData.Grade data)
    {
        int sum = 0;
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].grade >= data) {
                sum++;
            }
        }
        return sum;
    }

    public int getGradeCollectionFoundAmount(CollectionData.Grade data)
    {
        int sum = 0;
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].grade == data) {
                sum++;
            }
        }
        return sum;
    }

    public int getNormalCollectionFoundAmount()
    {
        int sum = 0;
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].grade > 0 && CollectionDatas[i]._typeofEnemy == CollectionData.typeofEnemy.normal) {
                sum++;
            }
        }
        return sum;
    }

    public int getBossCollectionFoundAmount()
    {
        int sum = 0;
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].grade > 0 && CollectionDatas[i]._typeofEnemy == CollectionData.typeofEnemy.boss) {
                sum++;
            }
        }
        return sum;
    }

    public bool getEnemyKilledNumber(Enemy e)
    {
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(CollectionDatas[i].id == e.id) {
                return CollectionDatas[i].grade >= CollectionData.Grade.Silver;
            }
        }
        return false;
    }

    public void LoadData(GameData data)
    {
        for(int i = 0; i < CollectionDatas.Count; i++) {
            data.Collection_KilledAmount.TryGetValue(CollectionDatas[i].id, out int value);
            CollectionDatas[i].Killed_Num = value;

            data.Collection_Grade.TryGetValue(CollectionDatas[i].id, out int value2);
            CollectionDatas[i].grade = (CollectionData.Grade)value2;

            for(int j = 0; j < CollectionDatas[i].EarnDiamond.Length; j++) {
                data.Collection_EarnDiamond.TryGetValue(CollectionDatas[i].id + "EarnDiamond" + j, out int value3);
                CollectionDatas[i].EarnDiamond[j] = value3;
            }
        }
    }

    public void SaveData(GameData data)
    {
        for(int i = 0; i < CollectionDatas.Count; i++) {
            if(data.Collection_KilledAmount.ContainsKey(CollectionDatas[i].id))
                data.Collection_KilledAmount.Remove(CollectionDatas[i].id);

            data.Collection_KilledAmount.Add(CollectionDatas[i].id, CollectionDatas[i].Killed_Num);

            //등급
            if(data.Collection_Grade.ContainsKey(CollectionDatas[i].id))
                data.Collection_Grade.Remove(CollectionDatas[i].id);

            data.Collection_Grade.Add(CollectionDatas[i].id, ((int)CollectionDatas[i].grade));

            for(int j = 0; j < CollectionDatas[i].EarnDiamond.Length; j++) {
                if(data.Collection_EarnDiamond.ContainsKey(CollectionDatas[i].id + "EarnDiamond" + j))
                    data.Collection_EarnDiamond.Remove(CollectionDatas[i].id + "EarnDiamond" + j);

                data.Collection_EarnDiamond.Add(CollectionDatas[i].id + "EarnDiamond" + j, CollectionDatas[i].EarnDiamond[j]);
            }
        }
    }
}
