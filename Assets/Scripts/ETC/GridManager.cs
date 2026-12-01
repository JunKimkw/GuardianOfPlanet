using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class GridManager : MonoBehaviour
{
    public static GridManager instance;

    public GameObject[] grids;

    public GameObject MineGrid;
    public GameObject DungeonGrid;
    public GameObject LabGrid;

    public GameObject[] VillageGUIs;

    public GameObject[] MineGUIs;

    public GameObject[] AdventureGUIs;

    public GameObject[] DungeonGUIs;

    public GameObject[] LabGUIs;

    public GameObject Bullets;

    private void Awake()
    {
        instance = this;
    }

    public void ActiveGrid(int index)
    {
        if(index > grids.Length-1) index = grids.Length-1;
        for(int i = 0; i < grids.Length; i++) {
            if(grids[i]) grids[i].SetActive(i == index);
        }
        // 픽셀 바닥을 같은 프레임에 바로 깔아요 (2026-12-01 사용자 "처음 들어가면 옛날 배경이 잠깐 나와": 바닥은 다음 프레임 Update 에서야 바뀌어서
        //  그 사이 새 그리드의 옛 그림이 보였어요. 첫 프레임이 무거우면 0.5~2초) — PixelGround.cs PgNow
        var am = AugmentManager.Instance;
        if(am != null && am.UI != null) am.UI.PgNow();

        //Check
        StageManager.instance.checkAllPlanetState();
    }

    public void ToVillage()
    {
        //Check
        StageManager.instance.checkAllPlanetState();
        if(Railmanager.Instance) Railmanager.Instance.isInMine = false;   // 2026-12-01 광산 정리: 광산이 없어도 돼요
        //Camear
        Camera.main.transform.position = new Vector3(Camera.main.transform.position.x, 0, Camera.main.transform.position.z);

        if(Bullets) Bullets.SetActive(true);
        MineGUI(false);
        AdventureGUI(false);
        DungeonGUI(false);
        LabGUI(false);
        VillageGUI(true);

        //Grid
        if(DungeonGrid) DungeonGrid.SetActive(false);
        if(LabGrid) LabGrid.SetActive(false);
        if(MineGrid) MineGrid.SetActive(false);
        ActiveGrid(InfiniteStage.Instance.CurrentStage / 80);
    }

    public void ToMine()
    {
        if(Railmanager.Instance) Railmanager.Instance.isInMine = true;
        AdventureGUI(false);
        VillageGUI(false);
        DungeonGUI(false);
        LabGUI(false);
        MineGUI(true);
        if(Bullets) Bullets.SetActive(false);

        if(DungeonGrid) DungeonGrid.SetActive(false);
        if(LabGrid) LabGrid.SetActive(false);
        if(MineGrid) MineGrid.SetActive(true);
        ActiveGrid(-1);
        Time.timeScale = GameManager.SpeedBase;   // 바탕 속도 (표시 x1)
    }

    public void ToPlanet(int index)
    {
        VillageGUI(false);
        MineGUI(false);
        DungeonGUI(false);
        LabGUI(false);
        AdventureGUI(true);
        ActiveGrid(index);
    }

    public void ToDungeon()
    {
        VillageGUI(false);
        MineGUI(false);
        AdventureGUI(false);
        LabGUI(false);
        DungeonGUI(true);

        if(DungeonGrid) DungeonGrid.SetActive(true);
        if(LabGrid) LabGrid.SetActive(false);
        if(MineGrid) MineGrid.SetActive(false);
        ActiveGrid(-1);
    }

    public void ToLab()
    {
        AdventureGUI(false);
        VillageGUI(false);
        DungeonGUI(false);
        MineGUI(false);
        LabGUI(true);

        if(DungeonGrid) DungeonGrid.SetActive(false);
        if(LabGrid) LabGrid.SetActive(true);
        if(MineGrid) MineGrid.SetActive(false);
        ActiveGrid(-1);
        Time.timeScale = GameManager.SpeedBase;   // 바탕 속도 (표시 x1)
    }

    // 2026-12-01 Hierarchy 정리 (연구소 · 광산 물건을 지워요): 지운 칸(null · Missing)은 건너뛰어요
    static void SetAll(GameObject[] arr, bool a)
    {
        if(arr == null) return;
        for(int i = 0; i < arr.Length; i++) if(arr[i]) arr[i].SetActive(a);
    }
    public void MineGUI(bool a) => SetAll(MineGUIs, a);
    public void VillageGUI(bool a) => SetAll(VillageGUIs, a);
    public void AdventureGUI(bool a) => SetAll(AdventureGUIs, a);
    public void DungeonGUI(bool a) => SetAll(DungeonGUIs, a);
    public void LabGUI(bool a) => SetAll(LabGUIs, a);
}
