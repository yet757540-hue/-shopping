using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CandyBuffScript : MonoBehaviour
{
    [Header("お使い達成スプライト")]
    [SerializeField] private Image achievementImage;
    [SerializeField] private Sprite achievementSprite;
    [SerializeField] private float achievementDuration = 1f;
    [Header("アメ画像表示")]
    [SerializeField] private Image candyImage;

    // アメごとの画像
    [SerializeField] private Sprite canseeCandySprite;
    [SerializeField] private Sprite halfCandySprite;
    [SerializeField] private Sprite timeCandySprite;

    // 画像の表示時間
    [SerializeField] private float candyImageDuration = 1.5f;

    private Coroutine candyImageCoroutine;

    [Header("ハイライト設定")]
    [SerializeField] private ScoreboardManager scoreboardManager;
    [SerializeField] private Material candyHighlightMaterial;
    private List<ScoreTarget> currentHighlightedTargets =
        new List<ScoreTarget>();

    //SerializeFieldで数値をいじれるようにする
    [SerializeField] private TimerManager timerManager;

    
    [SerializeField]private float BuffTime = 20;
    private double originalTimeSpeed;

    private float randomValue;
    private bool beforeCandy_cansee = false;
    public bool beforeCandy_Half = false;
    private bool beforeCandy_Time = false;
    public bool lotteryCandy_cansee = false;
    public bool lotteryCandy_Half = false;
    public bool lotteryCandy_Time = false;
    private Coroutine canseeCoroutine;
    private Coroutine timeCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created

    //Candyは目標の位置が赤く光る、時間遅く、お使いリスト半分
    //Candyは20秒持続、重複可

    //アメはノーマルは30%ずつ、スペシャル(全部盛り)は10%
    private void Start()
    {
        beforeCandy_cansee = false;
        beforeCandy_Half = true;
        beforeCandy_Time = false;

        lotteryCandy_cansee = false;
        lotteryCandy_Half = false;
        lotteryCandy_Time = false;

        // 最初はアメ画像を非表示にする
        if (candyImage != null)
        {
            candyImage.gameObject.SetActive(false);
        }
        if (achievementImage != null)
        {
            achievementImage.gameObject.SetActive(false);
        }
    }
    private void Update()
    {
        Debug.Log(beforeCandy_Half);
    }
    public void lotteryCandy()
    {
        if (beforeCandy_cansee == true && beforeCandy_Time == true)
        {
            return;
        }

        randomValue = Random.Range(1f, 100f);

        if(beforeCandy_cansee==true&&beforeCandy_Half==true&&beforeCandy_Time==false)
        {
            randomValue += 50;
            if (randomValue>100)
            {
                randomValue = 100;
            }
        }
        if (beforeCandy_cansee == false && beforeCandy_Half == true && beforeCandy_Time == true)
        {
            randomValue -= 50;
            if (randomValue < 0)
            {
                randomValue = 0;
            }
        }

        if(beforeCandy_Half == true )
        {
            if (randomValue <= 50)
            {
                lotteryCandy_cansee = true;
                beforeCandy_cansee = true;
                beforeCandy_Time = false;

                Cansee_Candy();
                ShowCandyImage(canseeCandySprite);
            }
            else if (randomValue >= 51)
            {
                lotteryCandy_Time = true;
                beforeCandy_Time = true;
                beforeCandy_cansee = false;

                Time_Candy();
                ShowCandyImage(timeCandySprite);
            }
        }
        else
        {
            if(randomValue<=50)
            {
                lotteryCandy_Half = true;
                beforeCandy_Half = true;
                beforeCandy_Time = false;
                beforeCandy_cansee = false;

                ShowCandyImage(halfCandySprite);

                Debug.Log("guaaaaaa");
            }
            else if(randomValue>=51)
            {
                if(beforeCandy_cansee==true)
                {
                    lotteryCandy_Time = true;
                    beforeCandy_Time = true;
                    beforeCandy_cansee = false;

                    Time_Candy();
                    ShowCandyImage(timeCandySprite);
                }
                else if (beforeCandy_Time==true)
                {
                    lotteryCandy_cansee = true;
                    beforeCandy_cansee = true;
                    beforeCandy_Time = false;

                    Cansee_Candy();
                    ShowCandyImage(canseeCandySprite);
                }
            }
        }
    }
    private void Cansee_Candy()
    {
        Debug.Log("uoooooooooo");
        // 実行中なら停止
        if (canseeCoroutine != null)
        {
            StopCoroutine(canseeCoroutine);
        }
        // 新しくバフを開始
        canseeCoroutine = StartCoroutine(cansee_BuffRoutine(BuffTime));
    }
    //時間追加
    private void Time_Candy()
    {
        Debug.Log("doryaaaaaa");

        // 実行中なら停止
        if (timeCoroutine != null)
        {
            StopCoroutine(timeCoroutine);
        }

        // 新しくバフを開始
        timeCoroutine = StartCoroutine(Time_BuffRoutine(BuffTime));
    }

    // 赤いハイライトを適用
    // ハイライト開始
    private void EnableHighlight()
    {
        if (scoreboardManager == null)
        {
            Debug.LogError("ScoreboardManagerが設定されていません。");
            return;
        }

        // お使いリストの変更を監視
        scoreboardManager.StateChanged -= RefreshCandyHighlight;
        scoreboardManager.StateChanged += RefreshCandyHighlight;

        // 現在の対象を取得
        RefreshCandyHighlight();
    }

    // 現在のお使いリストに合わせてハイライトを更新
    private void RefreshCandyHighlight()
    {
        if (scoreboardManager == null)
        {
            return;
        }

        ScoreTarget[] newTargets =
            scoreboardManager.GetCandyHighlightTargets();

        HashSet<ScoreTarget> newTargetSet =
            new HashSet<ScoreTarget>(newTargets);

        // 前の対象から外れた商品を元に戻す
        foreach (ScoreTarget oldTarget in currentHighlightedTargets)
        {
            if (oldTarget != null && !newTargetSet.Contains(oldTarget))
            {
                oldTarget.SetCandyHighlight(false);
            }
        }

        // 新しく対象になった商品を赤くする
        foreach (ScoreTarget newTarget in newTargets)
        {
            if (newTarget != null &&
                !currentHighlightedTargets.Contains(newTarget))
            {
                newTarget.SetCandyHighlight(true, candyHighlightMaterial);
            }
        }

        // 現在の対象を更新
        currentHighlightedTargets.Clear();
        currentHighlightedTargets.AddRange(newTargets);
    }

    // ハイライト終了
    private void DisableHighlight()
    {
        if (scoreboardManager != null)
        {
            scoreboardManager.StateChanged -= RefreshCandyHighlight;
        }

        // 全て元のマテリアルに戻す
        foreach (ScoreTarget target in currentHighlightedTargets)
        {
            if (target != null)
            {
                target.SetCandyHighlight(false);
            }
        }

        currentHighlightedTargets.Clear();
    }

    private IEnumerator Time_BuffRoutine(float duration)
    {
        // 元の時間速度を保存
        originalTimeSpeed = timerManager.countdown;

        // バフ適用
        timerManager.countdown = 0.3;

        yield return new WaitForSeconds(duration);

        // 元の時間速度に戻す
        timerManager.countdown = originalTimeSpeed;

        lotteryCandy_Time = false;

        timeCoroutine = null;
    }
    private IEnumerator cansee_BuffRoutine(float duration)
    {
        EnableHighlight();

        yield return new WaitForSeconds(duration);

        DisableHighlight();

        lotteryCandy_cansee = false;
        canseeCoroutine = null;
    }

    private void ShowCandyImage(Sprite candySprite)
    {
        if (candyImage == null || candySprite == null)
        {
            Debug.LogWarning("アメ画像またはImageが設定されていません。");
            return;
        }

        // 前の表示処理があれば停止
        if (candyImageCoroutine != null)
        {
            StopCoroutine(candyImageCoroutine);
        }

        // 画像を設定
        candyImage.sprite = candySprite;

        // お使い達成表示から開始
        candyImageCoroutine =
            StartCoroutine(CandyRewardDisplayRoutine());
    }

    // お使い達成 → アメ画像の順番で表示
    private IEnumerator CandyRewardDisplayRoutine()
    {
        // お使い達成スプライトを設定
        achievementImage.sprite = achievementSprite;
        achievementImage.gameObject.SetActive(true);

        candyImage.gameObject.SetActive(false);

        yield return new WaitForSecondsRealtime(achievementDuration);

        achievementImage.gameObject.SetActive(false);

        candyImage.gameObject.SetActive(true);

        yield return new WaitForSecondsRealtime(candyImageDuration);

        candyImage.gameObject.SetActive(false);

        candyImageCoroutine = null;
    }
}
