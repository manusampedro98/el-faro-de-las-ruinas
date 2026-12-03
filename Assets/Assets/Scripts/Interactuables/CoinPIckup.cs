using UnityEngine;

public class CoinPickup : MonoBehaviour
{
    [SerializeField] private AudioClip coinSfx;
    [SerializeField] private int points = 1;
    private int playerLayer;

    private void Awake()
    {
        playerLayer = LayerMask.NameToLayer("Player");
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"[Coin] Trigger con: {other.name} | Layer: {LayerMask.LayerToName(other.gameObject.layer)} ({other.gameObject.layer})");

        if (other.gameObject.layer != playerLayer) return;

        if (GameManager.Instance != null)
            GameManager.Instance.PlaySfx(coinSfx);

        GameManager.Instance?.AddPoints(points);
        Destroy(gameObject);
    }
}