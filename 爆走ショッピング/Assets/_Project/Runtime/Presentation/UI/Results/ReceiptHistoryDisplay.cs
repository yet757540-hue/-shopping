using UnityEngine;

/// <summary>保存された獲得商品を既存レシートへ読み込み、上方向へ流します。</summary>
public sealed class ReceiptHistoryDisplay : MonoBehaviour
{
    [SerializeField] private ReceiptScroller receiptScroller;
    [SerializeField] private bool playOnStart = true;

    private void Start()
    {
        if (receiptScroller == null)
        {
            Debug.LogError("ReceiptHistoryDisplay: Receipt Scroller を設定してください。", this);
            return;
        }

        // 保存内容をレシートに順番に追加し、最後に合計を含むレシートを流します。
        receiptScroller.ClearItems();
        foreach (CollectedItemStore.Item item in CollectedItemStore.Load())
        {
            receiptScroller.AddPurchasedItem(item.displayName, item.price);
        }

        if (playOnStart) receiptScroller.Play();
    }
}
