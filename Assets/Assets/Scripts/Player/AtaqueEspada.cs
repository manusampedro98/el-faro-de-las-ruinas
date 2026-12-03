using UnityEngine;

public class AtaqueEspada : MonoBehaviour
{
    [Header("Espadazo")]
    [SerializeField] private Collider2D colliderEspadaIzquierda;
    [SerializeField] private Collider2D colliderEspadaDerecha;
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("SFX")]
    [SerializeField] private AudioClip slashMissSfx;
    [SerializeField] private AudioClip slashHitSfx;

    [Header("Detección")]
    [SerializeField] private LayerMask enemyLayer;

    private bool hasHit;

    private void Awake()
    {
        if (spriteRenderer == null)
        {
            spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (colliderEspadaIzquierda == null || colliderEspadaDerecha == null)
        {
            // Debug.LogError("[AtaqueEspada] Faltan colliders de espada asignados.");
        }

        if (spriteRenderer == null)
        {
            // Debug.LogError("[AtaqueEspada] No se encontró SpriteRenderer.");
        }
    }

    public void Espadazo_On()
    {
        hasHit = false;

        bool miraIzquierda = spriteRenderer != null && spriteRenderer.flipX;

        if (miraIzquierda)
        {
            colliderEspadaIzquierda.enabled = true;
            colliderEspadaDerecha.enabled = false;
        }
        else
        {
            colliderEspadaIzquierda.enabled = false;
            colliderEspadaDerecha.enabled = true;
        }
    }

    public void Espadazo_Off()
    {
        colliderEspadaDerecha.enabled = false;
        colliderEspadaIzquierda.enabled = false;

        if (!hasHit && GameManager.Instance)
        {
            GameManager.Instance.PlaySfx(slashMissSfx);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if ((enemyLayer.value & (1 << other.gameObject.layer)) == 0)
        {
            return;
        }

        if (hasHit)
        {
            return;
        }

        hasHit = true;

        if (GameManager.Instance)
        {
            GameManager.Instance.PlaySfx(slashHitSfx);
        }
    }
}
