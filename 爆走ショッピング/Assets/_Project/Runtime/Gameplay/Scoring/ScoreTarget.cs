
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// アイテム情報と選択時の画像ターゲット表示を管理します。
/// </summary>
[DisallowMultipleComponent]
public class ScoreTarget : MonoBehaviour
{
    // 棚の商品情報
    [Serializable]
    public class ShelfProduct
    {
        public string genre;
        public string itemId;
        public string displayName;
        public float itemWeight = 1f;
    }

    [Header("アイテム情報")]
    [SerializeField] private string displayName;
    [SerializeField] private string itemId;
    [SerializeField] private float itemWeight = 1f;
    [SerializeField] private bool collectOnce = true;
    [SerializeField] private bool hideWhenCollected = false;

    [Header("棚にある商品")]
    [SerializeField]
    private List<ShelfProduct> shelfProducts =
        new List<ShelfProduct>();

    public IReadOnlyList<ShelfProduct> ShelfProducts => shelfProducts;

    [Header("ターゲット画像")]
    [SerializeField] private SpriteRenderer iconPrefab;

    [Header("アイコンサイズ")]
    [SerializeField] private Vector3 iconWorldScale = Vector3.one;
    [Header("アイコン位置調整")]
    [SerializeField]
    private Vector3 iconPositionOffset =
        new Vector3(0f, 0.5f, 8f);

    [Header("アイコン回転調整")]
    [SerializeField]
    private Vector3 iconRotationOffset =
        Vector3.zero;

    [Header("表示対象")]
    [SerializeField] private Renderer[] targetRenderers;
    [Header("ハイライト設定")]
    [SerializeField] private Material highlightMaterial;
    private Material[][] originalMaterials;

    [Header("つっこめ表示")]
    [Tooltip("「つっこめ！」と表示するTextMeshProのPrefab")]
    [SerializeField] private TMP_Text rushTextPrefab;

    [Tooltip("オブジェクト上端からの文字の高さ")]
    [SerializeField] private float rushTextHeightOffset = 1.0f;

    [Tooltip("プレイヤーのTransform。未設定ならPlayerタグから取得")]
    [SerializeField] private Transform playerTransform;

    private TMP_Text rushTextInstance;
    private bool isRushTextVisible = false;

    private GameObject iconRoot;
    private SpriteRenderer iconInstance;
    private bool isCollected = false;

    public string DisplayName =>
        string.IsNullOrWhiteSpace(displayName)
        ? gameObject.name : displayName;

    public string ItemId =>
        string.IsNullOrWhiteSpace(itemId)
        ? DisplayName : itemId;

    public float ItemWeight => Mathf.Max(0f, itemWeight);

    public bool IsCollected => isCollected;
    private void Awake()
    {
        CacheRenderers();
        originalMaterials = new Material[targetRenderers.Length][];

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            if (targetRenderers[i] != null)
            {
                originalMaterials[i] = targetRenderers[i].sharedMaterials;
            }
        }
    }

    private void LateUpdate()
    {
        // アイコンの位置・回転・サイズを更新
        if (iconRoot != null)
        {
            Vector3 worldPosition =
                transform.TransformPoint(GetIconLocalPosition());

            iconRoot.transform.position =
                worldPosition + iconPositionOffset;

            iconRoot.transform.rotation =
                Quaternion.Euler(iconRotationOffset);

            iconRoot.transform.localScale = Vector3.one;
        }

        // つっこめ表示がなければ終了
        if (rushTextInstance == null)
        {
            return;
        }

        // 文字の位置を更新
        UpdateRushTextPosition();

        // プレイヤーの方向を向かせる
        if (playerTransform != null)
        {
            Vector3 direction =
                playerTransform.position - rushTextInstance.transform.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                rushTextInstance.transform.rotation =
                    Quaternion.LookRotation(direction);
            }
        }
    }
    // 目標オブジェクトの上端に文字を配置します。
    // 目標オブジェクトの上端に文字を配置します。
    private void UpdateRushTextPosition()
    {
        if (rushTextInstance == null)
        {
            return;
        }

        Vector3 worldTop =
            transform.TransformPoint(GetIconLocalPosition());

        rushTextInstance.transform.position =
            worldTop + Vector3.up * rushTextHeightOffset;
    }

    // 「つっこめ！」の表示・非表示を切り替えます。
    public void SetRushTextVisible(bool visible)
    {
        if (visible)
        {
            if (rushTextInstance != null)
            {
                return;
            }

            if (rushTextPrefab == null)
            {
                Debug.LogWarning(
                    "[ScoreTarget] Rush Text Prefabが設定されていません。",
                    this
                );
                return;
            }

            // プレイヤーを取得
            if (playerTransform == null)
            {
                GameObject player =
                    GameObject.FindGameObjectWithTag("Player");

                if (player != null)
                {
                    playerTransform = player.transform;
                }
            }

            // 文字を生成
            rushTextInstance = Instantiate(rushTextPrefab);
            rushTextInstance.text = "つっこめ！";

            UpdateRushTextPosition();
        }
        else
        {
            if (rushTextInstance != null)
            {
                Destroy(rushTextInstance.gameObject);
                rushTextInstance = null;
            }
        }

        isRushTextVisible = visible;
    }

    // 取得可能か確認
    public bool CanCollect()
    {
        return !collectOnce || !isCollected;
    }

    // アイテム取得
    public void MarkCollected()
    {
        isCollected = true;

        SetHighlighted(false);

        if (hideWhenCollected)
        {
            SetRenderersVisible(false);
        }
    }

    // 取得状態をリセット
    public void ResetCollected()
    {
        isCollected = false;
    }

    // ハイライトの切り替え
    public void SetCandyHighlight(
     bool enabled,
     Material highlightMaterial = null)
    {
        if (targetRenderers == null || originalMaterials == null)
        {
            return;
        }

        for (int i = 0; i < targetRenderers.Length; i++)
        {
            Renderer targetRenderer = targetRenderers[i];

            if (targetRenderer == null)
            {
                continue;
            }

            if (enabled)
            {
                if (highlightMaterial == null)
                {
                    continue;
                }

                Material[] materials =
                    new Material[targetRenderer.sharedMaterials.Length];

                for (int j = 0; j < materials.Length; j++)
                {
                    materials[j] = highlightMaterial;
                }

                targetRenderer.sharedMaterials = materials;
            }
            else
            {
                if (i < originalMaterials.Length &&
                    originalMaterials[i] != null)
                {
                    targetRenderer.sharedMaterials =
                        originalMaterials[i];
                }
            }
        }
    }

    // アイコンのワールドスケールを一定にする
    // アイコンのワールドスケールを一定にする
    private void MaintainIconWorldScale()
    {
        if (iconRoot == null)
        {
            return;
        }

        Vector3 parentScale = iconRoot.transform.parent.lossyScale;

        if (Mathf.Abs(parentScale.x) < 0.0001f ||
            Mathf.Abs(parentScale.y) < 0.0001f ||
            Mathf.Abs(parentScale.z) < 0.0001f)
        {
            return;
        }

        Vector3 prefabScale = iconPrefab.transform.localScale;

        iconRoot.transform.localScale = new Vector3(
            iconWorldScale.x / (parentScale.x * prefabScale.x),
            iconWorldScale.y / (parentScale.y * prefabScale.y),
            iconWorldScale.z / (parentScale.z * prefabScale.z)
        );
    }

    // ターゲット画像の表示・非表示
    public void SetHighlighted(bool highlighted)
    {
        if (highlighted)
        {
            if (iconRoot != null)
            {
                return;
            }

            if (iconPrefab == null)
            {
                Debug.LogWarning(
                    "[ScoreTarget] Icon Prefabが設定されていません。",
                    this
                );
                return;
            }

            // 親を持たない空のオブジェクトを生成
            iconRoot = new GameObject("IconRoot");

            // アイコンを生成
            iconInstance = Instantiate(
                iconPrefab,
                iconRoot.transform
            );

            // アイコンの基本設定
            iconInstance.transform.localPosition = Vector3.zero;
            iconInstance.transform.localRotation = Quaternion.identity;
            iconInstance.transform.localScale = Vector3.one;

            Debug.Log("ターゲット表示: " + DisplayName, this);
        }
        else
        {
            if (iconRoot != null)
            {
                Destroy(iconRoot);
                iconRoot = null;
                iconInstance = null;
            }
        }
    }

    // Renderer取得
    private void CacheRenderers()
    {
        // 自分自身のRendererは取得しない
        // 子オブジェクトのRendererだけを取得する
        targetRenderers = GetComponentsInChildren<Renderer>(true);

        List<Renderer> childRenderers = new List<Renderer>();

        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer != null &&
                targetRenderer.gameObject != gameObject)
            {
                childRenderers.Add(targetRenderer);
            }
        }

        targetRenderers = childRenderers.ToArray();
    }

    // アイテムの上端の位置を取得
    private Vector3 GetIconLocalPosition()
    {
        if (targetRenderers == null || targetRenderers.Length == 0)
        {
            return Vector3.zero;
        }

        bool hasBounds = false;
        Bounds combinedBounds = new Bounds();

        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer == null)
            {
                continue;
            }

            if (!hasBounds)
            {
                combinedBounds = targetRenderer.bounds;
                hasBounds = true;
            }
            else
            {
                combinedBounds.Encapsulate(targetRenderer.bounds);
            }
        }

        if (!hasBounds)
        {
            return Vector3.zero;
        }

        Vector3 worldTop =
            combinedBounds.center
            + Vector3.up * combinedBounds.extents.y;

        return transform.InverseTransformPoint(worldTop);
    }

    // アイテム本体の表示・非表示
    private void SetRenderersVisible(bool visible)
    {
        if (targetRenderers == null)
        {
            return;
        }

        foreach (Renderer targetRenderer in targetRenderers)
        {
            if (targetRenderer != null)
            {
                targetRenderer.enabled = visible;
            }
        }
    }

    // 無効化時に画像を削除
    private void OnDestroy()
    {
        if (iconRoot != null)
        {
            Destroy(iconRoot);
        }
        if (rushTextInstance != null)
        {
            Destroy(rushTextInstance.gameObject);
            Debug.LogError("TT");
            rushTextInstance = null;
            SetRushTextVisible(false);
        }
    }
    public void DestroyRushText()
    {
        if (rushTextInstance != null)
        {
            Destroy(rushTextInstance.gameObject);
            rushTextInstance = null;
            isRushTextVisible = false;
        }
    }

    private void OnValidate()
    {
        itemWeight = Mathf.Max(0f, itemWeight);
    }
}
