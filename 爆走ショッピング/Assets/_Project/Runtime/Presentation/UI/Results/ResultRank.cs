using UnityEngine;
using UnityEngine.UI;

public class ScoreRank : MonoBehaviour
{
    [SerializeField] private Image rankImage;
    [SerializeField] private Sprite rankS;
    [SerializeField] private Sprite rankA;
    [SerializeField] private Sprite rankB;
    [SerializeField] private Sprite rankC;
    [SerializeField] private Sprite rankD;

    public void ShowRank(int score)
    {
        Sprite sprite = score switch
        {
            >= 9 => rankS,
            >= 6 => rankA,
            >= 3 => rankB,
            >= 1 => rankC,
            _ => rankD
        };

        rankImage.sprite = sprite;
    }
}