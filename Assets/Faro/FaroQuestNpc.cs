using UnityEngine;

namespace Faro
{
    public sealed class FaroQuestNpc : MonoBehaviour
    {
        public SpriteRenderer art;
        public Sprite idlePose;
        public Sprite speakingPose;
        private bool speaking;
        private float clock;
        private float restHeight;

        public Vector3 SpeechAnchor => new(art.bounds.center.x, art.bounds.max.y + .14f, transform.position.z);

        private void Awake() => restHeight = art.transform.localPosition.y;

        public void SetSpeaking(bool value)
        {
            speaking = value;
            clock = 0;
            art.sprite = speaking ? speakingPose : idlePose;
        }

        private void Update()
        {
            clock += speaking ? Time.unscaledDeltaTime : Time.deltaTime;
            float breath = Mathf.Sin(clock * (speaking ? 5f : 2.7f)) * .016f;
            art.sprite = speaking && Mathf.Repeat(clock, 1.8f) < 1.42f ? speakingPose : idlePose;
            art.transform.localScale = new Vector3(1 - breath, 1 + breath, 1);
            art.transform.localPosition = Vector3.up * restHeight * (1 + breath);
        }
    }
}
