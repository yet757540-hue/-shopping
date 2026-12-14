using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.PlayerLoop;

/// <summary>現在の目標、獲得数、結算得点を管理し、HUD 用の文字列を提供します。</summary>
public class ScoreboardManager : MonoBehaviour
{
    // 抽選された目標、必要数、分割納品済みの累計を保持します。
    [Serializable]
    private class TargetEntry
    {
        public ScoreTarget target;
        public string genre;
        public string itemId;
        public string displayName;
        public float itemWeight;
        public int requiredCount;
        public int deliveredCount;
    }

    private class ProductCandidate
    {
        public string genre;
        public string itemId;
        public string displayName;
        public float itemWeight;
        public readonly List<ScoreTarget> shelves = new List<ScoreTarget>();
    }

    [SerializeField] private GameObject carrytext;
    // 他のゲーム機能への参照は、GameSessionRoot から初期化時に受け取ります。
    [Header("参照")]
    [SerializeField] private ImpactSettings impactSettings;
    [SerializeField] private PlayerInventory inventory;
    [SerializeField] private TMP_Text scoreboardText;
    [SerializeField]
    private SettlementArea[] settlementAreas =
     Array.Empty<SettlementArea>();
    [SerializeField] private ScoreboardView scoreboardView;
    [SerializeField] private CandyBuffScript candyBuffScript;

    // 目標の種類数・必要個数の範囲と、終了時の所持品・表示の扱いです。
    [Header("目標ボード設定")]
    [SerializeField] private int minRequiredItemCount = 2;
    [SerializeField] private int maxRequiredItemCount = 4;
    [SerializeField] private bool resetInventoryOnEnd = true;
    [SerializeField] private bool clearWhenTimerStops = false;

    // 結算一回の固定点と、必要数を超えたアイテム一個あたりの得点です。
    [Header("得点")]
    [SerializeField] private int targetItemScoreMultiplier = 10;
    [SerializeField] private int settlementBonusScore = 50;

    // 衝突強度に応じて補間する、獲得個数の最小値と最大値です。
    [Header("衝突時のアイテム獲得")]
    [SerializeField] private int minItemGain = 1;
    [SerializeField] private int maxItemGain = 5;

    // 以前の UI 配置設定です。現在の表示位置と文字設定には使用していません。
    [Header("実行時 UI")]
    [SerializeField] private Vector2 anchoredPosition = new Vector2(-32f, 32f);
    [SerializeField] private Vector2 size = new Vector2(360f, 150f);
    [SerializeField] private int fontSize = 28;

    // 結算条件が足りないときの点滅色・回数・間隔です。
    [Header("未達成時の警告")]
    [SerializeField] private Color incompleteFlashColor = Color.red;
    [SerializeField] private int incompleteFlashCount = 3;
    [SerializeField] private float incompleteFlashInterval = 0.12f;

    // 直前の計算値や集計値を、Inspector で確認するためのフィールドです。
    [Header("実行時デバッグ")]
    [SerializeField] private float lastRawImpactSpeed = 0f;
    [SerializeField] private float lastImpactSpeed = 0f;
    [SerializeField] private float lastImpactRate = 0f;
    [SerializeField] private int lastItemGain = 0;
    [SerializeField] private int lastRequiredCount = 0;
    [SerializeField] private int completedSettlementCount = 0;
    [SerializeField] private int settledExcessTargetItemCount = 0;

    [Header("納品可能アイコン")]
    [SerializeField] private GameObject deliverIconPrefab;
    [SerializeField] private Vector3 deliverIconOffset = new Vector3(0f, 2f, 0f);
    [SerializeField] private Vector3 deliverIconRotation = new Vector3(0f, 0f, 90f);
    private readonly List<GameObject> deliverIcons = new List<GameObject>();
    private readonly List<TargetEntry> activeEntries = new List<TargetEntry>();
    private readonly StringBuilder textBuilder = new StringBuilder();
    private Color normalTextColor = Color.white;
    private Coroutine incompleteFlashCoroutine;
    private bool isBoardActive = false;
    private bool canSettleCurrentTargets = true;
    private ScoreTarget[] targetPool = Array.Empty<ScoreTarget>();


    public event Action StateChanged;

    // 目標が有効で一件以上あり、全ての必要数を納品済みかを返します。
    public bool IsComplete
    {
        get
        {
            if (!isBoardActive || activeEntries.Count == 0)
            {
                return false;
            }

            foreach (TargetEntry entry in activeEntries)
            {
                if (entry == null || entry.target == null)
                {
                    return false;
                }

                if (entry.deliveredCount < entry.requiredCount)
                {
                    return false;
                }
            }

            return true;
        }
    }

    // 現在の所持品と納品済み個数を合わせて、全目標を達成できるか判定する
    public bool CanDeliver
    {
        get
        {
            if (!IsActive || inventory == null)
            {
                return false;
            }

            foreach (TargetEntry entry in activeEntries)
            {
                if (entry == null || entry.target == null)
                {
                    return false;
                }

                int currentCount =
                    entry.deliveredCount + inventory.GetCount(entry.itemId);

                if (currentCount < entry.requiredCount)
                {
                    return false;
                }
            }

            return true;
        }
    }
    private void Update()
    {
        if (carrytext == null)
        {
            return;
        }

        carrytext.SetActive(CanDeliver);
        if (carrytext != null)
        {
            carrytext.SetActive(CanDeliver);
        }

        UpdateDeliverIcons();
    }
    // 目標ボードが有効で、目標が一件以上あるかを返します。
    public bool IsActive => isBoardActive && activeEntries.Count > 0;
    // 成功した結算の累計回数を返します。
    public int CompletedSettlementCount => completedSettlementCount;
    // 結算時に必要数を超えていたアイテムの累計個数を返します。
    public int SettledExcessTargetItemCount => settledExcessTargetItemCount;
    // 超過アイテム一個あたりの得点を返します。
    public int TargetItemScoreMultiplier => targetItemScoreMultiplier;
    // 結算成功一回あたりの固定得点を返します。
    public int SettlementBonusScorePerSettlement => settlementBonusScore;
    // 結算回数に固定得点を掛けた累計点を返します。
    public int SettlementBonusScore => completedSettlementCount * settlementBonusScore;
    // 超過アイテムの累計個数に一個あたりの得点を掛けて返します。
    public int TargetItemScore => settledExcessTargetItemCount * targetItemScoreMultiplier;
    // 結算回数による得点と超過アイテムによる得点の合計を返します。
    public int TotalScore => SettlementBonusScore + TargetItemScore;

    // 通常の文字色を記録し、得点と目標表示を初期化します。
    private void Awake()
    {
        if (scoreboardText != null)
        {
            normalTextColor = scoreboardText.color;
        }

        ResetScore();
        // 新しいプレイ開始時に前回の結果保存値を消します。
        ResultDataStore.ReceiptSceneResultStorage.Clear();
        ClearScoreboard();
    }
    private void CreateDeliverIcons()
    {
        // 前回生成したアイコンを削除
        foreach (GameObject icon in deliverIcons)
        {
            if (icon != null)
            {
                Destroy(icon);
            }
        }

        deliverIcons.Clear();

        if (deliverIconPrefab == null || settlementAreas == null)
        {
            return;
        }

        foreach (SettlementArea area in settlementAreas)
        {
            if (area == null)
            {
                continue;
            }

            GameObject icon = Instantiate
                (
     deliverIconPrefab,
     area.transform.position + deliverIconOffset,
     Quaternion.Euler(deliverIconRotation)
        );
            icon.SetActive(false);
            deliverIcons.Add(icon);
        }
    }
    private void UpdateDeliverIcons()
    {
        bool canDeliver = CanDeliver;

        foreach (GameObject icon in deliverIcons)
        {
            if (icon != null)
            {
                icon.SetActive(canDeliver);
            }
        }
    }
    // 所持品の変化と結算エリアの入退場イベントを購読します。
    private void OnEnable()
    {
        SubscribeInventory();
        SubscribeSettlementArea();
    }

    // 所持品と結算エリアのイベント購読を解除します。
    private void OnDisable()
    {
        if (inventory != null)
        {
            inventory.InventoryChanged -= RefreshAfterInventoryChanged;
        }

        UnsubscribeSettlementArea();
    }

    // 新しい目標を作る前に、前回のハイライトと取得状態を必ず初期化します。
    public void StartScoreboard()
    {
        if (isBoardActive)
        {
            return;
        }

        // エリア内で次の目標が始まった場合は、一度退出するまで再結算を許可しません。
        canSettleCurrentTargets = !HasAnyPlayerInside();
        StopIncompleteFlash();
        RestoreAllTargetHighlights();
        ResetTargetCollectionState();

        activeEntries.Clear();
        isBoardActive = true;

        if (targetPool == null || targetPool.Length == 0)
        {
            RefreshText();
            return;
        }

        // ジャンルを重複なしで抽選し、そのジャンルの商品と棚を選びます。
        List<ProductCandidate> candidates = BuildUniqueCandidates();
        HashSet<string> usedGenres = new HashSet<string>();
        HashSet<ScoreTarget> usedShelves = new HashSet<ScoreTarget>();
        int count = Mathf.Min(GetTargetTypeCount(), candidates.Count);

        for (int i = 0; i < count; i++)
        {
            // 選択可能なジャンルを取得
            List<string> genres = new List<string>();

            foreach (ProductCandidate c in candidates)
            {
                if (!usedGenres.Contains(c.genre) &&
                    c.shelves.Exists(x => x != null && !usedShelves.Contains(x)) &&
                    !genres.Contains(c.genre))
                {
                    genres.Add(c.genre);
                }
            }

            if (genres.Count == 0)
            {
                break;
            }

            // ジャンルをランダムに選択
            string genre =
                genres[UnityEngine.Random.Range(0, genres.Count)];

            usedGenres.Add(genre);

            // 選択したジャンルの商品を取得
            List<ProductCandidate> products =
                candidates.FindAll(x =>
                    x.genre == genre &&
                    x.shelves.Exists(y => y != null && !usedShelves.Contains(y)));

            if (products.Count == 0)
            {
                break;
            }

            ProductCandidate product =
                products[UnityEngine.Random.Range(0, products.Count)];

            // 商品が置かれている棚を取得
            List<ScoreTarget> shelves =
                product.shelves.FindAll(x =>
                    x != null && !usedShelves.Contains(x));

            if (shelves.Count == 0)
            {
                break;
            }

            ScoreTarget selectedShelf =
                shelves[UnityEngine.Random.Range(0, shelves.Count)];

            usedShelves.Add(selectedShelf);

            // 目標として登録
            activeEntries.Add(new TargetEntry
            {
                target = selectedShelf,
                genre = product.genre,
                itemId = product.itemId,
                displayName = product.displayName,
                itemWeight = product.itemWeight,
                requiredCount = GetRandomRequiredCount()
            });

            // 目標画像の表示
            selectedShelf.SetHighlighted(selectedShelf.CanCollect());
        }

        // つっこめ表示を更新
        UpdateRushText();

        RefreshText();
        // つっこめ表示を更新
        UpdateRushText();

    RefreshText();
   
    }

    // 納品成功回数に応じて、必要な商品の種類数を決めます
    private int GetTargetTypeCount()
    {
        int TargetCount;

        if (completedSettlementCount < 5)
        {
            if (completedSettlementCount < 2)
            {
                TargetCount = 2;
            }
            else if (completedSettlementCount < 4)
            {
                TargetCount = 3;
            }
            else
            {
                TargetCount = 4;
            }
        }
        else
        {
            TargetCount = lastRequiredCount;

            if (TargetCount >= 4)
            {
                candyBuffScript.beforeCandy_Half = false;
            }
            else
            {
                TargetCount++;
            }


            if (candyBuffScript.lotteryCandy_Half == true)
            {
                TargetCount = 2;
                candyBuffScript.lotteryCandy_Half = false;
                candyBuffScript.beforeCandy_Half = true;
            }
        }

        lastRequiredCount = TargetCount;
        return TargetCount;
    }
    // 未達成の目標があれば警告し、それ以外は設定に応じて所持品を消して目標を終了します。
    public bool TryCompleteScoreboard()
    {
        if (IsActive && !IsComplete)
        {
            FlashIncompleteWarning();
            return false;
        }

        CompleteScoreboard(resetInventoryOnEnd);
        return true;
    }

    // 入場時に車内をすべて降ろし、対象品を累計納品数へ加えます。完納時だけ次へ進みます。
    public bool TrySettleCompletedTargets()
    {
        bool canDeliver = IsActive && canSettleCurrentTargets;
        canSettleCurrentTargets = false;
        StopIncompleteFlash();

        if (canDeliver && inventory != null)
        {
            foreach (TargetEntry entry in activeEntries)
            {
                if (entry != null && entry.target != null)
                {
                    entry.deliveredCount += inventory.GetCount(entry.itemId);
                }
            }
        }

        // 対象外の品や目標が無いときの荷物も、入場時には必ず降ろします。
        inventory?.ClearInventory();
        RefreshAfterInventoryChanged();

        if (!canDeliver || !IsComplete)
        {
            return false;
        }

        // 分割納品の累計から超過分を集計し、完納ボーナスは一回だけ加算します。
        RecordSettlementScore();
        CompleteScoreboard(false);

        // 報酬選択を挟まず、達成後はすぐ次の目標を作成します。
        StartScoreboard();

        return true;
    }



    // 達成回数と超過取得個数をゼロに戻します。
    public void ResetScore()
    {
        completedSettlementCount = 0;
        settledExcessTargetItemCount = 0;
        lastRequiredCount = 0;
    }

    // ハイライトと警告を解除し、目標一覧を空にして表示側へ通知します。
    public void ClearScoreboard()
    {
        foreach (ScoreTarget target in targetPool)
        {
            if (target != null)
            {
                target.SetRushTextVisible(false);
            }
        }
        RestoreAllTargetHighlights();
        StopIncompleteFlash();

        isBoardActive = false;
        activeEntries.Clear();
        RefreshText();
    }

    // 衝突相手が目標で、かつ十分な速度ならアイテムを入手します。
    public void RegisterCollision(Collision collision)
    {
        if (collision == null)
        {
            return;
        }

        ScoreTarget target = FindScoreTarget(collision);

        if (target == null)
        {
            return;
        }

        if (inventory == null)
        {
            return;
        }

        if (!TryCalculateItemGain(collision.relativeVelocity.magnitude, out int itemGain))
        {
            return;
        }

        TargetEntry taskEntry = isBoardActive ? activeEntries.Find(entry => entry != null && entry.target == target) : null;
        bool added = taskEntry != null
            ? inventory.TryAddItem(target, taskEntry.itemId, taskEntry.displayName, taskEntry.itemWeight, itemGain)
            : inventory.TryAddItem(target, itemGain);
        if (!added) return;
        if (!isBoardActive) return;

        // ぶつかった対象の「つっこめ！」を消す
        target.SetRushTextVisible(false);

        UpdateTargetHighlight(target);
        RefreshText();
    }

    // 表示先があれば、前の点滅を止めて未達成警告の点滅を開始します。
    public void FlashIncompleteWarning()
    {
        if (scoreboardText == null && scoreboardView == null)
        {
            return;
        }

        StopIncompleteFlash();
        incompleteFlashCoroutine = StartCoroutine(FlashIncompleteCoroutine());
    }

    // 現在の超過取得個数を累計へ加え、達成回数を増やします。
    private void RecordSettlementScore()
    {
        settledExcessTargetItemCount += CalculateSettledExcessTargetItemCount();
        completedSettlementCount++;
        ResultDataStore.ReceiptSceneResultStorage.SaveCompletedSettlementCount(completedSettlementCount);
    }

    // 必要数を超えた累計納品数だけを、アイテム ID ごとに重複なく合計します。
    private int CalculateSettledExcessTargetItemCount()
    {
        if (activeEntries.Count == 0)
        {
            return 0;
        }

        int total = 0;
        // 同じ ID の得点を二重計上しないための記録です。
        HashSet<string> countedItemIds = new HashSet<string>();

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry == null || entry.target == null)
            {
                continue;
            }

            string itemId = entry.itemId;

            if (string.IsNullOrWhiteSpace(itemId) || !countedItemIds.Add(itemId))
            {
                continue;
            }

            total += Mathf.Max(0, entry.deliveredCount - entry.requiredCount);
        }

        return total;
    }

    // 目標を終了状態にし、引数と設定に応じて所持品や目標表示を消します。
    private void CompleteScoreboard(bool clearInventory)
    {
        candyBuffScript.lotteryCandy();
        StopIncompleteFlash();
        RestoreAllTargetHighlights();
        isBoardActive = false;
        // バフ側にも目標終了を通知
        RefreshText();
        Debug.Log("complete");

        // ボードを先に無効化しているため、所持品変更通知で目標を再更新しません。
        if (clearInventory && inventory != null)
        {
            inventory.ClearInventory();
        }

        if (clearWhenTimerStops)
        {
            ClearScoreboard();
        }
    }

    /// <summary>ゲーム開始前に GameSessionRoot から参照を受け取り、表示と通知を初期化します。</summary>
    // GameSessionRoot から依存先を受け取り、目標候補・表示・イベント購読を設定します。
    public void Initialize(
        ImpactSettings configuredImpactSettings,
        PlayerInventory configuredInventory,
        SettlementArea[] configuredSettlementAreas,
        ScoreTarget[] configuredTargets,
        ScoreboardView configuredView)
    {
        impactSettings = configuredImpactSettings;
        inventory = configuredInventory;
        settlementAreas = configuredSettlementAreas ?? Array.Empty<SettlementArea>();
        targetPool = configuredTargets ?? Array.Empty<ScoreTarget>();
        scoreboardView = configuredView;

        if (scoreboardView != null)
        {
            scoreboardText = scoreboardView.Text;
            if (scoreboardText != null)
            {
                normalTextColor = scoreboardText.color;
            }

            scoreboardView.Initialize(this);
        }

        SubscribeInventory();
        SubscribeSettlementArea();
        CreateDeliverIcons();
        RefreshText();
    }

    // 結算エリアへの入場時に車内を降ろし、今回の納品を反映します。

    private void HandleSettlementAreaEntered()
    {
        TrySettleCompletedTargets();
    }

    // 全ての結算エリアから退出した場合だけ、次回の納品を許可する
    private void HandleSettlementAreaExited()
    {
        if (!HasAnyPlayerInside())
        {
            canSettleCurrentTargets = true;
        }
    }

    // どれか一つでも結算エリア内にプレイヤーがいるか確認
    private bool HasAnyPlayerInside()
    {
        if (settlementAreas == null)
        {
            return false;
        }

        foreach (SettlementArea area in settlementAreas)
        {
            if (area != null && area.HasPlayerInside)
            {
                return true;
            }
        }

        return false;
    }


    // 以前のエリアの購読を解除し、現在のエリアへ重複なく登録します。

    private void SubscribeSettlementArea()
    {
        if (settlementAreas == null)
        {
            return;
        }

        foreach (SettlementArea area in settlementAreas)
        {
            if (area == null)
            {
                continue;
            }

            area.PlayerEntered -= HandleSettlementAreaEntered;
            area.PlayerExited -= HandleSettlementAreaExited;

            area.PlayerEntered += HandleSettlementAreaEntered;
            area.PlayerExited += HandleSettlementAreaExited;
        }
    }

    private void UnsubscribeSettlementArea()
    {
        if (settlementAreas == null)
        {
            return;
        }

        foreach (SettlementArea area in settlementAreas)
        {
            if (area == null)
            {
                continue;
            }

            area.PlayerEntered -= HandleSettlementAreaEntered;
            area.PlayerExited -= HandleSettlementAreaExited;
        }
    }

    // 所持品の変化を重複なく購読し、目標表示の更新につなげます。
    private void SubscribeInventory()
    {
        if (inventory == null)
        {
            return;
        }

        inventory.InventoryChanged -= RefreshAfterInventoryChanged;
        inventory.InventoryChanged += RefreshAfterInventoryChanged;
    }

    // 棚の商品をジャンルと商品 ID ごとにまとめます。
    private List<ProductCandidate> BuildUniqueCandidates()
    {
        List<ProductCandidate> result = new List<ProductCandidate>();
        Dictionary<string, ProductCandidate> map = new Dictionary<string, ProductCandidate>();
        foreach (ScoreTarget shelf in targetPool)
        {
            if (shelf == null || shelf.ShelfProducts == null) continue;
            foreach (ScoreTarget.ShelfProduct p in shelf.ShelfProducts)
            {
                if (p == null || string.IsNullOrWhiteSpace(p.genre) || string.IsNullOrWhiteSpace(p.itemId)) continue;
                string genre = p.genre.Trim();
                string id = p.itemId.Trim();
                string key = genre + "|" + id;
                if (!map.TryGetValue(key, out ProductCandidate c))
                {
                    c = new ProductCandidate { genre = genre, itemId = id, displayName = string.IsNullOrWhiteSpace(p.displayName) ? id : p.displayName.Trim(), itemWeight = Mathf.Max(0f, p.itemWeight) };
                    map.Add(key, c);
                    result.Add(c);
                }
                if (!c.shelves.Contains(shelf)) c.shelves.Add(shelf);
            }
        }
        return result;
    }

    // 衝突した Collider の親を優先し、見つからなければ Rigidbody の親から目標を探します。
    private ScoreTarget FindScoreTarget(Collision collision)
    {
        ScoreTarget target = null;

        if (collision.collider != null)
        {
            target = collision.collider.GetComponentInParent<ScoreTarget>();

            if (target != null)
            {
                return target;
            }
        }

        if (collision.rigidbody != null)
        {
            target = collision.rigidbody.GetComponentInParent<ScoreTarget>();
        }

        return target;
    }

    // 必要数は Inspector の範囲から抽選します。
    // 納品成功回数に応じて必要数を増やします。
    private int GetRandomRequiredCount()
    {
        int requiredCount;
        if (completedSettlementCount < 2)
        {
            requiredCount = 2;
        }
        else if (completedSettlementCount < 4)
        {
            requiredCount = 3;
        }
        else
        {
            requiredCount = 4;
        }
        lastRequiredCount = requiredCount;
        return requiredCount;
    }

    // 補正済みの衝突強度から獲得数を計算し、しきい値未満なら取得を拒否します。
    private bool TryCalculateItemGain(float impactSpeed, out int itemGain)
    {
        lastRawImpactSpeed = impactSpeed;
        lastImpactRate = impactSettings != null ? impactSettings.GetImpactRateFromRawSpeed(impactSpeed) : 0f;
        lastImpactSpeed = impactSettings != null ? impactSettings.LastAdjustedImpactSpeed : impactSpeed;

        if (impactSettings != null && !impactSettings.IsStrongEnough(lastImpactSpeed))
        {
            lastItemGain = 0;
            itemGain = 0;
            return false;
        }

        itemGain = Mathf.RoundToInt(Mathf.Lerp(minItemGain, maxItemGain, lastImpactRate));
        lastItemGain = itemGain;
        return true;
    }

    // 全ての目標候補を未取得・表示状態へ戻します。
    private void ResetTargetCollectionState()
    {
        foreach (ScoreTarget target in targetPool)
        {
            if (target != null)
            {
                target.ResetCollected();
            }
        }
    }

    // 目標が有効な間だけ、必要個数に応じたハイライトと文字を更新します。
    private void RefreshAfterInventoryChanged()
    {
        if (!isBoardActive)
        {
            return;
        }

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry != null && entry.target != null)
            {
                UpdateTargetHighlight(entry.target);
            }
        }

        RefreshText();
    }

    // 選ばれた棚だけを点灯し、商品所持数に応じて消灯します。
    private void UpdateTargetHighlight(ScoreTarget target)
    {
        TargetEntry entry = activeEntries.Find(x => x != null && x.target == target);
        if (entry == null) return;
        bool needed = entry.deliveredCount + GetCurrentCount(entry.itemId) < entry.requiredCount;
        entry.target.SetHighlighted(needed && entry.target.CanCollect());
    }

    private int GetCurrentCount(string itemId)
    {
        return inventory != null ? inventory.GetCount(itemId) : 0;
    }

    // 目標文字を更新し、購読している表示コンポーネントへ変更を通知します。
    private void RefreshText()
    {
        if (scoreboardText != null)
        {
            scoreboardText.text = BuildDisplayText();
        }

        StateChanged?.Invoke();
    }

    // 表示側が使用する、現在の目標と所持数の文字列を返します。
    public string GetDisplayText()
    {
        return BuildDisplayText();
    }

    // 直接の Text 更新と ScoreboardView が同じ目標文を使うため、文字列の組み立てを一か所に置きます。
    private string BuildDisplayText()
    {
        if (!isBoardActive || activeEntries.Count == 0)
        {
            return string.Empty;
        }

        textBuilder.Clear();

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry == null || entry.target == null)
            {
                continue;
            }

            int currentCount = entry.deliveredCount
                             + GetCurrentCount(entry.itemId);

            bool isComplete = currentCount >= entry.requiredCount;

            if (isComplete)
            {
                textBuilder.Append("<s>");
            }

            textBuilder.AppendLine(entry.displayName);
            //.Append("納品 ");
            //.Append(currentCount)
            //.Append("/")
            //.Append(entry.requiredCount);

            if (isComplete)
            {
                textBuilder.Append("</s>");
            }

            textBuilder.AppendLine();
        }

        return textBuilder.ToString().TrimEnd();
    }

    // 候補一覧と現在の目標に残っているハイライトを解除します。
    private void RestoreAllTargetHighlights()
    {
        if (targetPool != null)
        {
            foreach (ScoreTarget target in targetPool)
            {
                if (target != null)
                {
                    target.SetHighlighted(false);
                }
            }
        }

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry != null && entry.target != null)
            {
                entry.target.SetHighlighted(false);
            }
        }
    }


    // 現在のお使いリストで、まだ必要な商品のScoreTargetを取得
    public ScoreTarget[] GetCandyHighlightTargets()
    {
        List<ScoreTarget> targets = new List<ScoreTarget>();

        if (!IsActive)
        {
            return targets.ToArray();
        }

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry == null || entry.target == null)
            {
                continue;
            }

            // 納品済み数と現在の所持数を合計
            int currentCount =
                entry.deliveredCount + GetCurrentCount(entry.itemId);

            // 必要数に達していない商品だけ登録
            bool needed = currentCount < entry.requiredCount;

            if (needed && entry.target.CanCollect())
            {
                targets.Add(entry.target);
            }
        }

        return targets.ToArray();
    }

    // 警告色と通常色を交互に表示し、指定回数後に通常色へ戻します。
    private IEnumerator FlashIncompleteCoroutine()
    {
        int count = Mathf.Max(1, incompleteFlashCount);
        float interval = Mathf.Max(0.01f, incompleteFlashInterval);

        for (int i = 0; i < count; i++)
        {
            SetScoreboardColor(incompleteFlashColor, true);
            yield return new WaitForSeconds(interval);

            SetScoreboardColor(normalTextColor, false);
            yield return new WaitForSeconds(interval);
        }

        SetScoreboardColor(normalTextColor, false);
        incompleteFlashCoroutine = null;
    }

    // 進行中の点滅を停止し、文字色とビューの警告状態を元に戻します。
    private void StopIncompleteFlash()
    {
        if (incompleteFlashCoroutine != null)
        {
            StopCoroutine(incompleteFlashCoroutine);
            incompleteFlashCoroutine = null;
        }

        if (scoreboardText != null)
        {
            scoreboardText.color = normalTextColor;
        }

        if (scoreboardView != null)
        {
            scoreboardView.SetWarning(false);
        }
    }

    // 直接の Text と専用ビューの両方へ、警告表示の状態を反映します。
    private void SetScoreboardColor(Color color, bool warning)
    {
        if (scoreboardText != null)
        {
            scoreboardText.color = color;
        }

        if (scoreboardView != null)
        {
            scoreboardView.SetWarning(warning);
        }
    }

    // 2回目の納品が完了するまでは、現在の目標に「つっこめ！」を表示します。
    private void UpdateRushText()
    {
        bool shouldShow = completedSettlementCount < 2;

        // いったん全ての目標候補の表示を消します。
        foreach (ScoreTarget target in targetPool)
        {
            if (target != null)
            {
                target.SetRushTextVisible(false);
            }
        }

        // 現在の目標だけに表示します。
        if (!shouldShow)
        {
            return;
        }

        foreach (TargetEntry entry in activeEntries)
        {
            if (entry != null && entry.target != null)
            {
                entry.target.SetRushTextVisible(true);
            }
        }
    }

    // Inspector の変更時に、設定値を有効な範囲へ補正します。
    private void OnValidate()
    {
        minRequiredItemCount = Mathf.Max(1, minRequiredItemCount);
        maxRequiredItemCount = Mathf.Max(minRequiredItemCount, maxRequiredItemCount);
        targetItemScoreMultiplier = Mathf.Max(0, targetItemScoreMultiplier);
        settlementBonusScore = Mathf.Max(0, settlementBonusScore);
        minItemGain = Mathf.Max(1, minItemGain);
        maxItemGain = Mathf.Max(minItemGain, maxItemGain);
        incompleteFlashCount = Mathf.Max(1, incompleteFlashCount);
        incompleteFlashInterval = Mathf.Max(0.01f, incompleteFlashInterval);
        size.x = Mathf.Max(120f, size.x);
        size.y = Mathf.Max(60f, size.y);
        fontSize = Mathf.Max(8, fontSize);
    }
}

