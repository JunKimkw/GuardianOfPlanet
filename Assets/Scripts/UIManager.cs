using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System;

public class UIManager : MonoBehaviour
{
    public static UIManager instance;

    [Header("#-----Button Menu")]
    [Space(6)]
    public GameObject ButtonMenu;

    [Header("#-----Equip Focus Menu")]
    [Space(6)]
    public GameObject EquipFocusMenu;

    [Header("#----Resources")]
    public TextMeshProUGUI[] gold_Text;
    public TextMeshProUGUI[] diamond_Text;
    public TextMeshProUGUI[] ore_Text;
    public TextMeshProUGUI[] parts_Text;

    [Header("#---GameSpeed and AutoAttack")]
    public Button[] AutoFarmButton;
    public TextMeshProUGUI[] GameSpeedText;
    public Button noLimitAutoFarm;


    [Header("#----Top Menu Bar Exclamation Mark")]
    public GameObject TopBarExclamationMark;
    public GameObject[] menuExclamationMark;

    // Start is called before the first frame update
    void Awake()
    {
        instance = this;
    }

    private void Update()
    {
        setGoldandDiamondText();
        setGameSpeedandAuto();
        setExclamationMarkTopMenu();
    }

    public void setGameSpeedandAuto()
    {
        // 2026-12-01 Hierarchy 정리: 옛 UI 를 지워도 되게 빈 칸(null · Missing)은 건너뛰어요
        for(int i = 0; i < AutoFarmButton.Length; i++) {
            if(AutoFarmButton[i] == null) continue;
            // 리마스터: 자동 공격은 무료·무제한 (예전엔 시간제 아이템이 있어야 켜졌어요)
            AutoFarmButton[i].interactable = true;
            AutoFarmButton[i].GetComponentInChildren<TextMeshProUGUI>().text = "AUTO";

            AutoFarmButton[i].GetComponent<Image>().color = WeaponManager.instance.shootType == WeaponManager.ShootType.AutoShoot ? new Color(0.2378687f, 0.8490566f, 0) : Color.white;
            HideInPlanet(AutoFarmButton[i]);
        }

        for(int i = 0; i < GameSpeedText.Length; i++) {
            if(GameSpeedText[i] == null) continue;
            float d = GameManager.DisplaySpeed;   // 표시 배속 (실제 ÷ 바탕 1.5)
            if(d >= 0.99f)
                GameSpeedText[i].text = "x" + d.ToString("0.#");
        }

        if(noLimitAutoFarm != null) {
            noLimitAutoFarm.GetComponent<Image>().color = WeaponManager.instance.shootType == WeaponManager.ShootType.AutoShoot ? new Color(0.2378687f, 0.8490566f, 0) : Color.white;
            HideInPlanet(noLimitAutoFarm);
        }
    }

    // 행성 전투는 직접 조준만이라 자동 버튼을 숨겨요 (2026-11-30 사용자) — 자리는 그대로 두고 안 보이게만 (CanvasGroup)
    //  원정에선 메인 서랍(MainDrawerUI)이 같은 버튼을 CanvasGroup 으로 숨겨서, 여기서 숨긴 버튼만 되돌려요 (서랍과 다투지 않게)
    static readonly System.Collections.Generic.HashSet<Button> hiddenInPlanet = new System.Collections.Generic.HashSet<Button>();
    static void HideInPlanet(Button b)
    {
        if(b == null) return;
        bool hide = StageManager.PlanetManualNow;
        var cg = b.GetComponent<CanvasGroup>();
        if(hide) {
            if(cg == null) cg = b.gameObject.AddComponent<CanvasGroup>();
            if(cg.alpha != 0f || cg.blocksRaycasts) { cg.alpha = 0f; cg.blocksRaycasts = false; cg.interactable = false; }
            hiddenInPlanet.Add(b);
        } else if(hiddenInPlanet.Remove(b) && cg != null) { cg.alpha = 1f; cg.blocksRaycasts = true; cg.interactable = true; }
    }

    public void setGoldandDiamondText()
    {
        for(int i = 0; i < gold_Text.Length; i++) if(gold_Text[i] != null) gold_Text[i].text = GameManager.MoneyStringForGamemanager(GameManager.instance.money);
        for(int i = 0; i < diamond_Text.Length; i++) if(diamond_Text[i] != null) diamond_Text[i].text = string.Format("{0:#,##0}", GameManager.instance.Diamond);
        for(int i = 0; i < ore_Text.Length; i++) if(ore_Text[i] != null) ore_Text[i].text = GameManager.MoneyString(GameManager.instance.Ore);
        for(int i = 0; i < parts_Text.Length; i++) if(parts_Text[i] != null) parts_Text[i].text = GameManager.MoneyString(GameManager.instance.Parts);
    }


    public void setEquipFocus(int position)
    {
        if(EquipFocusMenu == null) return;
        EquipFocusMenu.transform.localPosition = new Vector3(position, EquipFocusMenu.transform.localPosition.y, EquipFocusMenu.transform.localPosition.z);
    }

    public void buttonMenuOpen()
    {
        if(ButtonMenu != null) ButtonMenu.SetActive(!ButtonMenu.activeSelf);
    }

    public void setExclamationMarkTopMenu()
    {
        if(TopBarExclamationMark == null) return;
        TopBarExclamationMark.SetActive(false);
        for(int i = 0; i < menuExclamationMark.Length;i++) {
            if(menuExclamationMark[i] != null && menuExclamationMark[i].activeSelf) {
                TopBarExclamationMark.SetActive(true);
                break;
            }
        }
    }
}
