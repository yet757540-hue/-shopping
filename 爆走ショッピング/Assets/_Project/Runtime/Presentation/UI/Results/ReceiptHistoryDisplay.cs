using UnityEngine;
using TMPro;

/// <summary>保存商品とメインシーンから受け取った達成回数を結果UIへ反映します。</summary>
public sealed class ReceiptHistoryDisplay : MonoBehaviour
{
    [SerializeField] private ReceiptScroller receiptScroller;
    [SerializeField] private ScoreRank scoreRank;
    [SerializeField] private TMP_Text totalAmountText;
    [SerializeField] private TMP_Text completedSettlementCountText;
    [SerializeField] private bool playOnStart = true;

    private void Start()
    {
        if (playOnStart) ShowResult();
    }

    /// <summary>保存商品をレシートへ出し、保存済み達成回数からランクを表示します。</summary>
    public void ShowResult()
    {
        if (receiptScroller == null)
        {
            Debug.LogError("ReceiptHistoryDisplay: Receipt Scroller を設定してください。", this);
            return;
        }

        // メインシーンで保存した商品履歴をレシートに並べます。
        receiptScroller.ClearItems();
        foreach (CollectedItemStore.Item item in CollectedItemStore.Load())
        {
            receiptScroller.AddPurchasedItem(item.displayName, item.price);
        }

        // 商品価格の合計と、シーンをまたいで保存した達成回数をテキスト表示します。
        int completedCount = ResultDataStore.ReceiptSceneResultStorage.CompletedSettlementCount;
        if (totalAmountText != null)
        {
            // レシート側に「合計」や「円」が別表示されているので数字だけ設定します。
            totalAmountText.text = $"{receiptScroller.TotalAmount:N0}";
        }

        if (completedSettlementCountText != null)
        {
            completedSettlementCountText.text = $"{completedCount}";
        }

        // 同じ達成回数をランク画像の判定にも使います。
        if (scoreRank != null)
        {
            scoreRank.ShowRank(completedCount);
        }

        receiptScroller.Play();
    }
}

