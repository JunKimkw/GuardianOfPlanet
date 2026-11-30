using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class AttendanceCheck : MonoBehaviour, IDataPersistence
{
    public static AttendanceCheck Instance;

    public List<AttendanceData> AttendanceDatas;
    public Sprite[] RewardSprites;
    public Vector2[] rewardSize;

    //Check Time
    private const string LastRewardTimeKey = "LastRewardTime";

    int RewardedIndex;
    // 리마스터 출석 창(AttendGachaUI.cs)이 읽어요: 받은 날 수 · 오늘 받을 수 있나
    public int RewardedCount => RewardedIndex;
    public bool CanClaimToday => DateTime.Now.Date > GetLastRewardTime().Date && RewardedIndex < AttendanceDatas.Count;

    public GameObject priceTab;
    public Image RewardTab_Image;
    public TextMeshProUGUI RewardTab_Text;

    public GameObject AttendanceCheckAlert;

    private void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        for(int i = 0; i < AttendanceDatas.Count; i++) {
            SetDataInfo(AttendanceDatas[i]);
        }
    }

    private void Update()
    {
        DateTime lastRewardTime = GetLastRewardTime();
        DateTime currentTime = DateTime.Now;

        // 달이 바뀌면 받은 날 수를 0 으로 (2026-11-30 빨간 점 점검: 예전엔 1일에 '오늘 받음'으로 저장해서 1일 보상 · 알림이 사라졌어요)
        //  → 마지막으로 본 달을 따로 기억해요. 받은 시간은 건드리지 않아요. 처음(기록 없음)엔 지금 달만 적고 되돌리지 않아요
        //  세이브를 불러온 뒤에만 (먼저 하면 불러온 값이 0 을 덮어써요)
        int month = currentTime.Year * 12 + currentTime.Month;
        int seen = PlayerPrefs.GetInt(AttendMonthKey, -1);
        if(!attendLoaded) { }
        else if(seen < 0) {
            // 기록이 없을 때: 마지막으로 받은 달이 지난달 이전이면 이번 달 처음이에요
            if(lastRewardTime.Ticks > 0 && lastRewardTime.Year * 12 + lastRewardTime.Month != month) RewardedIndex = 0;
            PlayerPrefs.SetInt(AttendMonthKey, month);
        }
        else if(seen != month) {
            RewardedIndex = 0;
            PlayerPrefs.SetInt(AttendMonthKey, month);
        }

        // Check if a day has passed since the last reward (30 칸을 다 받았으면 알림 없음)
        AttendanceCheckAlert.SetActive(CanClaimToday);
    }
    const string AttendMonthKey = "AttendMonth";
    bool attendLoaded;


    public void SetDataInfo(AttendanceData data)
    {
        if(data._RewardType == AttendanceData.AttedanceData.Parts) {
            data.SetDataInfo(RewardSprites[0], data.RewardAmount.ToString(), rewardSize[0]);
        } else if(data._RewardType == AttendanceData.AttedanceData.Diamond) {
            data.SetDataInfo(RewardSprites[1], data.RewardAmount.ToString(), rewardSize[1]);
        } else if(data._RewardType == AttendanceData.AttedanceData.NormalGacha) {
            data.SetDataInfo(RewardSprites[2], "x" + data.RewardAmount, rewardSize[2]);
        } else if(data._RewardType == AttendanceData.AttedanceData.SpecialGacha) {
            data.SetDataInfo(RewardSprites[3], "x" + data.RewardAmount, rewardSize[3]);
        } else if(data._RewardType == AttendanceData.AttedanceData.StoneGacha) {
            data.SetDataInfo(RewardSprites[4], "x" + data.RewardAmount, rewardSize[4]);
        } else if(data._RewardType == AttendanceData.AttedanceData.AutoFarm) {
            data.SetDataInfo(RewardSprites[5], data.RewardAmount + "m", rewardSize[5]);
        }
    }


    public void CheckForDailyReward()
    {
        DateTime lastRewardTime = GetLastRewardTime();
        DateTime currentTime = DateTime.Now;

        if(currentTime.Date > lastRewardTime.Date) {
            GiveReward();
        }
    }

    public void setRewardUI()
    {
        for(int i = 0; i < RewardedIndex; i++) {
            AttendanceDatas[i].setDimUI();
        }
    }

    private void GiveReward()
    {
        if(RewardedIndex >= AttendanceDatas.Count) return;   // 30 칸을 다 받았어요 (31 일)
        priceTab.gameObject.SetActive(true);
        RewardTab_Image.sprite = AttendanceDatas[RewardedIndex].Reward_Image.sprite;
        RewardTab_Image.rectTransform.sizeDelta = new Vector2(AttendanceDatas[RewardedIndex].Reward_Image.rectTransform.sizeDelta.x - 20, AttendanceDatas[RewardedIndex].Reward_Image.rectTransform.sizeDelta.y - 20);
        RewardTab_Text.text = AttendanceDatas[RewardedIndex].Reward_Text.text;

        setRewardUI();
    }

    public void playerReward()
    {
        priceTab.SetActive(false);
        if(RewardedIndex >= AttendanceDatas.Count) return;
        GetReward(AttendanceDatas[RewardedIndex],1);
        RewardedIndex++;
        SetLastRewardTime(DateTime.Now);
        setRewardUI();
    }

    public void playerRewardAds()
    {
        priceTab.SetActive(false);
        if(RewardedIndex >= AttendanceDatas.Count) return;
        GetReward(AttendanceDatas[RewardedIndex],2);
        RewardedIndex++;
        SetLastRewardTime(DateTime.Now);
        setRewardUI();
    }

    private DateTime GetLastRewardTime()
    {
        // Get the last reward time from PlayerPrefs
        int highBits = PlayerPrefs.GetInt(LastRewardTimeKey + "_High", 0);
        int lowBits = PlayerPrefs.GetInt(LastRewardTimeKey + "_Low", 0);

        long ticks = ((long)highBits << 32) | (uint)lowBits;
        return new DateTime(ticks);
    }

    private void SetLastRewardTime(DateTime time)
    {
        // Split the ticks into two int values for PlayerPrefs
        int highBits = (int)(time.Ticks >> 32);
        int lowBits = (int)time.Ticks;

        // Save the current time in PlayerPrefs
        PlayerPrefs.SetInt(LastRewardTimeKey + "_High", highBits);
        PlayerPrefs.SetInt(LastRewardTimeKey + "_Low", lowBits);
        PlayerPrefs.Save();
    }

    
    public void GetReward(AttendanceData data, int scale)
    {
        if(data._RewardType == AttendanceData.AttedanceData.Parts) {
            GameManager.SetParts(data.RewardAmount * scale);
        } else if(data._RewardType == AttendanceData.AttedanceData.Diamond) {
            GameManager.SetDiamond((int)data.RewardAmount * scale);
        } else if(data._RewardType == AttendanceData.AttedanceData.AutoFarm) {
            Player.instance.AutoShootTime += (int)data.RewardAmount * 600 * scale * PlanetBuffManager.SpeedTimeMul;   // 2배 가속 시간 (2026-11-30 자동 사냥 → 가속) · 버프 트리 '가속 시간'
        } else if(data._RewardType == AttendanceData.AttedanceData.NormalGacha) {
            GachaManager.Instance.NormalGachaTicket += (int)data.RewardAmount * scale;
        } else if(data._RewardType == AttendanceData.AttedanceData.SpecialGacha) {
            GachaManager.Instance.SpecialGachaTicket += (int)data.RewardAmount * scale;
        } else if(data._RewardType == AttendanceData.AttedanceData.StoneGacha) {
            GachaManager.Instance.StoneGachaTicket += (int)data.RewardAmount * scale;
        }
    }  

    public void LoadData(GameData data)
    {
        RewardedIndex = data.RewardIndex;
        attendLoaded = true;
        setRewardUI();
    }

    public void SaveData(GameData data)
    {
        data.RewardIndex = RewardedIndex;
    }
}
