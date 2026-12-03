using System.Collections;
using UnityEngine;

public class NPCQuest : MonoBehaviour
{
    [SerializeField] private GameObject panelMision;
    [SerializeField] private float duracion = 4f;

    private Coroutine rutina;

    private void Awake()
    {
        if (panelMision != null)
            panelMision.SetActive(false);
    }

    public void Interact()
    {
        Debug.Log("Interact() llamado en: " + gameObject.name);

        if (panelMision == null)
        {
            Debug.LogWarning("panelMision NO asignado en el Inspector");
            return;
        }

        if (rutina != null) StopCoroutine(rutina);
        rutina = StartCoroutine(MostrarMision());
    }

    private IEnumerator MostrarMision()
    {
        Debug.Log("Mostrando panel...");
        panelMision.SetActive(true);

        yield return new WaitForSeconds(duracion);

        panelMision.SetActive(false);
        Debug.Log("Ocultando panel...");
        rutina = null;
    }
}


