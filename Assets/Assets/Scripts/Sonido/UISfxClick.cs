using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class UISfxClick : MonoBehaviour
{
    [SerializeField] private AudioClip clickSfx;

    private void Awake()
    {
        var btn = GetComponent<Button>();
        btn.onClick.AddListener(PlayClick);
    }

    private void PlayClick()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.PlaySfx(clickSfx);
    }
}
