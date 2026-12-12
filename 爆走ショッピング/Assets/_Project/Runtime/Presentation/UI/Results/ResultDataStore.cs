using UnityEngine;

public class ResultDataStore : MonoBehaviour
{
    //メインシーンからリザルトシーンへ渡すデータを保存します
    public static class ReceiptSceneResultStorage
    {
        private const string SettlementCountKey =
         "Result_CompletedSettlementCount_v1";

        //保存されている納品達成回数を返します
        public static int CompletedSettlementCount =>
               PlayerPrefs.GetInt(SettlementCountKey, 0);
        //納品達成回数を保存
        public static void SaveCompletedSettlementCount(int count)
        {
            PlayerPrefs.SetInt(SettlementCountKey, Mathf.Max(0, count));
            PlayerPrefs.Save();
        }
       
        public static void Clear()
        {
            PlayerPrefs.DeleteKey(SettlementCountKey);
            PlayerPrefs.Save();
        }
    }
}
