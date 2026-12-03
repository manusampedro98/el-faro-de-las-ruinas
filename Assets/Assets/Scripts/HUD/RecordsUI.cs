using TMPro;
using UnityEngine;

public class RecordsUI : MonoBehaviour
{
    [SerializeField] private TMP_Text finalScoreText;

    private void Start()
    {
        int score = GameManager.Instance != null ? GameManager.Instance.Score : 0;
        finalScoreText.text = score.ToString();
    }
}
