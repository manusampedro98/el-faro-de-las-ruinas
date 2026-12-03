using UnityEngine;

namespace Faro
{
    public sealed class FaroGuardian : MonoBehaviour
    {
        public int keyIndex;
        public int life = 3;
        public Vector2 patrolLimits;
        public SpriteRenderer sprite;
        public Sprite idlePose;
        public Sprite stridePose;
        public Sprite strikePose;
        public Sprite fallenPose;
        public AudioClip weaponSound;

        private enum State { Patrolling, Warning, Strike, Recovery, Dead }
        private State state;
        private float timeLeft;
        private float direction = -1;
        private float clock;
        private float stride;
        private float recoil;
        private bool walking;

        private bool Hammer => keyIndex == 2;
        private float DetectionRange => Hammer ? 6.1f : 7.6f;
        private float TriggerRange => Hammer ? 1.93f : 2.65f;
        private float StrikeRange => Hammer ? 2.40f : 3.02f;
        private float WarningTime => Hammer ? .73f : .52f;
        private Color Accent => Hammer ? new Color(1f, .52f, .34f) : new Color(.57f, .93f, 1f);

        public void Tick(FaroAdventure game, Vector3 player)
        {
            float dt = Time.deltaTime;
            timeLeft -= dt;
            clock += dt;
            recoil = Mathf.Max(0, recoil - dt);
            walking = false;
            float dx = player.x - transform.position.x;
            bool sameHeight = player.y is > -.65f and < 1.25f;

            switch (state)
            {
                case State.Dead:
                    if (timeLeft <= 0) gameObject.SetActive(false);
                    break;
                case State.Warning:
                    if (timeLeft > 0) break;
                    state = State.Strike;
                    timeLeft = .24f;
                    game.GuardianImpact(transform.position + new Vector3(direction * 1.28f, Hammer ? .36f : .84f),
                        Accent, weaponSound, Hammer);
                    if (sameHeight && dx * direction >= -.23f && dx * direction <= StrikeRange)
                        game.GuardianStrike(transform.position);
                    break;
                case State.Strike:
                    if (timeLeft > 0) break;
                    state = State.Recovery;
                    timeLeft = Hammer ? 1.02f : .80f;
                    break;
                case State.Recovery:
                    if (timeLeft <= 0) state = State.Patrolling;
                    break;
                case State.Patrolling:
                    Patrol(dt, sameHeight, dx);
                    break;
            }
            Paint();
        }

        private void Patrol(float dt, bool sameHeight, float dx)
        {
            if (sameHeight && Mathf.Abs(dx) <= TriggerRange)
            {
                direction = dx < 0 ? -1 : 1;
                state = State.Warning;
                timeLeft = WarningTime;
                stride = 0;
                return;
            }

            bool track = sameHeight && Mathf.Abs(dx) < DetectionRange;
            if (track) direction = dx < 0 ? -1 : 1;
            else if (transform.position.x >= patrolLimits.y - .03f) direction = -1;
            else if (transform.position.x <= patrolLimits.x + .03f) direction = 1;
            float speed = Hammer ? 1.31f : 1.87f;
            float x = Mathf.Clamp(transform.position.x + dt * direction * (track ? speed : .69f), patrolLimits.x, patrolLimits.y);
            walking = Mathf.Abs(x - transform.position.x) > .001f;
            stride += Mathf.Abs(x - transform.position.x) * (Hammer ? 1.7f : 2.1f);
            transform.position = new Vector3(x, transform.position.y);
        }

        public bool Hit(FaroAdventure game, Vector3 player, bool facesLeft)
        {
            float dx = transform.position.x - player.x;
            if (state == State.Dead || Mathf.Abs(dx) > 2.50f || Mathf.Abs(transform.position.y - player.y) > 1.75f ||
                Mathf.Abs(dx) > .25f && (dx < 0) != facesLeft) return false;

            recoil = .18f;
            life--;
            transform.position += Vector3.right * (facesLeft ? -.20f : .20f);
            game.HitEffect(transform.position + Vector3.up * .74f);
            if (life > 0)
            {
                state = State.Recovery;
                timeLeft = .42f;
            }
            else
            {
                state = State.Dead;
                timeLeft = .88f;
                game.DropKey(keyIndex, transform.position);
            }
            Paint();
            return true;
        }

        private void Paint()
        {
            if (!gameObject.activeSelf) return;
            bool collapsing = state == State.Dead && timeLeft > .63f;
            sprite.sprite = state switch {
                State.Dead => collapsing ? idlePose : fallenPose,
                State.Strike => strikePose,
                State.Patrolling => walking && Mathf.Repeat(stride, 1) < .57f ? stridePose : idlePose,
                _ => idlePose
            };
            sprite.flipX = direction > 0;
            float charge = state == State.Warning ? Mathf.Sin(Mathf.Clamp01(1 - timeLeft / WarningTime) * Mathf.PI) : 0;
            float lean = collapsing ? -direction * Mathf.Clamp01((.88f - timeLeft) / .25f) * 45f :
                state == State.Patrolling ? Mathf.Sin(stride * Mathf.PI * 2f) * 2.1f : 0;
            float bob = state == State.Patrolling ? Mathf.Abs(Mathf.Sin(stride * Mathf.PI)) * .062f :
                state == State.Dead ? 0 : Mathf.Sin(clock * 4f) * .022f;
            float squash = 1 - charge * (Hammer ? .071f : .042f);
            sprite.transform.localScale = new Vector3(2 - squash, squash, 1);
            float shift = state == State.Strike ? .16f : -charge * .12f;
            sprite.transform.localPosition = new Vector3(direction * shift,
                .975f * squash + bob - (collapsing ? (.88f - timeLeft) * 1.20f : 0));
            sprite.transform.localRotation = Quaternion.Euler(0, 0, lean);
            sprite.color = recoil > 0 && state != State.Dead ? new Color(1f, .62f, .47f) : state == State.Warning
                ? Color.Lerp(Color.white, Accent, .33f + .27f * Mathf.Cos(clock * 23f)) :
                state == State.Dead ? new Color(1, .84f, .74f, Mathf.Clamp01(timeLeft / .30f)) : Color.white;
        }
    }
}
