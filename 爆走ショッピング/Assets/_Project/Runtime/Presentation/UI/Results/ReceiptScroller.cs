using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// シーンに配置済みのレシートへ商品名と金額を追加し、商品行を印字したレシートを
/// 画面下から上へスクロールさせるコンポーネントです。
/// </summary>
public sealed class ReceiptScroller : MonoBehaviour
{
    [Header("既存レシート")]
    [Tooltip("シーン上に置いてあるレシートのRectTransform。未指定ならこのオブジェクトを使います。")]
    [SerializeField] private RectTransform receipt;
    [Tooltip("商品行を表示するTextMeshPro UI Prefab。商品名と金額を1行で表示します。")]
    [SerializeField] private RectTransform itemTextPrefab;
    [Tooltip("スクロール位置を計算するCanvasのRectTransform。")]
    [SerializeField] private RectTransform canvasRect;

    [Header("レシートのレイアウト")]
    [Tooltip("レシート上端から最初の商品行までの余白。ロゴなどの高さも含めます。")]
    [SerializeField, Min(0f)] private float topPadding = 180f;
    [Tooltip("最後の商品行からレシート下端までの余白。")]
    [SerializeField, Min(0f)] private float bottomPadding = 100f;
    [Tooltip("商品1行あたりの高さ。商品追加のたびにレシートもこの分伸びます。")]
    [SerializeField, Min(1f)] private float lineHeight = 64f;
    [Tooltip("金額表示の通貨記号。例: ?、$")]
    [SerializeField] private string currencySymbol = "?";

    [Header("スクロール")]
    [Tooltip("1秒あたりに上へ動く距離。大きくすると速くなります。")]
    [SerializeField, Min(1f)] private float speed = 500f;
    [Tooltip("スクロール開始時の左右位置。0ならCanvas中央です。")]
    [SerializeField] private float horizontalOffset;

    private int itemCount;
    private int totalAmount;
    private readonly List<GameObject> generatedRows = new List<GameObject>();

    /// <summary>現在までに追加された商品の合計金額。</summary>
    public int TotalAmount => totalAmount;
    private bool isScrolling;

    private void Awake()
    {
        // このスクリプトを紙のオブジェクト自体に付けた場合は、自分をレシートとして使います。
        if (receipt == null) receipt = GetComponent<RectTransform>();
    }

    /// <summary>
    /// ゲーム内で商品を獲得したタイミングで呼びます。
    /// 例: receiptScroller.AddPurchasedItem("りんご", 120);
    /// </summary>
    public void AddPurchasedItem(string productName, int price)
    {
        if (!CheckReferences()) return;

        // 追加前の行数を使い、新しい商品を一覧の次の行へ配置します。
        RectTransform row = Instantiate(itemTextPrefab, receipt);
        row.anchorMin = row.anchorMax = new Vector2(0.5f, 1f);
        row.pivot = new Vector2(0.5f, 0.5f);
        row.localScale = Vector3.one;
        row.anchoredPosition = new Vector2(0f, -topPadding - lineHeight * (itemCount + 0.5f));
        row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, lineHeight);

        // Prefab本体か子オブジェクトからTMPテキストを取得して、商品名と金額を設定します。
        TMP_Text label = row.GetComponent<TMP_Text>();
        if (label == null) label = row.GetComponentInChildren<TMP_Text>();
        if (label == null)
        {
            Debug.LogError("Item Text Prefab に TextMeshProUGUI がありません。", row);
            Destroy(row.gameObject);
            return;
        }

        label.text = $"{productName}     {currencySymbol}{price:N0}";
        generatedRows.Add(row.gameObject);
        itemCount++;
        totalAmount += price;

        // 商品が増えるたびに紙を1行分伸ばし、行が紙からはみ出ないようにします。
        float newHeight = topPadding + bottomPadding + itemCount * lineHeight;
        receipt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, newHeight);
    }

    /// <summary>今まで追加した商品行を消して、件数と合計金額をリセットします。</summary>
    public void ClearItems()
    {
        if (receipt == null) return;

        // このスクリプトが生成した商品行だけを消し、ロゴなどの固定UIは残します。
        foreach (GameObject row in generatedRows)
        {
            if (row != null) Destroy(row);
        }
        generatedRows.Clear();

        itemCount = 0;
        totalAmount = 0;
        receipt.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, topPadding + bottomPadding);
    }

    /// <summary>画面下端より下から、レシート下端が画面下端に揃うまで上へ流します。</summary>
    public void Play()
    {
        if (!CheckReferences()) return;

        // RectTransformは中央アンカー基準で扱います。既存の紙や子UIはそのまま使います。
        receipt.anchorMin = receipt.anchorMax = new Vector2(0.5f, 0.5f);
        receipt.pivot = new Vector2(0.5f, 0.5f);
        receipt.anchoredPosition = new Vector2(horizontalOffset, -canvasRect.rect.height * 0.5f - receipt.rect.height * 0.5f);
        isScrolling = true;
    }

    private void Update()
    {
        if (!isScrolling || receipt == null) return;

        // Time.deltaTimeを掛け、フレームレートに関係なく一定速度で上へ進めます。
        receipt.anchoredPosition += Vector2.up * (speed * Time.deltaTime);

        // レシートの中心位置を計算し、紙の下端がCanvas下端に揃ったら止めます。
        float stopY = -canvasRect.rect.height * 0.5f + receipt.rect.height * 0.5f;
        if (receipt.anchoredPosition.y >= stopY)
        {
            // フレームごとの移動で少し行き過ぎても、下端がぴったり揃う位置へ戻します。
            receipt.anchoredPosition = new Vector2(horizontalOffset, stopY);
            isScrolling = false;
            // ここから合計金額や評価の表示を開始できます。totalAmountが合計金額です。
        }
    }

    /// <summary>Inspectorの設定漏れを確認します。</summary>
    private bool CheckReferences()
    {
        if (receipt != null && itemTextPrefab != null && canvasRect != null) return true;
        Debug.LogError("ReceiptScroller: Receipt、Item Text Prefab、Canvas Rect を設定してください。", this);
        return false;
    }
}


