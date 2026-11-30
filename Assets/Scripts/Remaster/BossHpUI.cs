using UnityEngine;
using UnityEngine.UI;
using TMPro;

// 보스 체력 L (2026-11-30 사용자 "보스 체력 ui 도 다시 하고 싶어" → … → "L 좋다")
//  미리보기: tools/ui_preview/boss_hp4_preview.js 의 L · 한 장 = previews/used/boss_hp_L_single.png · 그림 = render_sprites.js 의 bh_*
//  예전: 보스도 일반 적과 같은 작은 막대(HealthbarBehaviour)가 맞을 때 몸 위에 떴어요 → 보스는 그 막대를 숨기고 위쪽에 이 막대
//
//  미리보기 값 (px, 360 × 780 · 위쪽 묶음(mtTop)과 같은 기준 = 안전 영역 아래 맨 위가 0)
//   | 물건 | 자리 · 크기 | 그림 · 색 |
//   | 막대 판 | (36, 68) 300 × 20 · 그림자 여백 2 | bh_bar_bg (남색 #0b1030 · 안 #2a1830) |
//   | 흰 잔상 | (38, 70) 296 × 16 | bh_fill_white · 투명도 0.85 (방금 깎인 체력, 0.35초 뒤 줄어요) |
//   | 채움 | (38, 70) 296 × 16 | bh_fill_red (#ffa08a → #ff4a4a → #c8203a) · 보호막 중 bh_fill_cyan |
//   | 메달 | (20, 62) 32 × 32 · 여백 2 | bh_medal_red (해골) · 보호막 중 bh_medal_cyan (방패) |
//   | 이름 | 왼쪽 54 · 가운데 줄 78 | 11.5 흰 · 외곽선 1.6 |
//   | % | 오른쪽 326 · 가운데 줄 78 | 10.5 흰 · 외곽선 1.4 (남은 체력 올림) |
//  보호막 = 관문 보스 기술 (GateBossAbilities, 받는 피해 × 0.2 · 3초) → DamageTakenMul < 1 인 동안. 그래서 "보호막!" 토스트는 이 막대가 켜져 있으면 안 띄워요
//  Tuning boss_hp_bar 0 = 예전 작은 막대
public partial class RemasterUI
{
    RectTransform bhLayer;
    Image bhFill, bhLag, bhMedal;
    TextMeshProUGUI bhName, bhPct;
    Enemy bhBoss;
    float bhLagFrac = 1f, bhHold, bhFind;
    bool bhShield;
    int bhPctShown = -1;

    public static bool BossHpBarOn => Tuning.Get("boss_hp_bar", 1f) > 0f;

    // 보스 이름 (행성 번호 → 중간 보스 · 관문 보스). 그림이 바뀌면 같이 고쳐요. 없는 행성은 '중간 보스' · '관문 보스'
    static readonly string[,] BhNames = {
        { "베헤모스 우두머리", "대지의 거인" },   // 0 가이아
        { "은빛 사슴왕", "달 나방 여왕" },         // 1 아르테미스
    };
    static string BhName(Enemy e)
    {
        // 프리팹 'Boss - N': 행성 = (N-1)/2 · 관문 = N 이 짝수 (테스트실 · 연습장에선 관문 기술을 꺼서 GateBossAbilities 로는 못 가려요)
        int bn = PixelMob.BossNumber(e.gameObject.name);
        int g = bn > 0 && bn % 2 == 0 ? 1 : 0;
        int p = bn > 0 ? ((bn - 1) / 2) % ExpeditionZones.ArtZoneCount : PgPlanet();
        if(p >= 0 && p < BhNames.GetLength(0)) return BhNames[p, g];
        return g == 1 ? "관문 보스" : "중간 보스";
    }

    static bool BhAlive(Enemy e) => e != null && e.gameObject.activeInHierarchy && e._state != Enemy.EnemyState.dead && e.CurrentHealth > 0;

    void UpdateBossHp()
    {
        bool on = BossHpBarOn && mtTop != null && mdFrame != null && mtTop.gameObject.activeInHierarchy;
        if(on && (!BhAlive(bhBoss) || Time.unscaledTime >= bhFind)) {
            bhFind = Time.unscaledTime + 0.25f;
            if(!BhAlive(bhBoss)) bhBoss = null;
            if(bhBoss == null) {
                foreach(var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None))
                    if(e.IsBoss && BhAlive(e) && (bhBoss == null || e.EnemyHealth > bhBoss.EnemyHealth)) bhBoss = e;
                if(bhBoss != null) { bhLagFrac = BhFrac(bhBoss); bhHold = 0f; if(bhName != null) bhName.text = BhName(bhBoss); }
            }
        }
        bool show = on && bhBoss != null;
        if(!show) { if(bhLayer != null && bhLayer.gameObject.activeSelf) bhLayer.gameObject.SetActive(false); return; }
        if(bhLayer == null) BhBuild();
        if(!bhLayer.gameObject.activeSelf) { bhLayer.gameObject.SetActive(true); bhName.text = BhName(bhBoss); }
        // 위쪽 묶음과 같은 자리 (안전 영역)
        if(bhLayer.anchoredPosition != mtTop.anchoredPosition) bhLayer.anchoredPosition = mtTop.anchoredPosition;
        // 보스 몸 위 작은 막대는 Enemy.TakeDamage 쪽에서 아예 안 켜요 (켰다 끄면 큰 캔버스를 다시 그려 FPS 가 떨어졌어요)
        if(bhBoss.Healthbar != null && bhBoss.Healthbar.slider != null && bhBoss.Healthbar.slider.gameObject.activeSelf) bhBoss.Healthbar.slider.gameObject.SetActive(false);   // 이미 켜져 있던 것만 한 번

        float f = BhFrac(bhBoss);
        bhFill.fillAmount = f;
        if(f > bhLagFrac) bhLagFrac = f;
        else if(f < bhLagFrac) {
            bhHold += Time.unscaledDeltaTime;
            if(bhHold > Tuning.Get("boss_hp_lag_wait", 0.35f)) bhLagFrac = Mathf.MoveTowards(bhLagFrac, f, Tuning.Get("boss_hp_lag_speed", 0.8f) * Time.unscaledDeltaTime);
        }
        if(f >= bhLagFrac - 0.0005f) bhHold = 0f;
        bhLag.fillAmount = bhLagFrac;
        int pc = Mathf.CeilToInt(f * 100f);
        if(pc != bhPctShown) { bhPctShown = pc; bhPct.text = pc + "%"; }
        bool shield = bhBoss.DamageTakenMul < 1f;
        if(shield != bhShield) {
            bhShield = shield;
            bhFill.sprite = MapSprite(shield ? "bh_fill_cyan" : "bh_fill_red");
            bhMedal.sprite = MapSprite(shield ? "bh_medal_cyan" : "bh_medal_red");
        }
    }
    static float BhFrac(Enemy e) => e != null && e.EnemyHealth > 0 ? Mathf.Clamp01((float)(e.CurrentHealth / e.EnemyHealth)) : 0f;

    void BhBuild()
    {
        bhLayer = Rect("BossHp", mdFrame, new Vector2(1080, 110 * K), Vector2.zero);
        bhLayer.anchorMin = bhLayer.anchorMax = new Vector2(0.5f, 1f); bhLayer.pivot = new Vector2(0.5f, 1f);
        if(mdDim != null) bhLayer.SetSiblingIndex(mdDim.GetSiblingIndex());   // 서랍 어두운 막 아래
        var s = bhLayer;
        Plate(s, "bh_bar_bg", 36f, 68f, 300f, 20f, 2f);
        bhLag = BhFillImage(s, "bh_fill_white"); bhLag.color = new Color(1f, 1f, 1f, 0.85f);
        bhFill = BhFillImage(s, "bh_fill_red");
        bhMedal = Plate(s, "bh_medal_red", 20f, 62f, 32f, 32f, 2f);
        bhName = PxTextG(s, "", 54f, 78f, 11.5f, Color.white, 1.6f, TextAlignmentOptions.Left, 230f);
        bhPct = PxTextG(s, "", 326f, 78f, 10.5f, Color.white, 1.4f, TextAlignmentOptions.Right, 50f);
        bhShield = false; bhPctShown = -1;
        // (FullText 는 부르지 않아요 — PxTextG 테두리가 지워져요)
    }
    Image BhFillImage(Transform s, string sprite)
    {
        var img = PxBox(sprite, s, 38f, 70f, 296f, 16f).gameObject.AddComponent<Image>();
        img.sprite = MapSprite(sprite);
        img.type = Image.Type.Filled; img.fillMethod = Image.FillMethod.Horizontal; img.fillOrigin = (int)Image.OriginHorizontal.Left;
        img.raycastTarget = false;
        return img;
    }
}
