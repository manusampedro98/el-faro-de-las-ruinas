using System.Collections.Generic;
using UnityEngine;

namespace Faro
{
    public sealed class FaroBoss : MonoBehaviour
    {
        private enum State { Waiting, Tracking, Warning, Strike, Recovery, Falling, Cleared }
        private enum Attack { Wave, LongSweep, TwinFlare, FallingEmbers }

        [SerializeField, Min(4)] private int maxHealth = 12;
        public SpriteRenderer art;
        public Sprite idlePose;
        public Sprite[] walkPoses;
        public Sprite[] deathPoses;
        public Sprite warningPose;
        public Sprite strikePose;
        public Sprite hurtPose;
        public Sprite waveSprite;
        public Sprite flareSprite;
        public SpriteRenderer lifeFill;
        public Transform lifeBar;
        public GameObject entranceSeal;
        public GameObject exitSeal;
        public AudioClip warningSound;
        public AudioClip strikeSound;
        public AudioClip defeatSound;
        public Rigidbody2D body;
        public BoxCollider2D solid;

        public const float HomeX = 90.75f;
        public const float ArenaLeft = 79.90f;
        public const float ArenaRight = 101.80f;
        private const float StartAt = 81.20f;
        private const float LifeWidth = 2.58f;
        private static readonly Color Ember = new(1f, .52f, .22f);
        private static readonly Color Hot = new(1f, .29f, .27f);
        private static readonly Color LowHealth = new(1f, .43f, .31f);

        private sealed class Wave
        {
            public SpriteRenderer art;
            public float direction;
            public bool hit;
        }

        private sealed class EmberFall
        {
            public SpriteRenderer art;
            public bool hit;
        }

        private readonly List<Wave> waves = new();
        private readonly List<EmberFall> falling = new();
        private readonly List<SpriteRenderer> warnings = new();
        private readonly List<SpriteRenderer> flames = new();
        private readonly float[] targetX = new float[3];
        private State state;
        private Attack attack;
        private float clock;
        private float remaining;
        private float phaseLength;
        private float hitFlash;
        private float displayHealth;
        private float look = -1;
        private int rainIndex;
        private float walkSpeed;
        private float walkDistance;
        private float nextContactAt;
        private FaroAdventure adventure;

        public int CurrentHealth { get; private set; }
        public int MaxHealth => maxHealth;
        public int Phase { get; private set; }
        public bool IsFighting => state is State.Tracking or State.Warning or State.Strike or State.Recovery;
        public bool Defeated => state == State.Cleared;

        public void ResetEncounter(FaroAdventure owner, bool defeated)
        {
            adventure = owner;
            ClearAttack();
            transform.position = new Vector3(HomeX, 0);
            body.position = new Vector2(HomeX, 0);
            solid.enabled = !defeated;
            CurrentHealth = defeated ? 0 : maxHealth;
            displayHealth = CurrentHealth;
            clock = hitFlash = 0;
            walkDistance = walkSpeed = 0;
            nextContactAt = float.NegativeInfinity;
            Phase = 0;
            look = -1;
            state = defeated ? State.Cleared : State.Waiting;
            lifeBar.gameObject.SetActive(false);
            art.gameObject.SetActive(!defeated);
            entranceSeal.SetActive(false);
            exitSeal.SetActive(!defeated);
            Paint();
        }

        public void Tick(FaroAdventure game, Vector3 player)
        {
            float dt = Time.deltaTime;
            walkSpeed = 0;
            clock += dt;
            hitFlash = Mathf.Max(0, hitFlash - dt);
            remaining -= dt;
            if (state == State.Waiting)
            {
                if (player.x >= StartAt)
                {
                    entranceSeal.SetActive(true);
                    lifeBar.gameObject.SetActive(true);
                    SetState(State.Tracking, .95f);
                    game.BossStarted();
                }
                Paint();
                return;
            }
            if (state == State.Cleared) return;
            if (state == State.Falling)
            {
                Paint();
                if (remaining > 0) return;
                state = State.Cleared;
                art.gameObject.SetActive(false);
                lifeBar.gameObject.SetActive(false);
                entranceSeal.SetActive(false);
                exitSeal.SetActive(false);
                game.BossCleared();
                return;
            }

            TickWaves(game, player, dt);
            TickFallingEmbers(game, player, dt);
            if (state == State.Tracking)
            {
                float dx = player.x - transform.position.x;
                if (Mathf.Abs(dx) > .10f) look = Mathf.Sign(dx);
                if (remaining <= 0 && Mathf.Abs(dx) < (Phase >= 2 ? 10f : 7f))
                    Telegraph(game, player);
                else if (Mathf.Abs(dx) > 1.9f)
                    walkSpeed = look * (1.45f + Phase * .25f);
            }
            else if (state == State.Warning)
            {
                float pulse = .43f + .25f * Mathf.Cos(clock * 24);
                foreach (var warning in warnings)
                    if (warning) warning.color = new Color(1f, .47f, .22f, pulse);
                if (remaining <= 0) ResolveAttack(game, player);
            }
            else if (state == State.Strike)
            {
                if (attack == Attack.FallingEmbers) ReleaseRain();
                if (remaining <= 0)
                {
                    ClearSprites(flames);
                    ClearSprites(warnings);
                    SetState(State.Recovery, Phase >= 2 ? .89f : 1.12f);
                }
            }
            else if (state == State.Recovery && remaining <= 0)
            {
                SetState(State.Tracking, Phase >= 2 ? .40f : .56f);
            }

            displayHealth = Mathf.MoveTowards(displayHealth, CurrentHealth, dt * 13);
            Paint();
        }

        public bool Hit(FaroAdventure game, Vector3 player, bool facesLeft)
        {
            if (!IsFighting || hitFlash > .04f) return false;
            Vector3 delta = transform.position - player;
            if (Mathf.Abs(delta.x) > 2.78f || player.y < -.35f || player.y > 2.45f ||
                Mathf.Abs(delta.x) > .34f && (delta.x < 0) != facesLeft) return false;

            CurrentHealth--;
            hitFlash = .18f;
            game.HitEffect(new Vector3(transform.position.x, Mathf.Clamp(player.y + .7f, .85f, 2.45f)));
            if (CurrentHealth == 0)
            {
                ClearAttack();
                displayHealth = 0;
                solid.enabled = false;
                walkSpeed = 0;
                game.PlayBossSound(defeatSound, .63f);
                game.BossSparks(transform.position + Vector3.up * 1.40f, Ember, 33);
                SetState(State.Falling, 1.38f);
            }
            else AdvancePhase(game);
            return true;
        }

        private void AdvancePhase(FaroAdventure game)
        {
            int next = Mathf.Min(3, (maxHealth - CurrentHealth) * 4 / maxHealth);
            if (next == Phase) return;

            Phase = next;
            ClearAttack();
            SetState(State.Tracking, .15f);
            game.BossPhaseChanged(Phase);
            game.BossSparks(transform.position + Vector3.up * 1.65f, Hot, 21);
        }

        private void Telegraph(FaroAdventure game, Vector3 player)
        {
            attack = (Attack)Phase;
            float warningTime = .68f;
            switch (attack)
            {
                case Attack.Wave:
                    AddWarning(0, transform.position.x, 3.5f);
                    break;
                case Attack.LongSweep:
                    AddWarning(0, transform.position.x + look * 2.24f, 4.48f);
                    warningTime = .65f;
                    break;
                case Attack.TwinFlare:
                    float target = Mathf.Clamp(player.x, ArenaLeft + 2.65f, ArenaRight - 2.65f);
                    AddWarning(0, target, 1.50f);
                    AddWarning(1, target + look * 2.0f, 1.50f);
                    warningTime = .78f;
                    break;
                case Attack.FallingEmbers:
                    float center = Mathf.Clamp(player.x, ArenaLeft + 3.0f, ArenaRight - 3.0f);
                    AddWarning(0, center, 1.50f);
                    AddWarning(1, center - 2.3f, 1.42f);
                    AddWarning(2, center + 2.3f, 1.42f);
                    warningTime = .70f;
                    break;
            }
            game.PlayBossSound(warningSound, .47f);
            game.BossSparks(transform.position + new Vector3(look * .95f, 2.55f), Ember, 9);
            SetState(State.Warning, warningTime);
        }

        private void AddWarning(int index, float x, float width)
        {
            targetX[index] = x;
            var marker = MakeFx(waveSprite, new Vector3(x, .12f), new Vector2(width, .30f), "Aviso del Vigía");
            marker.color = new Color(1f, .47f, .22f, .50f);
            warnings.Add(marker);
        }

        private void ResolveAttack(FaroAdventure game, Vector3 player)
        {
            game.PlayBossSound(strikeSound, .66f);
            if (attack == Attack.FallingEmbers)
            {
                rainIndex = 0;
                SetState(State.Strike, .78f);
                ReleaseRain();
                return;
            }
            ClearSprites(warnings);
            SetState(State.Strike, .34f);
            if (attack == Attack.Wave)
            {
                SpawnWave(-1);
                SpawnWave(1);
                game.BossSparks(transform.position + Vector3.up * .32f, Ember, 18);
                return;
            }

            if (attack == Attack.TwinFlare)
            {
                for (int i = 0; i < 2; i++)
                {
                    float x = targetX[i];
                    flames.Add(MakeFx(flareSprite, new Vector3(x, 1.49f), new Vector2(1.38f, 2.98f), "Llamarada doble"));
                    game.BossSparks(new Vector3(x, 1.25f), Ember, 15);
                    if (Mathf.Abs(player.x - x) < .71f && player.y < 2.67f)
                        game.BossStrike(0f);
                }
                return;
            }

            var flame = MakeFx(waveSprite, new Vector3(targetX[0], .82f), new Vector2(4.75f, 1.08f), "Barrido largo");
            flames.Add(flame);
            flame.flipX = look < 0;
            game.BossSparks(new Vector3(targetX[0], 1f), Ember, 18);
            float dx = (player.x - transform.position.x) * look;
            if (dx > -.14f && dx < 4.43f && player.y < 1.45f)
                game.BossStrike(-look);
        }

        private void ReleaseRain()
        {
            float elapsed = phaseLength - remaining;
            while (rainIndex < 3 && elapsed + .001f >= rainIndex * .22f)
            {
                if (warnings[rainIndex]) Destroy(warnings[rainIndex].gameObject);
                var art = MakeFx(flareSprite, new Vector3(targetX[rainIndex], 5.85f),
                    new Vector2(.71f, 1.21f), "Brasa descendente");
                art.transform.rotation = Quaternion.Euler(0, 0, 180);
                falling.Add(new EmberFall { art = art });
                rainIndex++;
            }
        }

        private void TickFallingEmbers(FaroAdventure game, Vector3 player, float dt)
        {
            for (int i = falling.Count - 1; i >= 0; i--)
            {
                var ember = falling[i];
                Vector3 previous = ember.art.transform.position;
                Vector3 next = previous + Vector3.down * (9.1f * dt);
                if (!ember.hit && Mathf.Abs(player.x - next.x) < .66f &&
                    previous.y >= player.y + .25f && next.y <= player.y + 1.47f)
                {
                    ember.hit = true;
                    game.BossStrike(0f);
                }
                if (next.y <= .20f)
                {
                    game.BossSparks(new Vector3(next.x, .28f), Ember, 8);
                    Destroy(ember.art.gameObject);
                    falling.RemoveAt(i);
                }
                else ember.art.transform.position = next;
            }
        }

        private void SpawnWave(float direction)
        {
            var wave = new Wave { direction = direction };
            wave.art = MakeFx(waveSprite, transform.position + new Vector3(direction * .72f, .25f),
                new Vector2(1.5f, .52f), "Onda del Vigía");
            wave.art.flipX = direction < 0;
            waves.Add(wave);
        }

        private void TickWaves(FaroAdventure game, Vector3 player, float dt)
        {
            for (int i = waves.Count - 1; i >= 0; i--)
            {
                var wave = waves[i];
                Vector3 before = wave.art.transform.position;
                float x = before.x + wave.direction * 5.9f * dt;
                if (x < ArenaLeft || x > ArenaRight)
                {
                    Destroy(wave.art.gameObject);
                    waves.RemoveAt(i);
                    continue;
                }
                wave.art.transform.position = new Vector3(x, .25f + Mathf.Sin(clock * 32f + i) * .045f);
                if (!wave.hit && player.y < .84f && Mathf.Abs(player.x - x) < .72f)
                {
                    wave.hit = true;
                    game.BossStrike(-wave.direction);
                }
            }
        }

        private void Paint()
        {
            bool hurt = hitFlash > 0 && state is State.Tracking or State.Recovery;
            float phase = phaseLength > 0 ? Mathf.Clamp01(1 - remaining / phaseLength) : 0;
            bool walking = state == State.Tracking && Mathf.Abs(walkSpeed) > .05f;
            int step = Mathf.FloorToInt(walkDistance * 3.8f) % 4;
            art.sprite = state switch {
                State.Warning => idlePose,
                State.Strike => phase < .13f ? warningPose : strikePose,
                State.Falling or State.Cleared => deathPoses[phase < .25f ? 0 : phase < .62f ? 1 : 2],
                _ => hurt ? hurtPose : walking ? walkPoses[step == 3 ? 1 : step] : idlePose
            };
            art.flipX = look > 0;
            float breath = Mathf.Sin(clock * 3.4f);
            float charge = state == State.Warning ? Mathf.Sin(phase * Mathf.PI) : 0;
            float stretch = state == State.Warning ? 1f - charge * .067f :
                state == State.Strike ? .955f + phase * .045f : 1f + breath * .020f;
            if (walking || state == State.Falling) stretch = 1;
            art.transform.localScale = new Vector3(2 - stretch, stretch, 1);
            art.transform.localPosition = new Vector3(-look * (hurt ? .12f : charge * .18f), 1.67f * stretch, 0);
            art.transform.localRotation = Quaternion.identity;
            art.color = state == State.Falling ? new Color(1f, 1 - phase * .18f, 1 - phase * .25f,
                    1 - Mathf.InverseLerp(.82f, 1, phase)) :
                hitFlash > 0 ? new Color(1f, .68f, .55f) :
                state == State.Warning ? Color.Lerp(Color.white, Hot, .21f + .14f * breath) : Color.white;

            float width = LifeWidth * displayHealth / maxHealth;
            lifeFill.enabled = width > .005f;
            lifeFill.transform.localPosition = new Vector3((width - LifeWidth) * .5f, 0, 0);
            ScaleTo(lifeFill, new Vector2(width, .118f));
            lifeFill.color = Phase >= 2 ? LowHealth : new Color(.86f, .26f, .27f);
        }

        private void SetState(State next, float duration)
        {
            state = next;
            remaining = phaseLength = duration;
        }

        private void FixedUpdate()
        {
            if (state != State.Tracking || Mathf.Abs(walkSpeed) < .05f) return;
            float x = Mathf.Clamp(body.position.x + walkSpeed * Time.fixedDeltaTime, ArenaLeft + 2.7f, ArenaRight - 2.25f);
            walkDistance += Mathf.Abs(x - body.position.x);
            body.MovePosition(new Vector2(x, 0));
        }

        private void OnCollisionEnter2D(Collision2D collision) => TouchPlayer(collision);
        private void OnCollisionStay2D(Collision2D collision) => TouchPlayer(collision);

        private void TouchPlayer(Collision2D collision)
        {
            if (!IsFighting || Time.time < nextContactAt ||
                !collision.collider.TryGetComponent<PlayerHealth>(out _)) return;
            nextContactAt = Time.time + .90f;
            adventure.BossStrike(transform.position.x - adventure.player.position.x);
        }

        private SpriteRenderer MakeFx(Sprite sprite, Vector3 position, Vector2 size, string name)
        {
            var renderer = new GameObject(name).AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = art.sharedMaterial;
            renderer.sortingOrder = 12;
            renderer.transform.position = position;
            ScaleTo(renderer, size);
            return renderer;
        }

        private static void ScaleTo(SpriteRenderer renderer, Vector2 size)
        {
            Vector3 bounds = renderer.sprite.bounds.size;
            renderer.transform.localScale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
        }

        private void ClearAttack()
        {
            foreach (var wave in waves) if (wave.art) Destroy(wave.art.gameObject);
            foreach (var ember in falling) if (ember.art) Destroy(ember.art.gameObject);
            waves.Clear();
            falling.Clear();
            ClearSprites(warnings);
            ClearSprites(flames);
        }

        private static void ClearSprites(List<SpriteRenderer> sprites)
        {
            foreach (var sprite in sprites) if (sprite) Destroy(sprite.gameObject);
            sprites.Clear();
        }
    }
}
