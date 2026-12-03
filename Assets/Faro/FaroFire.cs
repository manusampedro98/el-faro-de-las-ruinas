using UnityEngine;

namespace Faro
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class FaroFire : MonoBehaviour
    {
        [SerializeField] private Sprite[] burning;
        [SerializeField] private Sprite[] cold;
        [SerializeField] private bool startsLit;
        private SpriteRenderer art;
        private float clock;
        private bool lit;

        public bool IsLit => lit;

        public void Configure(Sprite[] hotFrames, Sprite[] coldFrames, bool initiallyLit)
        {
            burning = hotFrames;
            cold = coldFrames;
            startsLit = initiallyLit;
        }

        private void Awake() => Initialize();

        private void Initialize()
        {
            if (art) return;
            art = GetComponent<SpriteRenderer>();
            lit = startsLit;
            clock = Mathf.Repeat(Mathf.Abs(transform.position.x * .91f), .59f);
            DrawFrame();
        }

        public bool SetLit(bool value)
        {
            Initialize();
            if (lit == value)
                return false;

            lit = value;
            clock = 0;
            DrawFrame();
            return true;
        }

        private void Update()
        {
            clock += Time.deltaTime;
            DrawFrame();
        }

        private void DrawFrame()
        {
            Sprite[] frames = lit ? burning : cold;
            if (frames == null || frames.Length == 0) return;
            float rate = lit ? 13 : 7;
            Sprite frame = frames[Mathf.FloorToInt(clock * rate) % frames.Length];
            if (art.sprite != frame) art.sprite = frame;
        }
    }
}
