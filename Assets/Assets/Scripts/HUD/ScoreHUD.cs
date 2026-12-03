using TMPro;
using UnityEngine;

public class ScoreHUD : MonoBehaviour
{
    [SerializeField] private TMP_Text scoreText;

    private void Update()
    {
        if (GameManager.Instance != null)
        {
            scoreText.text = GameManager.Instance.Score.ToString();
        }
    }
}
