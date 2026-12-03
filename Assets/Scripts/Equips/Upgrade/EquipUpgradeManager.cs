using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Threading.Tasks;

public class EquipUpgradeManager : MonoBehaviour
{
    public static EquipUpgradeManager Instance;

    public GameObject tab;
    public Button UpgradingButton;

    EquipFrame UpgradingEquip;
    [Header("Upgrading Item GUI")]
    [Space(7)]
    public EquipingData equipGUI;
    public TextMeshProUGUI UpgradeLevelText;
    public TextMeshProUGUI UpgradePercentageText;
    public Image EquipGradeFrame;
    public TextMeshProUGUI EquipGradeText;
    public TextMeshProUGUI EquipNameText;

    [Header("stats Prefab")]
    public List<Upgrade_StatsPrefab> ListOfUSP;
    public Transform USPParent;

    [Header("Stones")]
    [Space(6)]
    public Transform stoneParent;
    public List<UpgradeStoneUI> ListedStones;

    public Slider SPBar;
    public TextMeshProUGUI SPBar_Text;

    [Header("Upgrade Result")]
    public EquipingData ResultPanel_Equip;
    public TextMeshProUGUI ResultPanel_TextStar;
    public GameObject UpgradeResultTab;
    public List<Upgrade_StatsPrefab> UpgradedListOfUSP;
    public TextMeshProUGUI UpgradeResultText;
    public GameObject CantUpgrade;
    public GameObject WantToUpgradeTab;

    int CurrentEXPAdded;
    float SuccessPercent;
    float FailPercent;

    public void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        InvokeRepeating("setStoneAmountGUI", 0, 0.05f);
    }

    public void OpenUpgradeTab()
    {
        if(EquipManager.Instance.SelectedEquip.equipData.Level >= 20) {
            CantUpgrade.SetActive(true);
            return;
        } else
            gameObject.SetActive(true);

        //Default Values
        UpgradingEquip = EquipManager.Instance.SelectedEquip;
        // 고른 강화석도 같이 풀어요 (2026-12-02 버그: 예전엔 채운 양만 0 이고 돌마다 고른 개수는 남아서, 다시 열면 강화석이 줄어 보이고
        //  그대로 강화하면 예전에 골라 둔 것까지 빠졌어요 · [강화] 가 잠깐 켜졌다 꺼졌어요)
        DeSelectAll();

        //업그레이드 확률
        UpgradePercentageText.text = "성공 확률: " + SuccessPercent + "%\n실패 확률: " + FailPercent + "%";


        //장비 GUI
        equipGUI.SetEquipment(UpgradingEquip);
        equipGUI.setGUI();   // 바로 칠해요 (2026-12-03 사용자 "강화 창 들어가면 이전에 강화하려던 장비가 잠깐 보여" — 원래는 0.03초마다 도는 setGUI 가 나중에 칠했어요)

        //Set Upgrade Tab GUI
        SPBar.value = 0;
        SPBar.maxValue = UpgradingEquip.equipData.getUpgradeXP();

        for(int i = 0; i < ListedStones.Count; i++) {
            ListedStones[i].setStoneAmountText();
        }

        //Reset Prefab
        for(int i = 0; i < ListOfUSP.Count; i++) {
            ListOfUSP[i].gameObject.SetActive(false);
        }

        //StatsPrefab Create and Setting
        if(UpgradingEquip.equipData.FinalOption.option.damage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.Damage, UpgradingEquip.equipData.FinalOption.option.damage);
        if(UpgradingEquip.equipData.FinalOption.option.damagePercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.DamagePercent, UpgradingEquip.equipData.FinalOption.option.damagePercent);
        if(UpgradingEquip.equipData.FinalOption.option.AttackSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.AttackSpeed, UpgradingEquip.equipData.FinalOption.option.AttackSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.BulletSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.BulletSpeed, UpgradingEquip.equipData.FinalOption.option.BulletSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.CritChance != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritChance, UpgradingEquip.equipData.FinalOption.option.CritChance);
        if(UpgradingEquip.equipData.FinalOption.option.CritDamage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritDamage, UpgradingEquip.equipData.FinalOption.option.CritDamage);
        if(UpgradingEquip.equipData.FinalOption.option.StunPercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.StunPercent, UpgradingEquip.equipData.FinalOption.option.StunPercent);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraEXP != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraEXP, UpgradingEquip.equipData.FinalOption.option.ExtraEXP);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraMoney != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraMoney, UpgradingEquip.equipData.FinalOption.option.ExtraMoney);

        //Stone UI
        stoneUIOrder();

        //Equip Grade
        EquipGradeFrame.color = UpgradingEquip.Background_BG.color;
        EquipGradeText.text = UpgradingEquip.equipData.gradeText;
        EquipNameText.text = UpgradingEquip.equipData.EquipName;
    }

    public void setStoneAmountGUI()
    {
        for(int i = 0; i < ListedStones.Count; i++) {
            ListedStones[i].setStoneAmountText();
        }
    }

    public void setUpgradeTabGUI()
    {
        getUpgradeProbability(UpgradingEquip.equipData.Level);

        //레벨
        UpgradeLevelText.text = UpgradingEquip.equipData.Level + "성 > " + (UpgradingEquip.equipData.Level + 1) + "성";

        //Slider
        SPBar.value = CurrentEXPAdded;
        SPBar.maxValue = UpgradingEquip.equipData.getUpgradeXP();
        SPBar_Text.text = SPBar.value + "/" + UpgradingEquip.equipData.getUpgradeXP() + " (" + (int)(SPBar.value / UpgradingEquip.equipData.getUpgradeXP() * 100) + "%)";

        //Percent
        if(SPBar.value > 0) {
            UpgradePercentageText.text = "성공 확률: " + (SuccessPercent * (SPBar.value / UpgradingEquip.equipData.getUpgradeXP())).ToString("F1") + "%\n실패 확률: " + (FailPercent + (SuccessPercent - (SuccessPercent * (SPBar.value / UpgradingEquip.equipData.getUpgradeXP())))).ToString("F1") + "%";
        } else {
            UpgradePercentageText.text = "성공 확률: 0%\n실패 확률: 0%";
        }

        //Upgrade Button
        UpgradingButton.interactable = CurrentEXPAdded > 0;

         //StatsPrefab Create and Setting
        if(UpgradingEquip.equipData.FinalOption.option.damage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.Damage, UpgradingEquip.equipData.FinalOption.option.damage);
        if(UpgradingEquip.equipData.FinalOption.option.damagePercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.DamagePercent, UpgradingEquip.equipData.FinalOption.option.damagePercent);
        if(UpgradingEquip.equipData.FinalOption.option.AttackSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.AttackSpeed, UpgradingEquip.equipData.FinalOption.option.AttackSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.BulletSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.BulletSpeed, UpgradingEquip.equipData.FinalOption.option.BulletSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.CritChance != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritChance, UpgradingEquip.equipData.FinalOption.option.CritChance);
        if(UpgradingEquip.equipData.FinalOption.option.CritDamage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritDamage, UpgradingEquip.equipData.FinalOption.option.CritDamage);
        if(UpgradingEquip.equipData.FinalOption.option.StunPercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.StunPercent, UpgradingEquip.equipData.FinalOption.option.StunPercent);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraEXP != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraEXP, UpgradingEquip.equipData.FinalOption.option.ExtraEXP);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraMoney != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraMoney, UpgradingEquip.equipData.FinalOption.option.ExtraMoney);
    }

    //CreateStatsPrefab
    public void CreateStatsPrefab(Upgrade_StatsPrefab.StatsType type, float baseStat)
    {
        for(int i = 0; i < ListOfUSP.Count; i++) {
            if(ListOfUSP[i]._type == type) {
                ListOfUSP[i].BaseStat = baseStat;
                setStatsPrefab(ListOfUSP[i], UpgradingEquip.equipData.Level);
                ListOfUSP[i].gameObject.SetActive(true);
                break;
            }
        }
    }

    public void setStatsPrefab(Upgrade_StatsPrefab _U, int level)
    {
        // 강화표는 getStatsPrefab 하나만 써요 (2026-11-25 장비 다시 맞추기: 예전엔 같은 표가 두 벌 있었어요)
        _U.StatsNumberRange.Clear();
        _U.StatsNumberRange.AddRange(getStatsPrefab(_U._type, UpgradingEquip.equipData, level));
    }

    // 강화 한 단계에 오르는 비율 (등급별 5칸). 원래 표를 EquipBalance 가 줄여요 (20강 중간 운 = equip_upgrade_max 배)
    public List<float> getStatsPrefab(Upgrade_StatsPrefab.StatsType type, Equips equip, int level)
    {
        // 강화 능력치 곡선 v2 (2026-12-02 사용자 "나": +10 ×1.25 · +15 ×2.2 · +20 ×4.0, EnhanceRules) — 골드 · 경험치는 아래 예전 방식
        // 장비 능력치 v4 (2026-12-04): 장비 힘 기준 — 5칸 모두 +15 면 전체 약 ×2.2 · +20 약 ×4 (EquipBalance.V4EnhStep)
        if(EnhanceRules.V2 && !EnhanceRules.IsUtil(type) && EquipBalance.V4 && EquipBalance.ComboOf(equip) != null) return EnhanceRules.ScaleToGain(RawStatsPrefab(type, equip, level), EquipBalance.V4EnhStep(equip, level));
        if(EnhanceRules.V2 && !EnhanceRules.IsUtil(type)) return EnhanceRules.ScaleToCurve(RawStatsPrefab(type, equip, level), level, EquipBalance.V3 && EquipBalance.IsSignature(type));   // v3 고유 능력치 = 부드러운 곡선
        float alpha = EquipBalance.UpgradeAlpha(type, equip.Grade, i => RawStatsPrefab(type, equip, i));
        return EquipBalance.Compress(RawStatsPrefab(type, equip, level), alpha);
    }

    // 원래 강화표 (게임 처음부터 있던 숫자)
    List<float> RawStatsPrefab(Upgrade_StatsPrefab.StatsType type, Equips equip, int level)
    {
        List<float> _U = new List<float>();
        if(type == Upgrade_StatsPrefab.StatsType.DamagePercent) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.15f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.16f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.17f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.18f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.19f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.13f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.135f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.14f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.15f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.1f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.115f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.095f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.1f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.085f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.095f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.Damage) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.15f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.20f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.225f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.25f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.14f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.16f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.18f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.20f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.22f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.13f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.14f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.15f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.16f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.17f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.13f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.14f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.15f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.16f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.115f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.13f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.115f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.AttackSpeed) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0525f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0325f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.035f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0375f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0275f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.01f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.015f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.BulletSpeed) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0525f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0325f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.035f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0375f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0275f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.01f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.015f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.CritChance) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0525f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0325f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.035f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0375f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0275f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.01f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.015f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.CritDamage) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.1125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.115f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.1175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.12f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.1025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.105f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.1075f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.11f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0925f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.095f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0975f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0825f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.085f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0875f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.075f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.075f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0775f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.StunPercent) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0525f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0325f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.035f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0375f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.025f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0275f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.03f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.01f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0125f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.015f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0175f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.02f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.ExtraEXP) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0925f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.095f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0975f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0825f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.085f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0875f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0725f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.075f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0775f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        } else if(type == Upgrade_StatsPrefab.StatsType.ExtraMoney) {
            switch(equip.Grade) {
                case Equips.MaterialClass.Normal:
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0925f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.095f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0975f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.10f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Rare:
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0825f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.085f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0875f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.09f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Epic:
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0725f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.075f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0775f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.08f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Unique:
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0625f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.065f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0675f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.07f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Legendary:
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.055f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0575f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.06f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
                case Equips.MaterialClass.Ancient:
                    _U.Add(0.04f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0425f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.045f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.0475f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    _U.Add(0.05f * (1 + (level >= 10 ? level % 10 * 0.2f : 0)));
                    break;
            }
        }
        return _U;
    }

    public void UpgradeTab()
    {
        if(CurrentEXPAdded > 0)
            WantToUpgradeTab.SetActive(true);
    }

    // 강화하는 장비 등급 (확인 창이 성운 광석 줄을 보여 줄 때)
    public Equips.MaterialClass UpgradingGrade => UpgradingEquip != null && UpgradingEquip.equipData != null ? UpgradingEquip.equipData.Grade : Equips.MaterialClass.Normal;

    public void UpgradeEquip()
    {
        // 전설 · 고대 장비는 강화할 때마다 성운 광석 1개 (소행성대에서만 얻어요, 2026-11-30 사용자 "전설 강화는 소행성대에서 주는 특별한 광석이 있어야지만")
        // 2026-12-01 사용자 "강화는 각 등급에 맞는 광석": 레어 ~ 고대 장비 = 같은 등급 성운 광석 1개
        if(AsteroidZone.NeedsSpecial(UpgradingGrade)) {
            var z = AsteroidZone.Instance;
            int g = (int)UpgradingGrade;
            if(z == null || !z.UseSpecial(g)) {
                if(AugmentManager.Instance != null && AugmentManager.Instance.UI != null)
                    // 2026-12-01 사용자 "광고 같은 데서 재료 부족하면 쓰는 UI 써 줘" → 광고 카드 A 모양 (AdCardUI.ShowNebulaLack: 성운 광석 그림 · 가진 / 필요 · 얻는 곳)
                    AugmentManager.Instance.UI.ShowNebulaLack(g);
                return;
            }
        }
        // 성공 확률 = 표의 확률 × 채운 경험치 비율 (2026-11-30 점검: 예전엔 채운 양과 상관없이 표의 확률로 굴려서 강화석 1개만 넣어도 최대 확률이었어요.
        //  화면에 보이는 확률 = SuccessPercent × 채운 비율 (위 UI) 과 같게 · 사용자 "고쳐 줘")
        float need = UpgradingEquip != null ? UpgradingEquip.equipData.getUpgradeXP() : 0f;
        float fill = need > 0f ? Mathf.Clamp01(CurrentEXPAdded / need) : 1f;
        EnhanceRules.LastGuarded = false;   // 이번 강화에서 보호권을 썼나 (UpgradeFailed → 결과 화면 강화 복구 연출)
        float random = Random.Range(0.0f, 100.0f);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        // [개발] Tuning dev_enh_force: 1 = 늘 실패 (보호권 · 강화 복구 연출 시험) · 2 = 늘 성공 (빨리 11성 넘게) · 0 = 보통 (2026-12-02)
        int devForce = Tuning.GetInt("dev_enh_force", 0);
        if(devForce == 1) random = 101f; else if(devForce == 2) random = -1f;
#endif
        UpgradeResultTab.SetActive(true);
        if(random <= SuccessPercent * fill) {
            UpgradeSuccessed();
        } else {
            UpgradeFailed();
        }

        CurrentEXPAdded = 0;
        for(int i = 0; i < ListedStones.Count; i++) {
            ListedStones[i].setStoneAmount();
            stoneUIOrder();
        }
    }

    public void UpgradeSuccessed()
    {
        UpgradeResultText.text = "강화 성공";
        UpgradeResultText.color = new Color(0.2049017f, 0.8f, 0.1019608f);
        for(int i = 0; i < UpgradedListOfUSP.Count; i++) {
            UpgradedListOfUSP[i].gameObject.SetActive(false);
        }

        for(int i = 0; i < ListOfUSP.Count; i++) {
            if(ListOfUSP[i].gameObject.activeSelf) {
                UpgradedListOfUSP[i].gameObject.SetActive(true);
                UpgradedListOfUSP[i].BaseStat = ListOfUSP[i].BaseStat;
                UpgradedListOfUSP[i].StatsNumberRange = ListOfUSP[i].StatsNumberRange;
            }
        }

        for(int i = 0; i < UpgradedListOfUSP.Count; i++) {
            if(UpgradedListOfUSP[i].gameObject.activeSelf) {
                EquipManager.Instance.SelectedEquip.equipData.LevelUpStats(UpgradedListOfUSP[i].StartSlotMachine());
            }
        }

        for(int i = 0; i < UpgradedListOfUSP.Count; i++) {
            if(UpgradedListOfUSP[i].gameObject.activeSelf)
                UpgradedListOfUSP[i].ChangeTextSuccess();
        }

        EquipManager.Instance.SelectedEquip.equipData.setExtraOptionStats();

        EquipManager.Instance.SelectedEquip.equipData.Level++;

        //Equip Image
        ResultPanel_Equip.SetEquipment(UpgradingEquip);
        ResultPanel_Equip.setGUI();   // 바로 칠해요 (예전엔 0.03초 반복이 나중에 칠해서 이전 장비가 잠깐 보였어요, 2026-12-03)
        ResultPanel_TextStar.text = (UpgradingEquip.equipData.Level-1) + "성 > " + UpgradingEquip.equipData.Level + "성";
        equipGUI.SetEquipment(UpgradingEquip);
        equipGUI.setGUI();   // 바로 칠해요 (예전엔 0.03초 반복이 나중에 칠해서 이전 장비가 잠깐 보였어요, 2026-12-03)

        UpgradingEquip.equipData.setFinalOptionStats();

        //Reset Prefab
        for(int i = 0; i < ListOfUSP.Count; i++) {
            ListOfUSP[i].gameObject.SetActive(false);
        }

        //StatsPrefab Create and Setting
        if(UpgradingEquip.equipData.FinalOption.option.damage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.Damage, UpgradingEquip.equipData.FinalOption.option.damage);
        if(UpgradingEquip.equipData.FinalOption.option.damagePercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.DamagePercent, UpgradingEquip.equipData.FinalOption.option.damagePercent);
        if(UpgradingEquip.equipData.FinalOption.option.AttackSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.AttackSpeed, UpgradingEquip.equipData.FinalOption.option.AttackSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.BulletSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.BulletSpeed, UpgradingEquip.equipData.FinalOption.option.BulletSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.CritChance != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritChance, UpgradingEquip.equipData.FinalOption.option.CritChance);
        if(UpgradingEquip.equipData.FinalOption.option.CritDamage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritDamage, UpgradingEquip.equipData.FinalOption.option.CritDamage);
        if(UpgradingEquip.equipData.FinalOption.option.StunPercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.StunPercent, UpgradingEquip.equipData.FinalOption.option.StunPercent);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraEXP != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraEXP, UpgradingEquip.equipData.FinalOption.option.ExtraEXP);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraMoney != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraMoney, UpgradingEquip.equipData.FinalOption.option.ExtraMoney);
    }

    public void UpgradeFailed()
    {
        UpgradeResultText.text = "강화 실패";
        UpgradeResultText.color = new Color(0.8584906f, 0.1579299f, 0.1936449f);

        for(int i = 0; i < UpgradedListOfUSP.Count; i++) {
            UpgradedListOfUSP[i].gameObject.SetActive(false);
        }

        for(int i = 0; i < ListOfUSP.Count; i++) {
            if(ListOfUSP[i].gameObject.activeSelf) {
                UpgradedListOfUSP[i].gameObject.SetActive(true);
                UpgradedListOfUSP[i].BaseStat = ListOfUSP[i].BaseStat;
                setStatsPrefab(UpgradedListOfUSP[i], EquipManager.Instance.SelectedEquip.equipData.Level - 1);
                UpgradedListOfUSP[i].noChangeText();
            }
        }

        // 10성 넘으면 1성 하락 — 강화 규칙 v2: 15성 안전 지점 · 강화 보호권을 켜 두었으면 1장 쓰고 그대로 (EnhanceRules, 2026-12-02)
        int failStar = EquipManager.Instance.SelectedEquip.equipData.Level;
        if(EnhanceRules.DropsOnFail(failStar) && !EnhanceRules.TryGuard(failStar)) {
            int index = 0;
            for(int i = 0; i < UpgradedListOfUSP.Count; i++) {
                if(UpgradedListOfUSP[i].gameObject.activeSelf) {
                    UpgradedListOfUSP[i].ChangeTextFailed(EquipManager.Instance.SelectedEquip.equipData.getUpgradeIndex()[index]);
                    index++;
                }
            }

            EquipManager.Instance.SelectedEquip.equipData.removeLevelUpStats();
            ResultPanel_TextStar.text = (EquipManager.Instance.SelectedEquip.equipData.Level + 1) + "성 > " + EquipManager.Instance.SelectedEquip.equipData.Level + "성";
        } else {
            ResultPanel_TextStar.text = EquipManager.Instance.SelectedEquip.equipData.Level + "성 > " + EquipManager.Instance.SelectedEquip.equipData.Level + "성";
        }

        //Equip Image
        ResultPanel_Equip.SetEquipment(EquipManager.Instance.SelectedEquip);
        ResultPanel_Equip.setGUI();   // 바로 칠해요 (예전엔 0.03초 반복이 나중에 칠해서 이전 장비가 잠깐 보였어요, 2026-12-03)

        //Reset        
        for(int i = 0; i < ListOfUSP.Count; i++) {
            ListOfUSP[i].gameObject.SetActive(false);
        }

        //StatsPrefab Create and Setting
        if(UpgradingEquip.equipData.FinalOption.option.damage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.Damage, UpgradingEquip.equipData.FinalOption.option.damage);
        if(UpgradingEquip.equipData.FinalOption.option.damagePercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.DamagePercent, UpgradingEquip.equipData.FinalOption.option.damagePercent);
        if(UpgradingEquip.equipData.FinalOption.option.AttackSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.AttackSpeed, UpgradingEquip.equipData.FinalOption.option.AttackSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.BulletSpeed != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.BulletSpeed, UpgradingEquip.equipData.FinalOption.option.BulletSpeed);
        if(UpgradingEquip.equipData.FinalOption.option.CritChance != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritChance, UpgradingEquip.equipData.FinalOption.option.CritChance);
        if(UpgradingEquip.equipData.FinalOption.option.CritDamage != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.CritDamage, UpgradingEquip.equipData.FinalOption.option.CritDamage);
        if(UpgradingEquip.equipData.FinalOption.option.StunPercent != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.StunPercent, UpgradingEquip.equipData.FinalOption.option.StunPercent);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraEXP != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraEXP, UpgradingEquip.equipData.FinalOption.option.ExtraEXP);
        if(UpgradingEquip.equipData.FinalOption.option.ExtraMoney != 0)
            CreateStatsPrefab(Upgrade_StatsPrefab.StatsType.ExtraMoney, UpgradingEquip.equipData.FinalOption.option.ExtraMoney);
    }

    public void getUpgradeProbability(int star)
    {
        switch(star) {
            case 0:
                SuccessPercent = 100;
                FailPercent = 0;
                break;
            case 1:
                SuccessPercent = 90;
                FailPercent = 10;
                break;
            case 2:
                SuccessPercent = 80;
                FailPercent = 20;
                break;
            case 3:
                SuccessPercent = 75;
                FailPercent = 25;
                break;
            case 4:
                SuccessPercent = 70;
                FailPercent = 30;
                break;
            case 5:
                SuccessPercent = 65;
                FailPercent = 35;
                break;
            case 6:
                SuccessPercent = 60;
                FailPercent = 40;
                break;
            case 7:
                SuccessPercent = 60;
                FailPercent = 40;
                break;
            case 8:
                SuccessPercent = 60;
                FailPercent = 40;
                break;
            case 9:
                SuccessPercent = 50;
                FailPercent = 50;
                break;
            case 10:
                SuccessPercent = 50;
                FailPercent = 50;
                break;
            case 11:
                SuccessPercent = 50;
                FailPercent = 50;
                break;
            case 12:
                SuccessPercent = 50;
                FailPercent = 50;
                break;
            case 13:
                SuccessPercent = 45;
                FailPercent = 55;
                break;
            case 14:
                SuccessPercent = 45;
                FailPercent = 55;
                break;
            case 15:
                SuccessPercent = 45;
                FailPercent = 55;
                break;
            case 16:
                SuccessPercent = 40;
                FailPercent = 60;
                break;
            case 17:
                SuccessPercent = 30;
                FailPercent = 70;
                break;
            case 18:
                SuccessPercent = 20;
                FailPercent = 80;
                break;
            case 19:
                SuccessPercent = 10;
                FailPercent = 90;
                break;
        }
        // 강화 규칙 v2 (2026-12-02 사용자 "+15 이상은 엄청 어렵게"): 13성부터 낮은 표 (EnhanceRules · Tuning enh_p_<성>) · enh_v2 0 = 위의 예전 표
        if(EnhanceRules.V2) {
            SuccessPercent = EnhanceRules.Success(star);
            FailPercent = 100f - SuccessPercent;
        }
    }

    public void ChangeObjectSize(UpgradeStone stone, Vector3 size)
    {
        for(int i = 0; i < ListedStones.Count; i++) {
            if(ListedStones[i] == stone) {
                ListedStones[i].gameObject.transform.localScale = size;
            }
        }
    }

    public void DeSelectAll()
    {
        for(int i = 0; i < ListedStones.Count; i++) {
            if(ListedStones[i] != null) ListedStones[i].resetStoneAmount();
        }
        CurrentEXPAdded = 0;
        if(UpgradingButton != null) UpgradingButton.interactable = false;   // 바로 회색 (다음 Update 를 기다리면 잠깐 금색으로 보였어요)
    }

    // 강화 안 하고 창을 닫으면 고른 강화석을 풀어요 (강화석은 [강화] 를 눌렀을 때만 빠져요 — UpgradeEquip 의 setStoneAmount) · 2026-12-02 버그
    private void OnDisable()
    {
        try { DeSelectAll(); } catch(System.Exception) { }   // 게임을 끌 때 칸이 먼저 지워져도 괜찮게
    }

    public void AutoSelect()
    {
        DeSelectAll();

        int TotalEXP = CurrentEXPAdded;

        for(int i = 0; i < ListedStones.Count; i++) {
            for(int j = 0; j < ListedStones[i].stoneData.StoneAmount; j++) {
                if(TotalEXP >= UpgradingEquip.equipData.getUpgradeXP())
                    break;
                TotalEXP += ListedStones[i].stoneData.EXPamount;
                ListedStones[i].SelectedAmount++;
            }
            if(TotalEXP >= UpgradingEquip.equipData.getUpgradeXP())
                break;
        }

        for(int i = 0; i < ListedStones.Count; i++) {
            ListedStones[i].setStoneAmountText();
        }
        CurrentEXPAdded = TotalEXP;
        if(UpgradingButton != null) UpgradingButton.interactable = CurrentEXPAdded > 0;   // 위 DeSelectAll 이 끈 버튼을 바로 다시 (한 프레임 회색 깜빡임 막기)
    }

    public void UpgradeStoneClicked(UpgradeStoneUI stone)
    {
        if(CurrentEXPAdded < UpgradingEquip.equipData.getUpgradeXP()) {
            stone.SelectedAmount++;
            CurrentEXPAdded += stone.stoneData.EXPamount;
            stone.setStoneAmountText();
        }
    }

    public void stoneUIOrder()
    {
        ListedStones.Sort((a, b) => {
            int stoneAmount = a.Empty_Tab.activeSelf.CompareTo(b.Empty_Tab.activeSelf);

            if(stoneAmount != 0) {
                return stoneAmount;
            }

            int stoneGrade = b.stoneData.stoneGrade.CompareTo(a.stoneData.stoneGrade);

            if(stoneGrade != 0) {
                return stoneGrade;
            }

            return 0;
        });

        for(int i = 0; i < ListedStones.Count; i++) {
            UpgradeStoneUI stoneUI = ListedStones[i];
            int childIndex = stoneUI.transform.GetSiblingIndex();
            if(childIndex != i) {
                stoneUI.transform.SetSiblingIndex(i);
            }
        }
    }

    private void Update()
    {
        setUpgradeTabGUI();
    }
}
