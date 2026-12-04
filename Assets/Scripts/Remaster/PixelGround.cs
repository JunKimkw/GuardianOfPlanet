using System.Collections.Generic;
using UnityEngine;

// 행성 픽셀 바닥 (2026-11-30 사용자: "배경은 완벽" → 게임에서 "배경은 적용이 안 됐네")
//  그림: Resources/PixelGround/ground_<행성>.png (620×1290) — 작업 폴더 tools/art/make_ground.py <행성> <출력> 7 0.72 1.5 40
//   보이는 가운데 540칸 + 좌우 여유 40칸 (궁극기 화면 흔들림에 가장자리가 안 보이게). 한 칸 = 게임 2단위 = 새 우주선과 같은 픽셀 크기
//  행성 14개 모두 (2026-11-30 사용자 "나머지 행성 바닥도 만들어줘"). 테스트실(O 키)에서 TestPlanet 으로 바꿔 볼 수 있어요
//  지금 행성: 행성 화면이면 StageManager.PlanetIndex, 아니면 원정 구간의 행성 (ExpeditionZones.ArtZone(Zone(스테이지)))
//   원정은 구간 번호를 그리드 번호로 그대로 써서 6번째 행성부터 그리드가 한 칸 밀려 있어요 → 그리드 말고 행성으로 골라요
//  켜진 구간 배경(GridManager.grids)의 그림은 숨기고, 그 그리드의 그리는 순서에 바닥을 깔아요
//   (구간 배경 13개 모두 메시 한 장 + SortingGroup (Map 층 1~3번) — 2026-11-30 shot_req_115: 조각 그림·타일맵만 숨겨서 안 바뀌었어요)
//   화면 가로 = 가운데 540칸 (세로가 모자라면 세로에 맞춰요). 바닥은 월드에 고정 (화면이 흔들리면 같이 흔들려 보여요)
//  원정의 차원 색조(StageTint)도 곱해요. pixel_ground 0 이면 원래 배경
public partial class RemasterUI
{
    const int PgVisibleCols = 540;
    static readonly Dictionary<int, string> PgKeys = new Dictionary<int, string> {
        { 0, "behemoth" }, { 1, "perda" }, { 2, "dryad" }, { 3, "hephaestus" }, { 4, "hecate" }, { 5, "morphe" }, { 6, "erebos" },
        { 7, "tartaros" }, { 8, "demeter" }, { 9, "asteria" }, { 10, "nemesis" }, { 11, "codeb3" }, { 12, "pixie" }, { 13, "venus" },
    };
    // [개발] 테스트실에서 고른 행성 (-1 = 지금 행성)
    public static int TestPlanet = -1;
    // 지금 깔린 픽셀 바닥 (블랙홀이 바닥을 비틀어 그릴 때 · CombatPx.PxBlackHole). 꺼져 있으면 null
    public static SpriteRenderer GroundNow { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void PgResetStatics() { TestPlanet = -1; GroundNow = null; }
    SpriteRenderer pgBg;
    string pgKey;
    GameObject pgGrid;
    Renderer pgFirst;
    Vector3 pgBase;
    float pgNext;
    readonly List<Renderer> pgHidden = new List<Renderer>();

    // 지금 싸우는 행성 (0부터)
    internal static int PgPlanet()
    {
        if(TestPlanet >= 0) return TestPlanet;
        var sm = StageManager.instance;
        if(sm != null && sm.planetScreen && sm.PlanetIndex >= 0) return sm.PlanetIndex % ExpeditionZones.ArtZoneCount;
        var inf = InfiniteStage.Instance;
        return inf != null ? ExpeditionZones.ArtZone(ExpeditionZones.Zone(inf.CurrentStage)) : -1;
    }

    // 그리드가 바뀐 그 자리에서 바로 (GridManager.ActiveGrid 가 불러요) — 옛 배경이 한 프레임도 안 보이게
    public void PgNow() { if(mgr != null && mgr.Loaded) UpdatePixelGround(); }

    void UpdatePixelGround()
    {
        var gm = GridManager.instance;
        GameObject grid = null;
        if(gm != null && gm.grids != null) foreach(var g in gm.grids) if(g != null && g.activeInHierarchy) { grid = g; break; }
        string key = null;
        if(grid != null && Tuning.Get("pixel_ground", 1f) > 0f) PgKeys.TryGetValue(PgPlanet(), out key);
        var cam = Camera.main;
        bool changed = grid != pgGrid || key != pgKey;
        if(changed || key == null) PgRestore();
        if(key == null || cam == null) {
            pgGrid = grid; pgKey = null;
            if(pgBg != null) pgBg.gameObject.SetActive(false);
            GroundNow = null;
            return;
        }
        if(changed) {
            pgGrid = grid; pgKey = key; pgNext = 0f;
            pgBase = cam.transform.position;   // 바닥 자리 = 지금 카메라 자리 (흔들림이 끝나면 돌아오는 자리)
            if(pgBg == null) pgBg = new GameObject("PixelGround").AddComponent<SpriteRenderer>();
            pgBg.sprite = Resources.Load<Sprite>("PixelGround/ground_" + key);
        }
        if(pgBg == null || pgBg.sprite == null) return;

        // 구간 배경 숨기기 (메시·조각 그림·타일맵 모두) — 0.5초마다 (원래 코드가 다시 켜도)
        if(Time.unscaledTime >= pgNext) {
            pgNext = Time.unscaledTime + 0.5f;
            pgFirst = null;
            foreach(var r in grid.GetComponentsInChildren<Renderer>(true)) {   // 메시 · 조각 그림 · 타일맵 모두
                if(pgFirst == null) pgFirst = r;
                else {
                    int a = SortingLayer.GetLayerValueFromID(r.sortingLayerID), b = SortingLayer.GetLayerValueFromID(pgFirst.sortingLayerID);
                    if(a < b || (a == b && r.sortingOrder < pgFirst.sortingOrder)) pgFirst = r;
                }
                if(r.enabled) { r.enabled = false; if(!pgHidden.Contains(r)) pgHidden.Add(r); }
            }
        }
        pgBg.gameObject.SetActive(true);
        GroundNow = pgBg;
        // 그리는 순서: 그리드의 SortingGroup 이 있으면 그것 (구간 배경은 모두 있어요), 없으면 가장 아래 그림
        var sg = grid.GetComponentInChildren<UnityEngine.Rendering.SortingGroup>(true);
        if(sg != null) { pgBg.sortingLayerID = sg.sortingLayerID; pgBg.sortingOrder = sg.sortingOrder; }
        else if(pgFirst != null) { pgBg.sortingLayerID = pgFirst.sortingLayerID; pgBg.sortingOrder = pgFirst.sortingOrder; }
        // 카메라가 크게 옮겨 가면(화면 바뀜) 그 자리로. 흔들림(0.4칸 안팎)은 따라가지 않아요
        Vector3 cp = cam.transform.position;
        if(Mathf.Abs(cp.x - pgBase.x) > 1.5f || Mathf.Abs(cp.y - pgBase.y) > 1.5f) pgBase = cp;

        // 크기: 가운데 540칸 = 화면 가로 (1080 폰에서 한 칸 = 2픽셀). 세로가 모자라면 세로에 맞춰요
        float camH = cam.orthographicSize * 2f, camW = camH * cam.aspect;
        float ppu = pgBg.sprite.pixelsPerUnit;
        float k = camW / (PgVisibleCols / ppu);
        float hWorld = pgBg.sprite.rect.height / ppu * k;
        if(hWorld < camH) k *= camH / hWorld;
        pgBg.transform.localScale = new Vector3(k, k, 1f);
        pgBg.transform.position = new Vector3(pgBase.x, pgBase.y, grid.transform.position.z);
        var sm = StageManager.instance;
        bool planet = sm != null && sm.planetScreen;
        pgBg.color = !planet && InfiniteStage.Instance != null ? ExpeditionZones.StageTint(InfiniteStage.Instance.CurrentStage) : Color.white;
    }

    void PgRestore()
    {
        foreach(var r in pgHidden) if(r != null) r.enabled = true;
        pgHidden.Clear();
        pgFirst = null;
    }
}
