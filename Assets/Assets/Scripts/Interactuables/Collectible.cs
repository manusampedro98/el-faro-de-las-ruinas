using UnityEngine;

public class Collectible : MonoBehaviour
{
    [Header("Config")]
    [SerializeField] private string objectID;
    [SerializeField] private LayerMask playerLayer;
    [SerializeField] private bool isGoldenKey;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!IsInLayerMask(other.gameObject.layer, playerLayer))
        {
            return;
        }

        if (!other.TryGetComponent(out PlayerInventory inventory))
        {
            return;
        }

        if (isGoldenKey && GameManager.Instance != null)
        {
            GameManager.Instance.Win();
        }

        if (string.IsNullOrWhiteSpace(objectID))
        {
            // Debug.LogWarning($"[Collectible] objectID vacío en: {name}. No se añadirá al inventario.");

            ReturnOrDestroy();
            return;
        }

        inventory.AñadirObjeto(objectID);
        ReturnOrDestroy();
    }

    private void ReturnOrDestroy()
    {
        PooledCoin pooled = GetComponent<PooledCoin>();

        if (pooled != null && pooled.HasPool())
        {
            pooled.ReturnToPool();
            return;
        }

        Destroy(gameObject);
    }

    private bool IsInLayerMask(int layer, LayerMask mask)
    {
        return (mask.value & (1 << layer)) != 0;
    }
}
