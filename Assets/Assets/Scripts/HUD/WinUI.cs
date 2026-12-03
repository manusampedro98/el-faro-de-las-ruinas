using UnityEngine;

public class WinUI : MonoBehaviour
{
    [SerializeField] private GameObject winPanel;

    private void Awake()
    {
        if (GameManager.Instance != null && winPanel != null)
        {
            GameManager.Instance.SetWinPanel(winPanel);
            winPanel.SetActive(false);
        }
    }
}
