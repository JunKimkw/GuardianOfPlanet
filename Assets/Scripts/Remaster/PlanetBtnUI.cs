using UnityEngine;
using UnityEngine.UI;

// 행성 스테이지 아래 일시 정지 · 속도 = 네모 버튼 B (2026-12-04 사용자 "B로 해줘" · 미리보기 previews/new/planet_btns_abc.png · tools/ui_preview/planet_btn_preview.js)
//  예전 씬 버튼 AdventureUIs/Button_Pause · GameSpeed (흰 테 회색) 은 투명하게 숨기고, 같은 자리에 우리 그림을 그려요 (원래 버튼 onClick 을 불러요)
//  미리보기 값 (px, 360 × 780 · 아래 = 안전 영역 위)
//   | 일시 정지 | (14, 722) 44 × 44 · pb_sq_gray (여백 4) · 아이콘 PictoIcon_Pause_1 22 가운데 |
//   | 속도 | (302, 722) 44 × 44 · pb_sq_gray / blue (x2) / purple (x2.5) · 글 14 흰 외곽선 2 가운데 |
//   | 고르는 판 | (190, 572) 162 × 140 = 원정과 같은 판 (SpeedPickUI · 오른쪽 아래 버튼 위 10) |
//  planet_btn_b 0 = 예전 버튼으로
public partial class RemasterUI
{
    RectTransform pbLayer, pbBase, pbFrame;
    Button pbPauseOrig, pbSpeedOrig;
    CanvasGroup pbPauseCg, pbSpeedCg;
    RectTransform pbPause, pbSpeed;
    Image pbSpeedImg;
    TMPro.TextMeshProUGUI pbSpeedTx;
    Transform pbAdv;
    bool pbLooked;

    void UpdatePlanetBtns()
    {
        if(!pbLooked) {
            pbLooked = true;
            var adv = GameObject.Find("Canvas/AdventureUIs");
            if(adv == null) {   // 꺼져 있으면 Find 가 못 찾아요
                var canvas = GameObject.Find("Canvas");
                adv = canvas != null && canvas.transform.Find("AdventureUIs") != null ? canvas.transform.Find("AdventureUIs").gameObject : null;
            }
            if(adv != null) {
                pbAdv = adv.transform;
                var p = pbAdv.Find("Button_Pause"); var g = pbAdv.Find("GameSpeed");
                pbPauseOrig = p != null ? p.GetComponent<Button>() : null;
                pbSpeedOrig = g != null ? g.GetComponent<Button>() : null;
                if(pbPauseOrig != null) pbPauseCg = Cg(pbPauseOrig.gameObject);
                if(pbSpeedOrig != null) pbSpeedCg = Cg(pbSpeedOrig.gameObject);
            }
        }
        if(pbAdv == null) return;
        bool on = Tuning.Get("planet_btn_b", 1f) > 0f;
        if(!on) {
            if(pbLayer != null) { if(spdPlanet) SpdClose(); Destroy(pbLayer.gameObject); pbLayer = null; }
            SetCg(pbPauseCg, true); SetCg(pbSpeedCg, true);
            return;
        }
        if(pbLayer == null) PbBuild();
        if(!pbAdv.gameObject.activeInHierarchy) { if(spdPlanet) SpdClose(); return; }
        SetCg(pbPauseCg, false); SetCg(pbSpeedCg, false);
        // 원래 버튼이 보일 때만 (다른 코드가 끄고 켜도 따라가요)
        bool showP = pbPauseOrig != null && pbPauseOrig.gameObject.activeSelf, showS = pbSpeedOrig != null && pbSpeedOrig.gameObject.activeSelf;
        if(pbPause.gameObject.activeSelf != showP) pbPause.gameObject.SetActive(showP);
        if(pbSpeed.gameObject.activeSelf != showS) pbSpeed.gameObject.SetActive(showS);
        if(!showS && spdPlanet) SpdClose();
        // 안전 영역 위
        GenSafe(pbFrame.rect.height, out _, out float safeB);
        if(Mathf.Abs(pbBase.anchoredPosition.y - safeB) > 0.5f) pbBase.anchoredPosition = new Vector2(0f, safeB);
        // 속도 색 · 글 (원정 알약과 같게)
        float d = GameManager.DisplaySpeed;
        var sp = MapSprite(Mathf.Abs(d - GameManager.FastSpeed) < 0.01f ? "pb_sq_purple" : Mathf.Abs(d - 2f) < 0.01f ? "pb_sq_blue" : "pb_sq_gray");
        if(pbSpeedImg.sprite != sp) pbSpeedImg.sprite = sp;
        string st = "x" + d.ToString("0.#");
        if(pbSpeedTx.text != st) pbSpeedTx.text = st;
        // 열린 판은 0.5초마다 남은 시간 다시
        if(spdLayer != null && spdPlanet && Time.unscaledTime >= spdNext) { spdNext = Time.unscaledTime + 0.5f; SpdBuild(); }
    }

    void PbBuild()
    {
        MapFont();
        pbLayer = Stretch("PlanetBtnsB", pbAdv);
        pbLayer.SetAsLastSibling();
        var fit = pbLayer.gameObject.AddComponent<RemasterWidthFit>();
        pbFrame = Rect("Frame", pbLayer, new Vector2(1080, 2340), Vector2.zero);
        fit.target = pbFrame; fit.Apply();
        pbBase = Rect("Base", pbFrame, new Vector2(360 * K, 780 * K), Vector2.zero);
        pbBase.anchorMin = pbBase.anchorMax = new Vector2(0.5f, 0f); pbBase.pivot = new Vector2(0.5f, 0f);
        // 일시 정지
        pbPause = PxBox("Pause", pbBase, 0f, 0f, 360f, 780f);
        Plate(pbPause, "pb_sq_gray", 14f, 722f, 44f, 44f, 4f);
        var ic = PxAt("Icon", pbPause, 36f, 744f, 22f, 22f).gameObject.AddComponent<Image>();
        ic.sprite = SkinRaw("PictoIcon_Pause_1"); ic.preserveAspect = true; ic.raycastTarget = false;
        MdHit(pbPause, 14f, 722f, 44f, 44f, () => { if(spdPlanet) SpdClose(); if(pbPauseOrig != null) pbPauseOrig.onClick.Invoke(); });
        // 속도 (누르면 원정과 같은 고르는 판 · 버튼 위 오른쪽)
        pbSpeed = PxBox("Speed", pbBase, 0f, 0f, 360f, 780f);
        pbSpeedImg = Plate(pbSpeed, "pb_sq_gray", 302f, 722f, 44f, 44f, 4f);
        pbSpeedTx = PxTextG(pbSpeed, "x1.5", 324f, 744f, 14f, Color.white, 2f);
        MdHit(pbSpeed, 302f, 722f, 44f, 44f, () => { if(spdLayer != null && spdPlanet) SpdClose(); else SpdOpenAt(pbBase, 190f, 572f, true); });
    }
}
