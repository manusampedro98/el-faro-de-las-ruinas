using UnityEngine;

public class RadarObjetos : MonoBehaviour
{
    [Header("Capas detectables")]
    [SerializeField] private LayerMask capaInteractuable1;
    [SerializeField] private LayerMask capaInteractuable2;

    public Collider2D Objetivo { get; private set; }

    private void OnTriggerStay2D(Collider2D other)
    {
        // Debug.Log("Algo entró en el radar: " + other.name + " | Layer: " + LayerMask.LayerToName(other.gameObject.layer));

        bool enCapa1 = ((1 << other.gameObject.layer) & capaInteractuable1.value) != 0;
        bool enCapa2 = ((1 << other.gameObject.layer) & capaInteractuable2.value) != 0;

        if (!enCapa1 && !enCapa2)
        {
            // Debug.Log("No está en capaInteractuable1 ni capaInteractuable2");
            return;
        }

        // Debug.Log("Está en una capa interactuable");

        Objetivo = other;

        // Debug.Log("Objetivo asignado: " + Objetivo.name);

        if (other.GetComponentInParent<NPCQuest>() != null)
        {
            // Debug.Log("Este objeto ES un NPCQuest");
        }
        else
        {
            // Debug.Log("Este objeto NO tiene NPCQuest");
        }
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        // Debug.Log("Algo salió del radar: " + other.name);

        if (Objetivo == other)
        {
            // Debug.Log("Objetivo eliminado");
            Objetivo = null;
        }
    }
}
