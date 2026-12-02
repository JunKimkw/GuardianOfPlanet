using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AchievementData : MonoBehaviour
{
    [SerializeField] public string id;

    [ContextMenu("Generate guid for id")]
    private void GenerateGuid()
    {
        id = System.Guid.NewGuid().ToString();
    }

    [Header("#----------Basic Settings----------#")]
    [Space(5)]
    public string QuestName;
    public List<int> QuestConditionAmount;
    public int QuestNumber;

    public enum TypeofQuest { Daily, Weekly, Quest };

    [Header("#----------Information----------#")]
    [Space(5)]
    public TypeofQuest _type;
    public int QuestAmount;
    public int CurrentQuest;
    public enum rewardType { Diamond, Money, AutoFarm, NormalTicket, SpecialTicket, StoneTicket, UnminedOre, Parts };
    public rewardType reType;
    public List<long> RewardAmount;

    [Header("#----------UIs----------#")]
    [Space(5)]
    public Button AchieveButton;
    public TextMeshProUGUI QuestText;
    public TextMeshProUGUI rewardText;
    public Image rewardImage;
    public GameObject CompletedTab;
    public Slider slider;
    public TextMeshProUGUI SliderText;

    public bool isCompleted;
    public bool hasEarnedPrize;

    private bool isClaiming = false;

    // 모두 받기 중 (QuestSheetUI.QsClaimAll): 받을 때마다 저장(클라우드까지)하고 소리 내지 않고, 끝에 한 번만 (2026-12-02 사용자 "렉이 걸리고 모두 받기가 바로 안 받아져")
    public static bool BatchClaim;

    // 보상 칸 안전하게 읽기 (2026-12-02: '고서 @개 획득하기'가 단계 6 · 보상 칸 5 라서 6번째 단계에서 'Reward index error: 5' 가 계속 났어요)
    //  칸이 모자라면 마지막 칸 값을 써요 (한 번만 경고)
    static readonly HashSet<string> warnedShort = new HashSet<string>();
    public long RewardAt(int i)
    {
        if(RewardAmount == null || RewardAmount.Count == 0) return 0;
        if(i >= RewardAmount.Count && warnedShort.Add(id ?? QuestName)) Debug.LogWarning($"[퀘스트] '{QuestName}' 보상 칸이 {RewardAmount.Count}개뿐인데 {i + 1}번째 단계 → 마지막 칸 값으로 줘요 (씬에서 보상 칸을 채우면 고쳐져요)");
        return RewardAmount[Mathf.Clamp(i, 0, RewardAmount.Count - 1)];
    }
    public long CurrentReward => RewardAt(CurrentQuest);

    public async void Achieved()
    {
        if(isClaiming) return;
        if(hasEarnedPrize) return;
        if(!isCompleted) return;

        isClaiming = true;
        AchieveButton.interactable = false;

        try {
            if(!BatchClaim) SoundManager.Instance.Invoke("playAchieveSFX", SoundManager.Instance.click.length);

            if(CurrentQuest < 0 || RewardAmount == null || RewardAmount.Count == 0) {
                Debug.LogError($"Reward index error: {CurrentQuest}");
                return;
            }

            long rewardValue = CurrentReward;

            // 보상 팝업은 보여주되, 상태 확정은 지금 해버림
            AchievementManager.instance.openRewardTab(this);

            // 보상 지급 (C 키 시험으로 다 한 퀘스트는 안 줘요 — AchievementManager.DevDone)
            if(!AchievementManager.DevDone.ContainsKey(this)) AchievementManager.RewardPlayer(reType, rewardValue);

            // 업적 상태 갱신
            if(_type == TypeofQuest.Daily)
                AchievementManager.instance.DailyQuestClearWeekly++;

            if(CurrentQuest == QuestAmount - 1) {
                hasEarnedPrize = true;
                CompletedTab.SetActive(true);
            } else {
                CurrentQuest++;
                AchievementManager.instance.ChangeRewardUI(this);
            }

            isCompleted = false;

            AchievementManager.instance.SetQuestText();
            AchievementManager.instance.setSliderValue();
            changeQuestGUI();

            if(!BatchClaim) await DataPersistenceManager.instance.SaveGame();   // 모두 받기는 끝에 한 번 저장 (QsClaimAll)
        } finally {
            isClaiming = false;
        }
    }

    public async void rewardPlayer()
    {
        await RewardPlayerInternal();
    }

    private async Task RewardPlayerInternal()
    {
        if(isClaiming) return;
        if(hasEarnedPrize) return;

        if(CurrentQuest < 0 || RewardAmount == null || RewardAmount.Count == 0) {
            Debug.LogError($"[Achievement] RewardAmount index error. CurrentQuest={CurrentQuest}, Count={RewardAmount?.Count}");
            return;
        }

        isClaiming = true;
        AchieveButton.interactable = false;

        // 업적 상태를 먼저 확정
        if(_type == TypeofQuest.Daily)
            AchievementManager.instance.DailyQuestClearWeekly++;

        if(CurrentQuest >= QuestAmount - 1) {
            hasEarnedPrize = true;
            CompletedTab.SetActive(true);
            isCompleted = false;
        } else {
            CurrentQuest++;
            hasEarnedPrize = false;
            CompletedTab.SetActive(false);
            isCompleted = false;
        }

        AchievementManager.instance.SetQuestText();
        AchievementManager.instance.setSliderValue();
        AchievementManager.instance.ChangeRewardUI(this);
        changeQuestGUI();

        // 그 다음 보상 지급
        AchievementManager.RewardPlayer(reType, RewardAt(CurrentQuest - (hasEarnedPrize ? 0 : 1)));

        // 즉시 저장
        bool saveSuccess = false;
        if(DataPersistenceManager.instance != null) {
            saveSuccess = await DataPersistenceManager.instance.SaveGame();
        }

        if(!saveSuccess) {
            Debug.LogWarning("[Achievement] Save failed after reward claim. There is a risk of duplicate claim after restart.");
        }

        isClaiming = false;
    }

    public void changeQuestGUI()
    {
        if(!hasEarnedPrize) {
            isCompleted = slider.value >= slider.maxValue;
            CompletedTab.SetActive(false);
        } else {
            isCompleted = false;
            CompletedTab.SetActive(true);
        }

        AchieveButton.interactable = isCompleted && !hasEarnedPrize && !isClaiming;
    }
}