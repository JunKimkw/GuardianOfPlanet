using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;

// 원화 결제 — Unity IAP 5 방식 (2026-11-29: 옛 v4 IStoreListener → v5 StoreController)
// - 사기: BuyProductID → store.PurchaseProduct → OnPurchasePending → 보상(GrantPurchase) → 저장 → ConfirmPurchase(확정)
// - 저장을 다 불러오기 전에 온 결제(앱을 켜자마자 다시 오는 처리 안 된 결제)는 들고 있다가 불러온 뒤 지급 (Update)
// - 보상 단계마다 따로 막아요(GrantStep): 한 단계가 오류 나도 나머지는 주고 늘 확정해요.
//   예전엔 중간에 오류가 나면 확정이 안 돼서, 다음 실행에 결제가 다시 와 다이아가 두 번 들어갈 수 있었어요
// - 같은 거래(TransactionID)는 한 번만 지급 (기기에 최근 50개 기억, 저장 뒤 기록 → 확정)
// - 결제 중(Busy)엔 다른 결제를 안 받고, 끝난 직후 잠깐(iap_quiet_after)도 안 받아요.
//   에디터 Fake Store 창(IMGUI)의 Buy 를 누르면 그 클릭이 아래 상점 칸까지 눌려서 한 번 더 사졌어요 (2026-11-29 사용자). 폰에서 두 번 누르기도 막아요
public class IAPManager : MonoBehaviour, IDataPersistence
{
    // 결제 기록 (2026-11-29 사용자: 지금부터 얼마나 결제했는지 알 수 있게) — 계정 저장(GameData.purchaseLog)에 남아요
    readonly List<PurchaseRecord> purchaseLog = new List<PurchaseRecord>();
    public IReadOnlyList<PurchaseRecord> PurchaseLog => purchaseLog;
    public void LoadData(GameData data) { purchaseLog.Clear(); if(data.purchaseLog != null) purchaseLog.AddRange(data.purchaseLog); }
    public void SaveData(GameData data) { data.purchaseLog = new List<PurchaseRecord>(purchaseLog); }

    public static IAPManager instance;
    public static event Action<string> Granted;            // 보상을 넣은 뒤 (리마스터 구매 완료 창, 2026-11-29)
    public static event Action<string> PurchaseStarted;    // 스토어 결제 창을 띄울 때 (리마스터: 화면 막기)
    public static event Action<string, string> PurchaseEnded;   // 끝: (상품, "ok" · "cancel" · "fail" · "deferred" · "timeout" · "notready" · "unavailable")

    static StoreController store;
    static bool productsReady, purchasesFetched;
    static string busyId;
    static float busyUntil, quietUntil;
    public static bool Busy => busyId != null || Time.unscaledTime < quietUntil;
    public static bool Ready => store != null && productsReady;

    [Header("Non-Consumable Gameobjects")]
    public GameObject GameSpeedx2_Obj;

    public notification PlanetClearTab;

    //Step 1 create your products
    [Header("#----Diamond Products")]
    [Space(7)]
    public string Diamond_300;
    public string Diamond_500;
    public string Diamond_1000;
    public string Diamond_2000;
    public string Diamond_3000;
    public string Diamond_5000;
    public string Diamond_10000;
    public string Diamond_30000;
    public string Diamond_50000;
    public string Diamond_3000_50sale;
    [Header("#----Diamond Package")]
    public string Diamond_Package_1;
    public string Diamond_Package_2;
    public string Diamond_Package_3;
    public string Diamond_Package_4;

    [Header("#----Space Stone")]
    [Space(7)]
    public string SpaceStone_10;
    public string SpaceStone_30;
    public string SpaceStone_50;
    public string SpaceStone_100;
    public string SpaceStone_300;
    public string SpaceStone_500;


    [Header("#-----Auto Attack Products")]
    [Space(7)]
    public string GameSpeedx2;
    public string AutoAttack_1hours;
    public string AutoAttack_2hours;
    public string AutoAttack_3hours;
    public string AutoAttack_5hours;
    public string AutoAttack_7hours;
    public string AutoAttack_10hours;
    public string AutoAttack_3hours_Sale;
    [Header("#-----Auto Attack Package")]
    public string AutoAttack_Package_1;
    public string AutoAttack_Package_2;
    public string AutoAttack_Package_3;

    [Header("#-----Equip Products")]
    [Space(7)]
    public string allEquip_Gacha;
    public string Ring_Gacha;
    public string Necklace_Gacha;
    public string Relics_Gacha;
    public string Accessory_Gacha;
    public string Book_Gacha;
    [Header("#-----Equip Package")]
    public string Ring_Gacha_Package;
    public string Necklace_Gacha_Package;
    public string Relics_Gacha_Package;
    public string Accessory_Gacha_Package;
    public string Book_Gacha_Package;

    [Header("#----Starter Package")]
    [Space(7)]
    public string StarterPackage_1;
    public string StarterPackage_2;
    public string StarterPackage_3;

    [Header("#-----Event Packages")]
    public string releaseEventPackage;
    public string earthSupplyPackage;
    public string bestQualityEquipPackage;
    public string planetClearPackage;

    [Header("#----Auto Exchange Tab")]
    public string autoExchangeProduct;

    [Header("----No ads")]
    public string noAdsProduct;

    // 상품 목록 (모두 소모형 — 스토어 설정 그대로. 1회 한정은 게임 저장의 isBought 로 막아요)
    List<ProductDefinition> ProductDefs()
    {
        var ids = new[] {
            Diamond_300, Diamond_500, Diamond_1000, Diamond_2000, Diamond_3000, Diamond_5000, Diamond_10000, Diamond_30000, Diamond_50000, Diamond_3000_50sale,
            Diamond_Package_1, Diamond_Package_2, Diamond_Package_3, Diamond_Package_4,
            SpaceStone_10, SpaceStone_30, SpaceStone_50, SpaceStone_100, SpaceStone_300, SpaceStone_500,
            GameSpeedx2, AutoAttack_1hours, AutoAttack_2hours, AutoAttack_3hours, AutoAttack_5hours, AutoAttack_7hours, AutoAttack_10hours, AutoAttack_3hours_Sale,
            AutoAttack_Package_1, AutoAttack_Package_2, AutoAttack_Package_3,
            allEquip_Gacha, Ring_Gacha, Necklace_Gacha, Relics_Gacha, Accessory_Gacha, Book_Gacha,
            Ring_Gacha_Package, Necklace_Gacha_Package, Relics_Gacha_Package, Accessory_Gacha_Package, Book_Gacha_Package,
            StarterPackage_1, StarterPackage_2, StarterPackage_3,
            releaseEventPackage, earthSupplyPackage, bestQualityEquipPackage, planetClearPackage,
            autoExchangeProduct, noAdsProduct,
        };
        var list = new List<ProductDefinition>();
        foreach(var id in ids)
            if(!string.IsNullOrEmpty(id) && !list.Exists(d => d.id == id)) list.Add(new ProductDefinition(id, ProductType.Consumable));
        return list;
    }

    public async void InitializePurchasing()
    {
        if(store != null) return;
        var s = UnityIAPServices.StoreController();
        store = s;
        // 연결 전에 이벤트부터 (지난 실행의 처리 안 된 결제가 연결하자마자 올 수 있어요)
        s.OnPurchasePending += OnPurchasePending;
        s.OnPurchaseConfirmed += OnPurchaseConfirmed;
        s.OnPurchaseFailed += OnPurchaseFailed;
        s.OnPurchaseDeferred += OnPurchaseDeferred;
        s.OnStoreDisconnected += OnStoreDisconnected;
        s.OnProductsFetched += OnProductsFetched;
        s.OnProductsFetchFailed += OnProductsFetchFailed;
        s.OnPurchasesFetched += OnPurchasesFetched;
        s.OnPurchasesFetchFailed += OnPurchasesFetchFailed;
        try {
            await s.Connect();
        } catch(Exception e) {
            Debug.LogWarning("[IAP] 스토어 연결 실패: " + e.Message);
            return;
        }
        if(store != s) return;   // 그 사이 플레이가 끝났어요
        s.FetchProducts(ProductDefs());
    }

    void Unhook()
    {
        if(store == null) return;
        store.OnPurchasePending -= OnPurchasePending;
        store.OnPurchaseConfirmed -= OnPurchaseConfirmed;
        store.OnPurchaseFailed -= OnPurchaseFailed;
        store.OnPurchaseDeferred -= OnPurchaseDeferred;
        store.OnStoreDisconnected -= OnStoreDisconnected;
        store.OnProductsFetched -= OnProductsFetched;
        store.OnProductsFetchFailed -= OnProductsFetchFailed;
        store.OnPurchasesFetched -= OnPurchasesFetched;
        store.OnPurchasesFetchFailed -= OnPurchasesFetchFailed;
    }

    // 플레이를 누를 때마다 결제 연결을 비워요 (2026-11-29: 에디터 'Enter Play Mode Options' 로 도메인을 다시 안 불러와서
    //  static 결제 연결이 지난 플레이 것으로 남았어요 → 새 플레이는 다시 연결을 안 하고, Buy 결과가 사라진 지난 IAPManager 로 가서 아무 일도 안 일어났어요.
    //  폰 빌드는 늘 새로 시작해서 상관없어요. IAP 패키지도 같은 때 자기 서비스를 새로 만들어요)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStaticsOnPlay()
    {
        instance = null;
        Granted = null;   // 지난 플레이의 구독도 비워요
        PurchaseStarted = null;
        PurchaseEnded = null;
        store = null;
        productsReady = purchasesFetched = false;
        busyId = null;
        busyUntil = quietUntil = 0f;
    }

    // ---- 스토어 이벤트
    void OnProductsFetched(List<Product> products)
    {
        productsReady = store != null && store.GetProducts().Count > 0;
        Debug.Log("[IAP] 상품 " + products.Count + "개 준비");
        FetchPurchasesOnce();
    }
    void OnProductsFetchFailed(ProductFetchFailed failed)
    {
        productsReady = store != null && store.GetProducts().Count > 0;   // 일부만 실패하면 나머지는 살 수 있어요
        Debug.LogWarning("[IAP] 상품 불러오기 실패: " + failed.FailureReason + " (" + (failed.FailedFetchProducts != null ? failed.FailedFetchProducts.Count : 0) + "개)");
        FetchPurchasesOnce();
    }
    // 처리 안 된 결제 다시 받기 (지난 실행에 확정 못 한 것 → OnPurchasePending 으로 와요)
    void FetchPurchasesOnce()
    {
        if(purchasesFetched || store == null || !productsReady) return;
        purchasesFetched = true;
        store.FetchPurchases();
    }
    void OnPurchasesFetched(Orders orders)
    {
        Debug.Log("[IAP] 지난 결제 확인: 처리 안 된 것 " + orders.PendingOrders.Count + "개");
    }
    void OnPurchasesFetchFailed(PurchasesFetchFailureDescription failure)
    {
        Debug.LogWarning("[IAP] 지난 결제 확인 실패: " + failure.message);
    }
    void OnStoreDisconnected(StoreConnectionFailureDescription failure)
    {
        Debug.LogWarning("[IAP] 스토어 연결 끊김: " + failure.message);
        if(busyId != null) EndBusy(busyId, "fail");
    }
    void OnPurchaseFailed(FailedOrder failed)
    {
        string id = OrderProductId(failed);
        Debug.Log("[IAP] 결제 안 됨: " + id + " · " + failed.FailureReason + " · " + failed.Details);
        EndBusy(id, failed.FailureReason == PurchaseFailureReason.UserCancelled ? "cancel" : "fail");
    }
    void OnPurchaseDeferred(DeferredOrder deferred)
    {
        string id = OrderProductId(deferred);
        Debug.Log("[IAP] 결제 승인 대기 (보호자 승인 등): " + id);
        EndBusy(id, "deferred");   // 승인되면 OnPurchasePending 으로 와요
    }
    void OnPurchaseConfirmed(Order order)
    {
        if(order is FailedOrder f) Debug.LogError("[IAP] 확정 실패: " + OrderProductId(order) + " · " + f.FailureReason + " · " + f.Details);
    }

    static string OrderProductId(Order o)
    {
        var item = o?.CartOrdered?.Items()?.FirstOrDefault();
        return item?.Product?.definition?.id ?? "";
    }

    static void EndBusy(string id, string result)
    {
        bool was = busyId != null;
        busyId = null;
        // 끝난 직후 잠깐은 새 결제를 안 받아요 (Fake Store 클릭이 아래 칸까지 눌리는 것 · 두 번 누르기)
        quietUntil = Time.unscaledTime + Tuning.Get("iap_quiet_after", 0.6f);
        if(was || result == "ok") PurchaseEnded?.Invoke(id, result);
    }

    // ---- 같은 거래 한 번만 (기기에 최근 50개)
    const string GrantedKey = "iap_granted_tx";
    static bool WasGranted(string tx)
    {
        if(string.IsNullOrEmpty(tx)) return false;
        return PlayerPrefs.GetString(GrantedKey, "").Split('|').Contains(tx);
    }
    static void RememberGranted(string tx)
    {
        if(string.IsNullOrEmpty(tx)) return;
        var list = PlayerPrefs.GetString(GrantedKey, "").Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        list.Add(tx);
        if(list.Count > 50) list.RemoveRange(0, list.Count - 50);
        PlayerPrefs.SetString(GrantedKey, string.Join("|", list));
        PlayerPrefs.Save();
    }

    //Diamond Products
    public void buyDiamond300() { BuyProductID(Diamond_300); }
    public void buyDiamond500() { BuyProductID(Diamond_500); }
    public void buyDiamond1000() { BuyProductID(Diamond_1000); }
    public void buyDiamond2000() { BuyProductID(Diamond_2000); }
    public void buyDiamond3000() { BuyProductID(Diamond_3000); }
    public void buyDiamond5000() { BuyProductID(Diamond_5000); }
    public void buyDiamond10000() { BuyProductID(Diamond_10000); }
    public void buyDiamond30000() { BuyProductID(Diamond_30000); }
    public void buyDiamond50000() { BuyProductID(Diamond_50000); }
    public void buyDiamond300050Sale() { BuyProductID(Diamond_3000_50sale); }
    public void buyDiamond_Package_1() { BuyProductID(Diamond_Package_1); }
    public void buyDiamond_Package_2() { BuyProductID(Diamond_Package_2); }
    public void buyDiamond_Package_3() { BuyProductID(Diamond_Package_3); }
    public void buyDiamond_Package_4() { BuyProductID(Diamond_Package_4); }

    //Space Stone
    public void buySpaceStone10() { BuyProductID(SpaceStone_10); }
    public void buySpaceStone30() { BuyProductID(SpaceStone_30); }
    public void buySpaceStone50() { BuyProductID(SpaceStone_50); }
    public void buySpaceStone100() { BuyProductID(SpaceStone_100); }
    public void buySpaceStone300() { BuyProductID(SpaceStone_300); }
    public void buySpaceStone500() { BuyProductID(SpaceStone_500); }


    //Auto Attack Products
    public void buyGamespeedx2() { BuyProductID(GameSpeedx2); }
    public void buyAutoAttack1hour() { BuyProductID(AutoAttack_1hours); }
    public void buyAutoAttack2hour() { BuyProductID(AutoAttack_2hours); }
    public void buyAutoAttack3hour() { BuyProductID(AutoAttack_3hours); }
    public void buyAutoAttack5hour() { BuyProductID(AutoAttack_5hours); }
    public void buyAutoAttack7hour() { BuyProductID(AutoAttack_7hours); }
    public void buyAutoAttack10hour() { BuyProductID(AutoAttack_10hours); }
    public void buyAutoAttack3hourSale() { BuyProductID(AutoAttack_3hours_Sale); }
    public void buyAutoAttackPackage1() { BuyProductID(AutoAttack_Package_1); }
    public void buyAutoAttackPackage2() { BuyProductID(AutoAttack_Package_2); }
    public void buyAutoAttackPackage3() { BuyProductID(AutoAttack_Package_3); }

    //Equip Gacha Products
    public void buyAllEquipGacha() { BuyProductID(allEquip_Gacha); }
    public void buyRingGacha() { BuyProductID(Ring_Gacha); }
    public void buyNecklaceGacha() { BuyProductID(Necklace_Gacha); }
    public void buyRelicsGacha() { BuyProductID(Relics_Gacha); }
    public void buyAccessoryGacha() { BuyProductID(Accessory_Gacha); }
    public void buyBookGacha() { BuyProductID(Book_Gacha); }
    public void buyRingGachaPackage() { BuyProductID(Ring_Gacha_Package); }
    public void buyNecklaceGachaPackage() { BuyProductID(Necklace_Gacha_Package); }
    public void buyRelicsGachaPackage() { BuyProductID(Relics_Gacha_Package); }
    public void buyAccessoryGachaPackage() { BuyProductID(Accessory_Gacha_Package); }
    public void buyBookGachaPackage() { BuyProductID(Book_Gacha_Package); }

    //Starter Package
    public void buyStarterPackage1() { BuyProductID(StarterPackage_1); }
    public void buyStarterPackage2() { BuyProductID(StarterPackage_2); }
    public void buyStarterPackage3() { BuyProductID(StarterPackage_3); }

    //Event Packages
    public void buyReleaseEventPackage() { BuyProductID(releaseEventPackage); }
    public void buyearthSupplyPackage() { BuyProductID(earthSupplyPackage); }
    public void buybestQualityEquipPackage() { BuyProductID(bestQualityEquipPackage); }
    public void buyplanetClearPackage() { BuyProductID(planetClearPackage); }

    //Auto Exchange Tab
    public void buyAutoExchangeProduct() {BuyProductID(autoExchangeProduct); }

    //No Ads
    public void buynoAdsProduct() { BuyProductID(noAdsProduct); }

    //Step 4 modify purchasing
    // 2026-11-28 점검: 앱을 켜자마자 '처리 안 된 결제'가 다시 들어오면 저장을 불러오기 전에 다이아를 더했다가
    //  불러오기(LoadData)가 그 값을 덮어써서 산 것이 사라질 수 있었어요 (스토어에는 Complete 라 다시 안 와요).
    //  → 저장을 다 불러오기 전엔 Pending 으로 두고, 불러온 뒤 지급 + ConfirmPendingPurchase. 지급하면 바로 저장해요
    //  v5: 확정(ConfirmPurchase)을 안 부르고 PendingOrder 를 들고 있으면 예전 Pending 과 같아요
    readonly List<PendingOrder> waitingOrders = new List<PendingOrder>();
    static bool SaveReady => DataPersistenceManager.instance != null && DataPersistenceManager.instance.IsDataLoaded;

    void OnPurchasePending(PendingOrder order)
    {
        string id = OrderProductId(order);
        if(!SaveReady) {
            string tx = order.Info?.TransactionID;
            if(!waitingOrders.Exists(o => o == order || (!string.IsNullOrEmpty(tx) && o.Info?.TransactionID == tx))) waitingOrders.Add(order);
            Debug.Log("[IAP] 저장을 불러오기 전이라 나중에 지급해요: " + id);
            return;
        }
        GrantAndConfirm(order);
    }

    // 보상 → 저장 → 거래 기록 → 확정. 보상 중 오류가 나도 늘 확정해요 (다음 실행에 다시 와서 두 번 받지 않게)
    void GrantAndConfirm(PendingOrder order)
    {
        string id = OrderProductId(order), tx = order.Info?.TransactionID;
        if(WasGranted(tx)) {
            Debug.Log("[IAP] 이미 지급한 거래라 확정만 해요: " + id);
        } else {
            grantErrors = 0;
            GrantPurchase(id);
            try {   // 결제 기록 (저장 전에)
                var md = order.CartOrdered?.Items()?.FirstOrDefault()?.Product?.metadata;
                purchaseLog.Add(new PurchaseRecord { id = id, price = md != null ? (double)md.localizedPrice : 0, currency = md != null ? md.isoCurrencyCode : "", tx = tx ?? "", time = DateTime.UtcNow.ToString("o") });
            } catch(Exception e) { Debug.LogException(e); }
            if(grantErrors > 0) Debug.LogError("[IAP] " + id + " 보상 중 " + grantErrors + "단계 오류 (나머지는 지급했어요)");
            try { DataPersistenceManager.instance.SaveGameNow(); } catch(Exception e) { Debug.LogException(e); }   // 기기 파일은 바로 써요
            RememberGranted(tx);
            try { Granted?.Invoke(id); } catch(Exception e) { Debug.LogException(e); }   // 리마스터 상점 구매 완료 창 (ShopDoneUI)
        }
        try { store?.ConfirmPurchase(order); } catch(Exception e) { Debug.LogException(e); }
        EndBusy(id, "ok");
    }

    void Update()
    {
        // 스토어가 답을 안 주면 막기를 풀어요
        if(busyId != null && Time.unscaledTime >= busyUntil) { Debug.LogWarning("[IAP] 결제 응답 없음: " + busyId); EndBusy(busyId, "timeout"); }
        if(waitingOrders.Count == 0 || !SaveReady) return;
        var list = new List<PendingOrder>(waitingOrders);
        waitingOrders.Clear();
        foreach(var o in list) GrantAndConfirm(o);
    }

    // 보상 한 단계씩 따로 (한 단계가 오류 나도 나머지는 줘요)
    int grantErrors;
    void GrantStep(Action step)
    {
        PlanetBuffManager.ExactGrant = true;   // 산 것엔 행성 버프 보너스를 안 붙여요 (2026-11-30)
        try { step(); } catch(Exception e) { grantErrors++; Debug.LogException(e); }
        finally { PlanetBuffManager.ExactGrant = false; }
    }

    // 2026-11-30 사용자 "현질로는 2.5배 가속만": 예전 '자동 공격 시간' 을 주던 현금 상품 · 패키지는 모두 2.5배 가속 시간을 줘요 (2배는 무료 보상 · 다이아 상점)
    void GrantPurchase(string pid)
    {
        //Diamond Products
        if(String.Equals(pid, Diamond_300, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(300));
        else if(String.Equals(pid, Diamond_500, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(500));
        else if(String.Equals(pid, Diamond_1000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(1000));
        else if(String.Equals(pid, Diamond_2000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(2000));
        else if(String.Equals(pid, Diamond_3000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(3000));
        else if(String.Equals(pid, Diamond_5000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(5000));
        else if(String.Equals(pid, Diamond_10000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(10000));
        else if(String.Equals(pid, Diamond_30000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(30000));
        else if(String.Equals(pid, Diamond_50000, StringComparison.Ordinal)) GrantStep(() => GameManager.SetDiamond(50000));
        else if(String.Equals(pid, Diamond_3000_50sale, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(3000));
            GrantStep(() => ShopManager.Instance.setisBoughtBool("464a4257-6d73-4073-8195-27beb0077dab"));
        }

        //Diamond Package
        else if(String.Equals(pid, Diamond_Package_1, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(5000));
            GrantStep(() => GachaManager.Instance.addTicket(GachaData.GachaType.UpgradeStone, 50));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(1800));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("525a5159-f97b-4367-9b32-276da8d80ca8"));

        } else if(String.Equals(pid, Diamond_Package_2, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(7500));
            GrantStep(() => GachaManager.Instance.gachaOneMust(5, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Unique, false, 1));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Epic, 500));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("7d8b8aa7-e1d5-4657-9ab1-0322f2a3ac27"));

        } else if(String.Equals(pid, Diamond_Package_3, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(10000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(5, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 200));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(7200));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("287e2808-620b-4882-8647-f16815cabc53"));

        } else if(String.Equals(pid, Diamond_Package_4, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(20000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(10, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Legendary, 100));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(18000));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("7c0df313-e56d-482b-ab71-49dae21376ff"));

        }

        //SpaceStone
        else if(String.Equals(pid, SpaceStone_10, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(10));
        else if(String.Equals(pid, SpaceStone_30, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(30));
        else if(String.Equals(pid, SpaceStone_50, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(50));
        else if(String.Equals(pid, SpaceStone_100, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(100));
        else if(String.Equals(pid, SpaceStone_300, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(300));
        else if(String.Equals(pid, SpaceStone_500, StringComparison.Ordinal)) GrantStep(() => GameManager.SetPartsExact(500));


        //Auto Attack Products
        else if(String.Equals(pid, GameSpeedx2, StringComparison.Ordinal)) { GrantStep(() => GameManager.instance.GameSpeedBought = true); GrantStep(() => ShopManager.Instance.setisBoughtBool("5ad46b67-3d28-444d-b9f6-bc67ceeac5ec"));
        } else if(String.Equals(pid, AutoAttack_1hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(3600));
        else if(String.Equals(pid, AutoAttack_2hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(7200));
        else if(String.Equals(pid, AutoAttack_3hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(10800));
        else if(String.Equals(pid, AutoAttack_5hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(18000));
        else if(String.Equals(pid, AutoAttack_7hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(25200));
        else if(String.Equals(pid, AutoAttack_10hours, StringComparison.Ordinal)) GrantStep(() => Player.instance.addSpeed25Time_Sec(36000));
        else if(String.Equals(pid, AutoAttack_3hours_Sale, StringComparison.Ordinal)) {
            GrantStep(() => Player.instance.addSpeed25Time_Sec(10800));
            GrantStep(() => ShopManager.Instance.setisBoughtBool("cc0b2338-5d10-4153-bdb1-623c4c94e52c"));
        }

        //Auto Attack Package
        else if(String.Equals(pid, AutoAttack_Package_1, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(3000));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(7200));
            GrantStep(() => GachaManager.Instance.addTicket(GachaData.GachaType.UpgradeStone, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("382c92c2-85b8-4a92-ad22-41451c42dd9b"));

        } else if(String.Equals(pid, AutoAttack_Package_2, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(5000));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(36000));
            GrantStep(() => GachaManager.Instance.addTicket(GachaData.GachaType.UpgradeStone, 200));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("4d3d98dc-a704-4eca-a3d8-f4088158f1aa"));

        } else if(String.Equals(pid, AutoAttack_Package_3, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(10000));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(180000));
            GrantStep(() => GachaManager.Instance.addTicket(GachaData.GachaType.UpgradeStone, 500));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("7f4f708f-f7ed-4902-8b2c-3ba091209ef7"));

        }

        //***************************************Equips Gacha Products************************************************************************
        else if(String.Equals(pid, allEquip_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(2, 2, 3, 2, 1, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("be7bce9a-9887-4d5d-903c-90a4a0dd9ef6"));

        } else if(String.Equals(pid, Ring_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(5, 0, 0, 0, 0, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
        } else if(String.Equals(pid, Necklace_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 5, 0, 0, 0, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
        } else if(String.Equals(pid, Relics_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 5, 0, 0, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
        } else if(String.Equals(pid, Accessory_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 0, 5, 0, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
        } else if(String.Equals(pid, Book_Gacha, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 0, 0, 3, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));
        }

        //***************************************Equips Gacha Package************************************************************************
        else if(String.Equals(pid, Ring_Gacha_Package, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(10, 0, 0, 0, 0, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, true));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("84a7bfca-bc41-4d03-a4e5-5b04ca8af00c"));

        } else if(String.Equals(pid, Necklace_Gacha_Package, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 10, 0, 0, 0, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, true));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("de788cd2-d775-4589-90ee-f3dc8d73a2bf"));

        } else if(String.Equals(pid, Relics_Gacha_Package, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 10, 0, 0, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, true));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("606a0a4d-f13d-4164-a545-a95e76a239a7"));

        } else if(String.Equals(pid, Accessory_Gacha_Package, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 0, 10, 0, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, true));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("1fdf8051-9689-4585-918b-eb82464ed71f"));

        } else if(String.Equals(pid, Book_Gacha_Package, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(0, 0, 0, 0, 5, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, true));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 100));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("ebf42321-e797-49cd-8d30-378f3fcb5efb"));

        }

        //***************************************Starter Package************************************************************************
        else if(String.Equals(pid, StarterPackage_1, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(1000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(3, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Rare, 300));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(600));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("48e37d28-80ee-4417-b208-ad48e0d3fc46"));

        } else if(String.Equals(pid, StarterPackage_2, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(3000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(5, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Epic, 400));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(1800));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("496a1c13-9e02-437c-9775-062da625d559"));

        } else if(String.Equals(pid, StarterPackage_3, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(10000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(10, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 500));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(3600));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBool("61731c18-66fa-4639-a376-2e961f9c781e"));

        }

        //***************************************Notification************************************************************************
        else if(String.Equals(pid, releaseEventPackage, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(5000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(10, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(1800));
            GrantStep(() => GameManager.SetPartsExact(30));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBoolPackage("83698cb4-88bb-40bd-bc2e-0019240dadcd"));

        } else if(String.Equals(pid, earthSupplyPackage, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetMoney(10000000000));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(3600));
            GrantStep(() => GameManager.SetDiamond(5000));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBoolPackage("a0f9a995-6715-44c7-9de9-bfb7f3352f27"));

        } else if(String.Equals(pid, bestQualityEquipPackage, StringComparison.Ordinal)) {
            GrantStep(() => GachaManager.Instance.gachaRealMoney(1, 1, 1, 1, 0, Equips.MaterialClass.Unique, Equips.MaterialClass.Legendary, false));

            //IsBought
            GrantStep(() => ShopManager.Instance.setisBoughtBoolPackage("77b4b625-6fb1-4d07-83aa-c97cfba85bec"));

        } else if(String.Equals(pid, planetClearPackage, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.SetDiamond(3000));
            GrantStep(() => GachaManager.Instance.gachaOneMust(10, Equips.MaterialClass.Epic, Equips.MaterialClass.Legendary, Equips.MaterialClass.Legendary, false, 3));
            GrantStep(() => Player.instance.addSpeed25Time_Sec(900));
            GrantStep(() => UpgradeStoneManager.instance.addStone(UpgradeStone.TypeOfStone.Unique, 200));

            //IsBought
            GrantStep(() => ShopManager.Instance.planetClearPackage.isBought = true);
            GrantStep(() => ShopManager.Instance.planetClearPackage.setGUI());

            GrantStep(() => {
                if(PlanetClearTab != null && PlanetClearTab.gameObject.activeSelf) {
                    PlanetClearTab.checkNeverSee();
                    PlanetClearTab.gameObject.SetActive(false);
                }
            });

        } 
        //***********************auto exchange Tab******************************
        else if(String.Equals(pid, autoExchangeProduct, StringComparison.Ordinal)){
            GrantStep(() => { if(Railmanager.Instance != null) Railmanager.Instance.autoExchangeBought(); });   // 2026-12-01 광산 정리: 광산이 없어도 결제 처리가 멈추지 않게

            GrantStep(() => ShopManager.Instance.setisBoughtBool("b79f06b6-b9c9-4e52-afbb-ff19bed0d002"));
        }

        //***********************auto exchange Tab******************************
        else if(String.Equals(pid, noAdsProduct, StringComparison.Ordinal)) {
            GrantStep(() => GameManager.instance.noAdsBought = true);

            GrantStep(() => ShopManager.Instance.setisBoughtBool("337b3f8d-25b8-4206-b3f0-04c77aa098cb"));
        } 
        
        
        else Debug.Log("Purchase Failed");
    }

    //**************************** 시작 · 사기 ***********************************
    private void Awake()
    {
        TestSingleton();
    }

    void Start()
    {
        if(instance == this && store == null) InitializePurchasing();
    }

    void OnDestroy()
    {
        if(instance == this) Unhook();
    }

    private void TestSingleton()
    {
        if(instance != null) { Destroy(gameObject); return; }
        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void BuyProductID(string productId)
    {
        if(Busy) { Debug.Log("[IAP] 결제 중이라 무시해요: " + productId); return; }
        if(!Ready) {
            Debug.Log("BuyProductID FAIL. Not initialized.");
            PurchaseEnded?.Invoke(productId, "notready");
            return;
        }
        Product product = store.GetProductById(productId);
        if(product == null || !product.availableToPurchase) {
            Debug.Log("BuyProductID: FAIL. Not purchasing product, either is not found or is not available for purchase: " + productId);
            PurchaseEnded?.Invoke(productId, "unavailable");
            return;
        }
        busyId = productId;
        busyUntil = Time.unscaledTime + Tuning.Get("iap_busy_timeout", 120f);
        Debug.Log(string.Format("Purchasing product asychronously: '{0}'", product.definition.id));
        try { PurchaseStarted?.Invoke(productId); } catch(Exception e) { Debug.LogException(e); }
        store.PurchaseProduct(product);
    }

    // 구매 복원 (iOS 의 '구매 복원' 버튼용). 확정 안 된 결제는 OnPurchasePending 으로 다시 와요
    public void RestorePurchases()
    {
        if(store == null) {
            Debug.Log("RestorePurchases FAIL. Not initialized.");
            return;
        }
        Debug.Log("RestorePurchases started ...");
        store.RestoreTransactions((result, error) => {
            Debug.Log("RestorePurchases continuing: " + result + " " + error + ". If no further messages, no purchases available to restore.");
        });
    }
}
