using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>今回のプレイで獲得した商品をPlayerPrefsへ保存します。</summary>
public static class CollectedItemStore
{
    private const string SaveKey = "CollectedItems_v1";

    [Serializable]
    public class Item
    {
        public string itemId;
        public string displayName;
        public int price;
    }

    [Serializable]
    private class SaveData
    {
        public List<Item> items = new List<Item>();
    }

    /// <summary>保存済みの獲得商品一覧を読み込みます。</summary>
    public static List<Item> Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        if (string.IsNullOrEmpty(json)) return new List<Item>();
        SaveData data = JsonUtility.FromJson<SaveData>(json);
        return data != null && data.items != null ? data.items : new List<Item>();
    }

    /// <summary>商品を一覧へ追加し、すぐPlayerPrefsへ保存します。</summary>
    public static void Add(string itemId, string displayName, int price)
    {
        List<Item> items = Load();
        items.Add(new Item
        {
            itemId = itemId,
            displayName = displayName,
            price = Mathf.Max(0, price)
        });
        SaveData data = new SaveData { items = items };
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(data));
        PlayerPrefs.Save();
    }

    /// <summary>次のプレイを始める前などに、保存済み商品を消します。</summary>
    public static void Clear()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
    }
}
