
using UnityEngine;

namespace Faro
{
    public sealed class FaroMarker : MonoBehaviour
    {
        public enum Kind { Npc, Checkpoint, Gate, Key, Coin, Beacon }
        public Kind kind;
        public int index;
        public FaroFire fire;
        public FaroQuestNpc npc;
        public bool IsNear(Vector3 player, float distance)
        {
            Vector2 delta = player - transform.position;
            return Mathf.Abs(delta.x) < distance && Mathf.Abs(delta.y) < 1.75f;
        }
    }
}
