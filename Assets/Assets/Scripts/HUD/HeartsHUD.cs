using UnityEngine;
using UnityEngine.UI;

public class HeartsHUD : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerHealth playerHealth;

    [Header("UI Hearts (5 images)")]
    [SerializeField] private Image[] hearts;

    [Header("Sprites")]
    [SerializeField] private Sprite fullHeart;
    [SerializeField] private Sprite halfHeart;
    [SerializeField] private Sprite emptyHeart;

    private void OnEnable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged += UpdateHearts;
    }

    private void OnDisable()
    {
        if (playerHealth != null)
            playerHealth.OnHealthChanged -= UpdateHearts;
    }

    private void Start()
    {
        if (playerHealth != null)
            UpdateHearts(playerHealth.CurrentHealth, playerHealth.MaxHealth);
    }

    private void UpdateHearts(int current, int max)
    {
        // cada corazón representa 2 puntos
        for (int i = 0; i < hearts.Length; i++)
        {
            int heartPoint = (i + 1) * 2;

            if (current >= heartPoint) hearts[i].sprite = fullHeart;
            else if (current == heartPoint - 1) hearts[i].sprite = halfHeart;
            else hearts[i].sprite = emptyHeart;
        }
    }
}
