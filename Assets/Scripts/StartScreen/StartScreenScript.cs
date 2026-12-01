using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;


public class StartScreenScript : MonoBehaviour
{
    public static StartScreenScript Instance;

    public TutorialManager tutorialManager;

    public GameObject[] tabs;

    [Header("#------UIs")]
    public TextMeshProUGUI loadingProgress;
    public TextMeshProUGUI versionText;
    public GameObject LoadingUI;
    public Slider loadingBar;
    public GameObject LoadingCircle;
    public GameObject LoginTab;

    [Header("#----Terms Of Service")]
    public GameObject TermsTab;
    public Toggle Toggle1;
    public Toggle Toggle2;
    public GameObject TermsErrorTab;

    public bool isSignedIn;

    public void Awake()
    {
        Instance = this;

        if(!PlayerPrefs.HasKey("NewUser")) {
            PlayerPrefs.SetInt("NewUser", 1);
        }
    }

    public void OnEnable()
    {
        versionText.text = "Ver. " + Application.version;
        LoadingUI.SetActive(true);
        loadingBar.gameObject.SetActive(true);
        LoginTab.SetActive(false);
        LoadingArtUI.Show(this);   // 새 로딩 화면 L1 · D2 (2026-12-01, ld_new 0 이면 예전 화면)
        StartCoroutine(loadTabs());

        SoundManager.Instance.playMusic(SoundManager.MusicType.loadingScreen);
    }

    // 2026-12-01 사용자 "로딩이 너무 오래 걸려": 예전 = 창마다 0.2초 켰다 끄기 + 끝나고 무조건 3초 + 자동 로그인 대기 (최소 약 4.4초)
    //  지금 = 창마다 한 프레임(load_tab_wait 0) → 자동 로그인 · 저장 불러오기가 끝나면 바로 (최소 load_min_hold) → 100% 를 잠깐(load_end_hold)
    //  예전 3초는 로그인 뒤 클라우드 저장을 불러올 시간을 벌어 주던 것 → 이제 DataPersistenceManager.IsLoading 을 직접 기다려요 (최대 load_max_wait)
    IEnumerator loadTabs()
    {
        float tabWait = Tuning.Get("load_tab_wait", 0f);
        loadingBar.maxValue = tabs.Length;
        for(int i = 0; i < tabs.Length; i++) {
            loadingBar.value = i + 1;
            LoadingArtUI.Progress = 0.5f * (i + 1) / Mathf.Max(1, tabs.Length);
            if(tabs[i] == null) continue;   // 2026-12-01 Hierarchy 정리: 지운 칸은 건너뛰어요
            tabs[i].SetActive(true);
            if(tabWait > 0f) yield return new WaitForSecondsRealtime(tabWait); else yield return null;   // 한 프레임이면 Awake · OnEnable · Start 가 다 돌아요
            tabs[i].SetActive(false);

            loadingProgress.text = ((loadingBar.value / loadingBar.maxValue) * 100).ToString("F0") + "%";
        }
        loadingBar.value = loadingBar.maxValue;

        // 자동 로그인(세션/구글/애플) + 그 뒤 저장 불러오기가 끝날 때까지 (최대 load_max_wait 초)
        float waited = 0f, minHold = Tuning.Get("load_min_hold", 0.4f), maxWait = Tuning.Get("load_max_wait", 15f);
        while(waited < maxWait) {
            var dpm = DataPersistenceManager.instance;
            bool busy = AuthManager.AnyAutoLoginRunning || (isSignedIn && dpm != null && dpm.IsLoading);
            if(!busy && waited >= minHold) break;
            waited += Time.unscaledDeltaTime;
            LoadingArtUI.Progress = Mathf.Lerp(0.5f, 0.95f, 1f - Mathf.Exp(-waited / 1.5f));   // 기다리는 동안 천천히 95% 까지
            yield return null;
        }
        if(waited >= maxWait) Debug.LogWarning($"[로딩] 로그인 · 저장 불러오기를 {maxWait:0}초 기다렸어요 → 그대로 시작해요");
        LoadingArtUI.Progress = 1f;
        loadingProgress.text = "100%";
        yield return new WaitForSecondsRealtime(Tuning.Get("load_end_hold", 0.35f));   // 100% 를 잠깐 보여요
        LoadingUI.gameObject.SetActive(false);

        //StageManager
        StageManager.instance.checkAllPlanetState();

        checkIfSignedIn();
    }

    void Update()
    {
        if(LoadingUI.gameObject.activeSelf) {
            LoadingCircle.transform.Rotate(new Vector3(0, 0, 2f));
        }
    }

    public void checkIfSignedIn()
    {
        if(isSignedIn) {
            LoginTab.SetActive(false);
            gameObject.SetActive(false);

            if(UserNameManager.NeedsName()) {
                UserNameManager.Instance.openUserNameTab();
                return;
            }

            if(PlayerPrefs.GetInt("NewUser") == 0) {
                NotificationManager.instance.InvokeRepeating("checkObjSetwtf", 0, 1f);
                InfiniteStage.Instance.SetStageBeforeEntering();
            } else {
                InfiniteStage.Instance.SetStageBeforeEntering();
                InfiniteStage.Instance.PauseInfiniteStage();
                tutorialManager.Tutorial1.SetActive(true);
            }

            LeaderBoardManager.Instance.setLeaderBoard();

        } else {
            TermsTab.SetActive(true);
        }
    }

    public void agreeAll()
    {
        Toggle1.isOn = true;
        Toggle2.isOn = true;
    }

    public void checkTermsAgreed()
    {
        if(Toggle1.isOn && Toggle2.isOn) {
            PlayerPrefs.SetInt("NewUser", 1);
            PlayerPrefs.SetInt("username", 0);
            LoginTab.SetActive(true);
        } else {
            TermsErrorTab.SetActive(true);
        }
    }
}
