using UnityEngine;
using System.Collections;

public class CandyBuffScript : MonoBehaviour
{
    //SerializeFieldで数値をいじれるようにする

    [SerializeField] private PlayerManager playerManager;
    [SerializeField] private TimerManager timerManager;

    
    [SerializeField]private float BuffTime = 20;
    private double originalTimeSpeed;

    private float randomValue;
    private bool beforeCandy_acc = false;
   // private bool beforeCandy_break = false;
    private bool beforeCandy_Time = false;
    public bool lotteryCandy_acc = false;
    public bool lotteryCandy_break = false;
    public bool lotteryCandy_Time = false;

    // Start is called once before the first execution of Update after the MonoBehaviour is created

    //Candyは目標の位置が赤く光る、時間遅く
    //Candyは20秒持続、重複可

    //アメはノーマルは30%ずつ、スペシャル(全部盛り)は10%
    private void Start()
    {
     beforeCandy_acc = false;
    // beforeCandy_break = false;
     beforeCandy_Time = false;
     lotteryCandy_acc = false;
     lotteryCandy_break = false;
     lotteryCandy_Time = false;
    }
    public void lotteryCandy()
    {
        if (beforeCandy_acc == true && beforeCandy_Time == true)
        {
            return;
        }

        randomValue = Random.Range(1f, 100f);

        if(beforeCandy_acc==true&&beforeCandy_Time==false)
        {
            randomValue += 50;
            if (randomValue>100)
            {
                randomValue = 100;
            }
        }
        if (beforeCandy_acc == false && beforeCandy_Time == true)
        {
            randomValue -= 50;
            if (randomValue < 0)
            {
                randomValue = 0;
            }
        }

        if (randomValue<=50)
        {
            lotteryCandy_acc = true;
            beforeCandy_acc = true;
            beforeCandy_Time = false;
            acc_Candy();
        }
        else if(randomValue>=51)
        {
            lotteryCandy_Time = true;
            beforeCandy_Time = true;
            beforeCandy_acc = false;
            Time_Candy();
        }

    }
    private void acc_Candy()
    {
        StartCoroutine(playerManager.acc_BuffRoutine(BuffTime));
    }
    //時間追加
    private void Time_Candy()
    {
       StartCoroutine(Time_BuffRoutine(BuffTime));
    }
    private IEnumerator Time_BuffRoutine(float duration)
    {
        Debug.Log("uoooooooooo");

        originalTimeSpeed = timerManager.countdown;

        // バフ適用
        timerManager.countdown = 0.3;

        yield return new WaitForSeconds(duration);

        lotteryCandy_Time = false;

        timerManager.countdown = originalTimeSpeed;
    }
}
