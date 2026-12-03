
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace Faro
{
    public sealed class FaroAdventure : MonoBehaviour
    {
        public Camera view;
        public Transform player;
        public FaroMarker[] markers;
        public FaroGuardian[] guardians;
        public FaroBoss boss;
        public SpriteRenderer[] backdrop;
        public Sprite[] hearts;
        public Sprite[] keys;
        public Sprite coin;
        public Sprite emberIcon;
        public Sprite particle;
        public Sprite panelFrame;
        public Sprite buttonFrame;
        public Sprite sliderTrack;
        public Sprite sliderFill;
        public Sprite sliderKnob;
        public SpriteRenderer beaconArt;
        public Sprite litBeacon;
        public Font bodyFont;
        public Font displayFont;
        public AudioSource soundtrack;
        public AudioClip swordHit;
        public AudioClip swordMiss;
        public AudioClip pickup;
        public AudioClip ignite;
        public AudioClip buttonHover;
        public AudioClip healEmber;
        public AudioSource fx;
        public Transform start;
        public Transform[] bonfires;
        public Transform legacyPatioSpawn;

        private enum Mode { Menu, Playing, Dialogue, Paused, Lost, Won }
        private Mode mode;
        private FaroHud hud;
        private Movimiento movement;
        private PlayerHealth health;
        private PlayerInput playerInput;
        private Rigidbody2D rb;
        private SpriteRenderer playerArt;
        private float strikeAt = float.PositiveInfinity;
        private bool swingFacesLeft;
        private int collected;
        private int opened;
        private int coinMask;
        private int checkpoint;
        private int litFires;
        private int spentEmbers;
        private Vector3 safePosition;
        private int gameplayLayers;
        private Vector3 cameraVelocity;
        private Vector2 pausedVelocity;
        private FaroQuestNpc npcHint;
        private bool npcInReach;
        private FaroQuestNpc activeSpeaker;
        private string[] lines;
        private int dialogueLine;
        private string speaker;
        private Vector3 menuView = new(7.5f, 3f, -10);
        private static bool resumeOnReload;
#if FARO_SMOKE
        private const string AudioPreference = "Faro.Audio.Smoke.";
#else
        private const string AudioPreference = "Faro.Audio.";
#endif
        private const float MusicGain = .35f;
        private const float RightCameraLimit = 109f;
        private const int CoinsPerEmber = 3;
        private int Embers => Mathf.Max(0, CoinCount() / CoinsPerEmber - spentEmbers);
        private bool audioDirty;
        private float hoverReadyAt = float.NegativeInfinity;
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        private static readonly string[] KeyNames = { "azul", "verde", "roja", "dorada" };
        public static readonly Color[] KeyColors = {
            new(0.39f, 0.79f, 1f), new(0.52f, 0.91f, 0.62f), new(1f, 0.43f, 0.41f), new(1f, 0.75f, 0.31f)
        };
        private static readonly string[] ChapterNames = { "01   EL CAMINO BAJO", "02   EL ACUEDUCTO", "03   LA TORRE DEL VALLE" };

        private void Awake()
        {
            gameplayLayers = view.cullingMask;
            movement = player.GetComponent<Movimiento>();
            health = player.GetComponent<PlayerHealth>();
            rb = player.GetComponent<Rigidbody2D>();
            playerInput = player.GetComponent<PlayerInput>();
            playerArt = player.GetComponent<SpriteRenderer>();

            var eventSystem = new GameObject("Eventos de interfaz", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.transform.SetParent(transform);
            // The input module handles pointer and navigation. Confirm with the focused button below.
            eventSystem.GetComponent<InputSystemUIInputModule>().submit = null;
            MusicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AudioPreference + "Music", .60f));
            EffectsVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(AudioPreference + "Effects", 1f));
            ApplyAudioVolumes();
            hud = new FaroHud(this, bodyFont, displayFont, hearts, keys, coin, panelFrame, buttonFrame);
            health.OnHealthChanged += HealthChanged;
            movement.AttackStarted += QueueSwing;

            Time.timeScale = 1;
            var saved = FaroCheckpoint.Read();
            if (resumeOnReload && saved != null)
            {
                resumeOnReload = false;
                StartRun(saved);
                return;
            }

            resumeOnReload = false;
            player.gameObject.SetActive(false);
            view.transform.position = menuView;
            view.cullingMask = 1 << backdrop[0].gameObject.layer;
            hud.ShowMenu(saved != null);
        }

        private void OnDestroy()
        {
            if (health) health.OnHealthChanged -= HealthChanged;
            if (movement) movement.AttackStarted -= QueueSwing;
        }

        public void NewGame() => StartRun(null);

        public void ContinueGame()
        {
            var saved = FaroCheckpoint.Read();
            if (saved != null) StartRun(saved);
        }

        private void StartRun(FaroCheckpoint saved)
        {
            view.cullingMask = gameplayLayers;
            checkpoint = saved?.checkpoint ?? 0;
            litFires = (saved?.litFires ?? 0) & 3;
            collected = saved?.keys ?? 0;
            opened = saved?.gates ?? 0;
            coinMask = saved?.coins ?? 0;
            spentEmbers = saved?.spentEmbers ?? 0;
            boss.ResetEncounter(this, saved?.bossDefeated ?? false);
            safePosition = checkpoint switch
            {
                FaroCheckpoint.Third => legacyPatioSpawn.position,
                FaroCheckpoint.First or FaroCheckpoint.Second => bonfires[checkpoint - 1].position,
                _ => start.position
            };
            MovePlayer(safePosition);

            int availableCoins = 0;
            foreach (var marker in markers)
            {
                int bit = 1 << marker.index;
                switch (marker.kind)
                {
                    case FaroMarker.Kind.Key:
                        bool dropsFromGuardian = marker.index is 0 or 2;
                        marker.gameObject.SetActive(!dropsFromGuardian && (collected & bit) == 0);
                        break;
                    case FaroMarker.Kind.Gate:
                        marker.gameObject.SetActive((opened & bit) == 0);
                        break;
                    case FaroMarker.Kind.Coin:
                        availableCoins |= bit;
                        marker.gameObject.SetActive((coinMask & bit) == 0);
                        break;
                    case FaroMarker.Kind.Checkpoint:
                        marker.fire.SetLit((litFires & (1 << (marker.index - 1))) != 0);
                        break;
                }
            }
            coinMask &= availableCoins;

            foreach (var guardian in guardians)
                guardian.gameObject.SetActive(!HasKey(guardian.keyIndex));

            player.gameObject.SetActive(true);
            mode = Mode.Playing;
            health.Recover();
            hud.ShowGame();
            SetInput(true);
            UpdateHud();
            view.transform.position = CameraTarget();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (mode is Mode.Menu or Mode.Paused or Mode.Lost or Mode.Won &&
                ((kb?.enterKey.wasPressedThisFrame ?? false) || (kb?.numpadEnterKey.wasPressedThisFrame ?? false)))
            {
                var focusedControl = EventSystem.current.currentSelectedGameObject;
                if (mode == Mode.Paused && focusedControl && focusedControl.GetComponent<UnityEngine.UI.Slider>()) return;
                var selectedButton = focusedControl?.GetComponent<UnityEngine.UI.Button>();
                if (selectedButton && selectedButton.IsActive() && selectedButton.IsInteractable())
                    selectedButton.onClick.Invoke();
                else if (mode == Mode.Menu)
                {
                    if (FaroCheckpoint.Read() != null) ContinueGame();
                    else NewGame();
                }
                else ConfirmOverlay();
                return;
            }
            bool pause = kb?.escapeKey.wasPressedThisFrame ?? false;
            if (mode == Mode.Dialogue)
            {
                if (pause) CloseDialogue();
                else if (kb?.eKey.wasPressedThisFrame ?? false) StepDialogue();
                return;
            }
            if (mode == Mode.Paused)
            {
                if (pause) ConfirmOverlay();
                return;
            }
            if (mode != Mode.Playing) return;
            if (pause)
            {
                Freeze(Mode.Paused, "PARTIDA EN PAUSA", "Un alto en el camino",
                    "A/D Moverse  ·  Espacio Saltar  ·  E Interactuar\nJ Atacar  ·  Ctrl Bloquear  ·  Q Usar brasa", "Reanudar");
                return;
            }

            Vector3 position = player.position;
            npcHint = null;
            npcInReach = false;
            if (position.y < -4.1f)
            {
                health.TakeDamage(2);
                if (mode == Mode.Playing) MovePlayer(safePosition);
                return;
            }

            if (Time.time >= strikeAt) Swing();
            if (kb?.qKey.wasPressedThisFrame ?? false) UseEmber();
            foreach (var guardian in guardians)
                if (guardian.gameObject.activeSelf) guardian.Tick(this, position);
            boss.Tick(this, position);
            if (mode != Mode.Playing) return;

            FaroMarker selected = null;
            float closest = float.PositiveInfinity;
            foreach (var marker in markers)
            {
                if (!marker.gameObject.activeSelf) continue;
                if (marker.npc && marker.IsNear(position, 4.25f))
                    npcHint = marker.npc;
                if (marker.kind == FaroMarker.Kind.Key && marker.IsNear(position, .83f))
                {
                    AcquireKey(marker);
                    continue;
                }
                if (marker.kind == FaroMarker.Kind.Coin && marker.IsNear(position, .7f))
                {
                    AcquireCoin(marker);
                    continue;
                }
                if (!marker.IsNear(position, marker.kind == FaroMarker.Kind.Gate ? 1.8f : 1.65f)) continue;
                if (marker.kind is FaroMarker.Kind.Key or FaroMarker.Kind.Coin) continue;
                float distance = (marker.transform.position - position).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                selected = marker;
            }

            npcInReach = selected && selected.npc;
            hud.Prompt(selected ? PromptFor(selected) : TutorialPrompt(position.x));
            if (selected && (kb?.eKey.wasPressedThisFrame ?? false)) Interact(selected);
            UpdateHud();
        }

        private void LateUpdate()
        {
            if (mode is Mode.Playing or Mode.Dialogue)
                view.transform.position = Vector3.SmoothDamp(view.transform.position, CameraTarget(),
                    ref cameraVelocity, .23f, 35, Time.unscaledDeltaTime);
            PlaceBackdrop();
            var npc = mode == Mode.Dialogue ? activeSpeaker : mode == Mode.Playing ? npcHint : null;
            hud.TrackNpc(npc, mode == Mode.Dialogue, npcInReach);
        }

        private Vector3 CameraTarget() => new(Mathf.Clamp(player.position.x + 1.45f, 5.8f, RightCameraLimit), 2.85f +
            Mathf.Clamp(player.position.y * .24f, -.55f, .8f), -10);

        private void PlaceBackdrop()
        {
            float height = view.orthographicSize * 2;
            float width = height * view.aspect;
            Vector3 cameraPos = view.transform.position;
            for (int i = 0; i < backdrop.Length; i++)
            {
                var art = backdrop[i];
                float extra = i == 0 ? 1.02f : 1.33f;
                Vector3 size = art.sprite.bounds.size;
                float scale = Mathf.Max(width * extra / size.x, height * 1.04f / size.y);
                art.transform.localScale = Vector3.one * scale;
                float drift = i == 0 ? 0 : Mathf.Lerp(.11f, -.11f, Mathf.InverseLerp(6, RightCameraLimit, cameraPos.x));
                art.transform.position = new Vector3(cameraPos.x + width * drift, cameraPos.y, 0);
            }
        }

        private void MovePlayer(Vector3 position)
        {
            strikeAt = float.PositiveInfinity;
            player.position = position;
            rb.position = position;
            rb.linearVelocity = Vector2.zero;
            movement.SuspendInput();
            Physics2D.SyncTransforms();
        }

        private void SetInput(bool status)
        {
            if (!status)
            {
                movement.SuspendInput();
                rb.linearVelocity = Vector2.zero;
                playerInput.DeactivateInput();
                return;
            }
            playerInput.ActivateInput();
        }

        private string TutorialPrompt(float x)
        {
            if (x < 7) return "A / D  Moverse      ESPACIO  Saltar";
            if (x > 20 && x < 30 && !HasKey(0)) return "J / Clic  Espada       CTRL  Bloquear";
            return null;
        }

        private string PromptFor(FaroMarker marker) => marker.kind switch
        {
            FaroMarker.Kind.Gate => HasKey(marker.index) ? "E   Abrir la barrera" : "Necesitas la llave " + KeyNames[marker.index],
            FaroMarker.Kind.Checkpoint => marker.fire.IsLit ? "E   Descansar y guardar" : "E   Encender y guardar",
            FaroMarker.Kind.Beacon => collected == 15 && boss.Defeated ? "E   Encender el faro" : "El faro requiere las cuatro llaves",
            _ => null
        };

        private void Interact(FaroMarker marker)
        {
            switch (marker.kind)
            {
                case FaroMarker.Kind.Npc: OpenDialogue(marker); break;
                case FaroMarker.Kind.Checkpoint: SaveAt(marker); break;
                case FaroMarker.Kind.Gate:
                    if (!HasKey(marker.index)) return;
                    opened |= 1 << marker.index;
                    Burst(marker.transform.position + Vector3.up * 1.4f, KeyColors[marker.index], 21, .5f, 2.2f);
                    marker.gameObject.SetActive(false);
                    hud.Notify("Barrera abierta");
                    Play(pickup, .52f);
                    break;
                case FaroMarker.Kind.Beacon:
                    if (collected != 15 || !boss.Defeated) return;
                    beaconArt.sprite = litBeacon;
                    Burst(beaconArt.transform.position + new Vector3(.10f, 1.10f), KeyColors[3], 46, 1.15f, 5.6f);
                    FaroCheckpoint.Clear();
                    Freeze(Mode.Won, "AVENTURA COMPLETADA", "El faro vuelve a arder",
                        "El valle ya tiene una luz que seguir.\nMonedas recogidas   " + CoinCount(), "Jugar de nuevo");
                    break;
            }
        }

        private void OpenDialogue(FaroMarker marker)
        {
            int npc = marker.index;
            speaker = npc == 0 ? "IRIA  /  VIGÍA DEL VALLE" : "NUNO  /  GUARDIÁN DEL ACUEDUCTO";
            if (npc == 0)
                lines = HasKey(0) ? new[] { "Esa luz azul es la señal. Abre el arco que custodiaba el centinela." }
                    : new[] { "El faro se apagó anoche. Si cae la oscuridad, nadie encontrará el camino de vuelta.",
                        "Cruza el puente roto. El centinela de la lanza guarda la llave azul. Si alza el arma, prepara el escudo." };
            else
                lines = HasKey(1) ? new[] { "Ya tienes la llave verde. Su arco está al otro lado del canal." }
                    : new[] { "Descansa junto al fuego. Si te pierdes ahí fuera, la partida continuará desde aquí.",
                        "La llave verde brilla sobre el canal. Pasa de piedra en piedra y vuelve al camino por el otro lado." };

            mode = Mode.Dialogue;
            activeSpeaker = marker.npc;
            activeSpeaker.SetSpeaking(true);
            Time.timeScale = 0;
            pausedVelocity = rb.linearVelocity;
            SetInput(false);
            dialogueLine = -1;
            hud.Prompt(null);
            StepDialogue();
        }

        private void StepDialogue()
        {
            if (++dialogueLine >= lines.Length)
            {
                CloseDialogue();
                return;
            }
            hud.Dialogue(speaker, lines[dialogueLine], dialogueLine == lines.Length - 1);
        }

        private void CloseDialogue()
        {
            activeSpeaker.SetSpeaking(false);
            activeSpeaker = null;
            hud.Dialogue(null, null, false);
            Time.timeScale = 1;
            mode = Mode.Playing;
            SetInput(true);
            rb.linearVelocity = pausedVelocity;
        }

        private void SaveAt(FaroMarker marker)
        {
            checkpoint = marker.index;
            safePosition = bonfires[checkpoint - 1].position;
            litFires |= 1 << (checkpoint - 1);
            new FaroCheckpoint {
                checkpoint = checkpoint, keys = collected, gates = opened, coins = coinMask, litFires = litFires,
                spentEmbers = spentEmbers, bossDefeated = boss.Defeated
            }.Save();
            bool justLit = marker.fire.SetLit(true);
            if (justLit)
                Burst(marker.transform.position + Vector3.up * .32f, KeyColors[3], 18, .64f, 2.3f);
            health.Recover();
            hud.Notify("Partida guardada  ·  Vida restaurada");
            Play(ignite, justLit ? .52f : .30f);
        }

        private void HealthChanged(int value, int maximum)
        {
            if (value > 0 || mode != Mode.Playing) return;
            Freeze(Mode.Lost, "HAS CAÍDO", "La senda se oscurece",
                checkpoint == 0 ? "Puedes volver al inicio del camino." : "Tu último descanso está guardado.",
                "Reintentar");
        }

        private void Freeze(Mode next, string label, string title, string detail, string action)
        {
            mode = next;
            pausedVelocity = rb.linearVelocity;
            SetInput(false);
            hud.Prompt(null);
            hud.ShowOverlay(label, title, detail, action, next == Mode.Paused);
            Time.timeScale = next == Mode.Won ? .25f : 0;
        }

        public void ConfirmOverlay()
        {
            if (mode == Mode.Paused)
            {
                CommitAudioSettings();
                Time.timeScale = 1;
                mode = Mode.Playing;
                hud.CloseOverlay();
                SetInput(true);
                rb.linearVelocity = pausedVelocity;
                return;
            }
            Reload(mode == Mode.Lost && checkpoint > 0, true);
        }

        public void ReturnToMenu() => Reload(false, false);

        private void Reload(bool resume, bool run)
        {
            CommitAudioSettings();
            Time.timeScale = 1;
            resumeOnReload = resume;
            startNewOnReload = run && !resume;
            SceneManager.LoadScene(gameObject.scene.name);
        }

        private static bool startNewOnReload;
        private void Start()
        {
            if (startNewOnReload)
            {
                startNewOnReload = false;
                NewGame();
            }
        }

        private bool HasKey(int index) => (collected & (1 << index)) != 0;

        private void AcquireCoin(FaroMarker marker)
        {
            coinMask |= 1 << marker.index;
            marker.gameObject.SetActive(false);
            int coins = CoinCount();
            if (coins % CoinsPerEmber == 0)
            {
                hud.Notify("Brasa obtenida  ·  Q para curarte");
                Burst(marker.transform.position, KeyColors[3], 12, .48f, 2.5f);
                Play(healEmber, .56f);
            }
            else
            {
                if (coins == 1) hud.Notify("3 monedas dan una brasa curativa");
                Play(pickup, .25f);
            }
        }

        private void UseEmber()
        {
            if (Embers == 0)
            {
                hud.Notify("Una brasa cada 3 monedas");
                return;
            }
            if (!health.Heal(2))
            {
                hud.Notify("La vida ya está al máximo");
                return;
            }

            spentEmbers++;
            Burst(player.position + Vector3.up * .74f, KeyColors[1], 23, .62f, 2.6f);
            hud.Notify("Brasa usada  ·  Corazón recuperado");
            Play(healEmber, .77f);
        }

        public void DropKey(int index, Vector3 position)
        {
            foreach (var item in markers)
            {
                if (item.kind != FaroMarker.Kind.Key || item.index != index) continue;
                item.transform.position = new Vector3(position.x, position.y + .40f);
                item.gameObject.SetActive(true);
                return;
            }
        }

        private void AcquireKey(FaroMarker item)
        {
            collected |= 1 << item.index;
            item.gameObject.SetActive(false);
            Burst(item.transform.position, KeyColors[item.index], 30, .65f, 3.4f);
            hud.Pulse(item.index);
            hud.Notify("Has conseguido la llave " + KeyNames[item.index]);
            Play(pickup, .70f);
        }

        public void GuardianStrike(Vector3 position) => ReceiveStrike(position.x - player.position.x);

        public void GuardianImpact(Vector3 at, Color color, AudioClip clip, bool heavy)
        {
            Burst(at, color, heavy ? 18 : 10, heavy ? .55f : .31f, heavy ? 4.1f : 3.2f);
            Play(clip, heavy ? .47f : .31f);
        }

        public void BossStrike(float directionToSource) => ReceiveStrike(directionToSource);

        private void ReceiveStrike(float directionToSource)
        {
            if (mode != Mode.Playing) return;
            bool facingStrike = Mathf.Abs(directionToSource) < .05f || (directionToSource < 0f) == playerArt.flipX;
            if (movement.IsBlocking && facingStrike)
            {
                Burst(player.position + Vector3.up * .9f, KeyColors[0], 10, .35f, 2.4f);
                Play(swordHit, .33f);
                return;
            }
            health.TakeDamage(2);
            Burst(player.position + Vector3.up * .7f, KeyColors[2], 12, .40f, 2.5f);
        }

        private void QueueSwing()
        {
            if (mode != Mode.Playing) return;
            strikeAt = Time.time + .10f;
            swingFacesLeft = movement.FacesLeft;
        }

        private void Swing()
        {
            strikeAt = float.PositiveInfinity;
            Play(swordMiss, .45f);
            foreach (var guardian in guardians)
                if (guardian.gameObject.activeSelf && guardian.Hit(this, player.position, swingFacesLeft))
                    return;
            boss.Hit(this, player.position, swingFacesLeft);
        }

        public void HitEffect(Vector3 position) => Burst(position, KeyColors[3], 10, .22f, 6.1f);

        public void BossStarted() => hud.Notify("Ctrl para cubrirte  ·  Salta las ondas");
        public void BossPhaseChanged(int phase) => hud.Notify(phase switch {
            1 => "Vigía  ·  Barrido largo",
            2 => "Vigía  ·  Llamarada doble",
            _ => "Vigía  ·  Lluvia de brasas"
        });
        public void BossCleared() => hud.Notify("Vigía vencido  ·  El paso está abierto");
        public void BossSparks(Vector3 at, Color color, int particles) => Burst(at, color, particles, .57f, 4f);
        public void PlayBossSound(AudioClip clip, float gain) => Play(clip, gain);

        private void Play(AudioClip clip, float gain)
        {
            if (clip) fx.PlayOneShot(clip, gain);
        }

        public void PlayButtonHover()
        {
            if (Time.unscaledTime < hoverReadyAt) return;
            hoverReadyAt = Time.unscaledTime + .065f;
            Play(buttonHover, .34f);
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(AudioPreference + "Music", MusicVolume);
            audioDirty = true;
            ApplyAudioVolumes();
        }

        public void SetEffectsVolume(float value)
        {
            EffectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(AudioPreference + "Effects", EffectsVolume);
            audioDirty = true;
            ApplyAudioVolumes();
        }

        private void ApplyAudioVolumes()
        {
            soundtrack.volume = MusicVolume * MusicGain;
            fx.volume = EffectsVolume;
        }

        private void CommitAudioSettings()
        {
            if (!audioDirty) return;
            PlayerPrefs.Save();
            audioDirty = false;
        }

        private void OnApplicationQuit() => CommitAudioSettings();

        private void Burst(Vector3 at, Color color, int count, float duration, float speed)
        {
            var source = new GameObject("Destello");
            source.transform.position = at;
            var particles = source.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.loop = false;
            main.duration = duration;
            main.startLifetime = new ParticleSystem.MinMaxCurve(duration * .45f, duration);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .35f, speed);
            main.startColor = new ParticleSystem.MinMaxGradient(color, Color.Lerp(color, Color.white, .65f));
            main.startSize = new ParticleSystem.MinMaxCurve(.045f, .145f);
            main.gravityModifier = .33f;
            main.simulationSpeed = mode == Mode.Won ? 3f : 1f;
            main.stopAction = ParticleSystemStopAction.Destroy;
            var emission = particles.emission;
            emission.enabled = false;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .12f;
            var texture = particles.textureSheetAnimation;
            texture.enabled = true;
            texture.mode = ParticleSystemAnimationMode.Sprites;
            texture.AddSprite(particle);
            var renderer = source.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.sortingOrder = 20;
            particles.Play();
            particles.Emit(count);
        }

        public Material particleMaterial;

        private int CoinCount()
        {
            uint bit = (uint)coinMask;
            int total = 0;
            while (bit != 0) { bit &= bit - 1; total++; }
            return total;
        }

        private void UpdateHud()
        {
            float x = player.position.x;
            int section = x < 34 ? 0 : x < 57 ? 1 : 2;
            string objective = !HasKey(0) ? "Consigue la llave azul" : (opened & 1) == 0 ? "Abre el arco azul" :
                !HasKey(1) ? "Toma la llave verde del canal" : (opened & 2) == 0 ? "Abre el arco verde" :
                !HasKey(2) ? "Vence al guardián de la torre" : (opened & 4) == 0 ? "Abre el arco rojo" :
                !boss.Defeated ? "Vence al Vigía de la Ceniza" : !HasKey(3) ? "Recoge la llave dorada" : "Enciende el faro";
            hud.UpdateHud(health.CurrentHealth, collected, CoinCount(), Embers, ChapterNames[section], objective);
            if (x > 18.4f && x < 20.25f && player.position.y < .55f && checkpoint == 0)
                safePosition = new Vector3(19.2f, .1f);
            if (x > 55.8f && x < 56.9f && player.position.y < .55f && checkpoint < 2)
                safePosition = new Vector3(56.15f, .1f);
        }
    }
}
