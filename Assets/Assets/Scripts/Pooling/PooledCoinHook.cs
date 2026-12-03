using UnityEngine;

public class PooledCoinHook : MonoBehaviour
{
    private CoinSpawner owner;

    public void SetOwner(CoinSpawner spawner)
    {
        owner = spawner;
    }

    private void OnDisable()
    {
        if (owner != null)
            owner.NotifyCoinReturned();
    }
}
