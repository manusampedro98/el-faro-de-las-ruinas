using System.Collections.Generic;
using UnityEngine;

public class HUDKeyList : MonoBehaviour
{
    public static HUDKeyList Instance;

    [System.Serializable]
    public class KeyHUDEntry
    {
        public string keyId;
        public GameObject hudIconPrefab;
    }

    [Header("Lista de llaves")]
    [SerializeField] private List<KeyHUDEntry> keyEntries = new List<KeyHUDEntry>();

    [Header("Dónde instanciar los iconos (si es null, usa este transform)")]
    [SerializeField] private Transform container;

    private readonly HashSet<string> ownedKeys = new HashSet<string>();
    private Dictionary<string, GameObject> map;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (container == null) container = transform;

        map = new Dictionary<string, GameObject>();
        foreach (var e in keyEntries)
        {
            if (e == null) continue;
            if (string.IsNullOrWhiteSpace(e.keyId)) continue;
            if (e.hudIconPrefab == null) continue;

            map[e.keyId] = e.hudIconPrefab;
        }
    }

    public void AddKeyToHUD(string keyId)
    {
        if (string.IsNullOrWhiteSpace(keyId)) return;
        if (ownedKeys.Contains(keyId)) return; 

        if (!map.TryGetValue(keyId, out var prefab) || prefab == null)
        {
            Debug.LogWarning($"[HUDKeyList] No hay prefab HUD asignado para keyId='{keyId}'");
            return;
        }

        Instantiate(prefab, container);
        ownedKeys.Add(keyId);
    }

    public bool HasKey(string keyId) => ownedKeys.Contains(keyId);
}
