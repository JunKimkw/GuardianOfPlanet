using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using System;

public class TimeAttackShopData : ShopData
{
    [Header("Time Text")]
    public TextMeshProUGUI TimeText;

    public int StartTime;
    public string startTimeSpan;

    public bool isActivate;
    string cachedStartSrc; DateTime cachedStart;

    private void OnEnable()
    {
        gameObject.SetActive(isActivate);        
    }

    void Update()
    {
        if(isActivate) {
            // 2026-11-28: 매 프레임 DateTime.Parse(기기 언어 형식) → 못 읽으면 매 프레임 오류. 한 번 읽어 두고, 못 읽으면 지금부터 다시 세요
            if(cachedStartSrc != startTimeSpan) {
                if(!SaveTime.TryParse(startTimeSpan, DateTimeKind.Local, out cachedStart)) { cachedStart = DateTime.Now; startTimeSpan = SaveTime.Format(cachedStart); }
                cachedStartSrc = startTimeSpan;
            }
            DateTime startDateTime = cachedStart.Kind == DateTimeKind.Utc ? cachedStart.ToLocalTime() : cachedStart;

            TimeSpan elapsedTime = DateTime.Now - startDateTime;
            int elapsedTimeInSeconds = (int)elapsedTime.TotalSeconds;

            int remainingTimeInSeconds = StartTime - elapsedTimeInSeconds;

            TimeSpan remainingTime = TimeSpan.FromSeconds(remainingTimeInSeconds);

            if(remainingTimeInSeconds > 0) {
                if(!isBought) {
                    TimeText.text = string.Format("{0:#0}D {1:00}H", remainingTime.Days, remainingTime.Hours);
                } else {
                    isActivate = false;
                    isBought = true;
                    setGUI();

                    if(ShopManager.Instance.package_Datas.Contains(this)) {
                        DataPersistenceManager.instance.SaveGame();
                        Destroy(gameObject);
                        ShopManager.Instance.package_Datas.Remove(this);
                    }
                }
            } else {
                isActivate = false;
                isBought = true;
                setGUI();

                if(ShopManager.Instance.package_Datas.Contains(this)) {
                    DataPersistenceManager.instance.SaveGame();
                    Destroy(gameObject);
                    ShopManager.Instance.package_Datas.Remove(this);
                }
            }
        }

    }

    public void startEvent()
    {
        gameObject.SetActive(true);
        startTimeSpan = SaveTime.Format(DateTime.Now);
        isActivate = true;
    }
}
