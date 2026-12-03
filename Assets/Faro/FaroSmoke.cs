#if FARO_SMOKE

using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Faro
{
    internal sealed class FaroSmoke : MonoBehaviour
    {
        private FaroAdventure game;
        private Keyboard keyboard;
        private string folder;
        private string stage;
        private bool done;
        private Key[] held = Array.Empty<Key>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetTestSlot()
        {
            var args = Environment.GetCommandLineArgs();
            if (args.Any(a => a.StartsWith("-faro-smoke=")) && !args.Contains("-faro-resume"))
            {
                FaroCheckpoint.Clear();
                PlayerPrefs.DeleteKey("Faro.Audio.Smoke.Music");
                PlayerPrefs.DeleteKey("Faro.Audio.Smoke.Effects");
                PlayerPrefs.Save();
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void MaybeRun()
        {
            string arg = Environment.GetCommandLineArgs().FirstOrDefault(a => a.StartsWith("-faro-smoke="));
            if (arg == null || FindAnyObjectByType<FaroSmoke>()) return;
            var instance = new GameObject("Prueba de integración").AddComponent<FaroSmoke>();
            DontDestroyOnLoad(instance);
            instance.folder = arg.Substring("-faro-smoke=".Length);
        }

        private IEnumerator Start()
        {
            stage = "arranque";
            Directory.CreateDirectory(folder);
            Application.logMessageReceived += ReportException;
            game = FindAnyObjectByType<FaroAdventure>();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            Time.captureFramerate = 60;
            bool resume = Environment.GetCommandLineArgs().Contains("-faro-resume");
            if (!resume) Screen.SetResolution(1280, 720, false);
            yield return new WaitForSecondsRealtime(.8f);
            yield return Frame(resume ? "07-menu-continuar" : "01-menu");
            var sequence = resume ? Finish() : Begin();
            while (!done)
            {
                object current;
                try
                {
                    if (!sequence.MoveNext()) break;
                    current = sequence.Current;
                }
                catch (Exception e)
                {
                    Fail(e.Message);
                    break;
                }
                yield return current;
            }
        }

        private IEnumerator Begin()
        {
            Stage("nueva partida");
            Require(game.backdrop.All(layer => game.view.cullingMask == (1 << layer.gameObject.layer)) &&
                (game.view.cullingMask & (1 << GameObject.Find("Iria").layer)) == 0,
                "La cámara del menú sigue dibujando personajes u objetos del mapa.");
            Require(!FindObjectsByType<Text>(FindObjectsSortMode.None).Any(label =>
                label.text.StartsWith("AVENTURA 2D") || label.text.StartsWith("INTRO")),
                "La portada conserva los rótulos retirados.");
            var startButton = GameObject.Find("Nueva partida").GetComponent<Button>();
            Require(startButton.GetComponent<Image>().sprite == game.buttonFrame,
                "El botón del menú principal no usa el marco nuevo.");
            yield return VerifyHover(startButton);
            yield return Tap(Key.Enter);
            yield return WaitUntilState("Playing", "El menú no entró en partida con Intro.");
            Require(Pos.x < 3, "La partida debe empezar al inicio del camino.");
            yield return VerifyPlayerActions();
            Require(!GameObject.Find("Estandarte") && !FindObjectsByType<UnityEngine.UI.Text>(FindObjectsSortMode.None)
                .Any(text => text.text == "VITALIDAD"), "Aún aparecen banderas o el rótulo de vitalidad.");
            var torch = GameObject.Find("Antorcha").GetComponent<SpriteRenderer>();
            Require(torch.transform.parent.name == "Columna de piedra" &&
                GameObject.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)
                    .Count(renderer => renderer.gameObject.name.StartsWith("Faro de llegada")) == 1 &&
                !GameObject.Find("Faro al fondo del valle"), "Faltan las columnas o sigue apareciendo el faro inicial.");
            var keys = KeyIcons();
            Require(keys.Length == 4 && keys.All(key => key.rectTransform.sizeDelta == keys[0].rectTransform.sizeDelta
                && key.sprite.rect.size == new Vector2(96, 64) && key.rectTransform.localScale == Vector3.one && key.color.a < .5f),
                "Las cuatro llaves no tienen el mismo tamaño o no arrancan atenuadas.");
            Require(((RectTransform)GameObject.Find("Misión").transform).sizeDelta == new Vector2(268, 83),
                "La misión sigue usando las dimensiones anteriores.");
            Require(!GameObject.Find("Misión").transform.Find("Panel") &&
                !GameObject.Find("Vida y monedas").transform.Find("Panel"),
                "El HUD conserva barras de separación.");
            var coins = game.markers.Where(marker => marker.kind == FaroMarker.Kind.Coin).ToArray();
            var fires = game.markers.Where(marker => marker.kind == FaroMarker.Kind.Checkpoint).ToArray();
            Require(coins.Length == 10 && fires.Length == 2 && coins.All(coin => fires.All(fire =>
                Mathf.Abs(coin.transform.position.x - fire.transform.position.x) > 1.5f)),
                "La cantidad de monedas o su separación respecto a las fogatas es incorrecta.");
            Require(game.guardians[0].idlePose.name.StartsWith("CentinelaAzul") &&
                game.guardians[1].idlePose.name.StartsWith("CentinelaRojo"), "No se aplicaron los nuevos enemigos.");
            var firstFlame = torch.sprite;
            yield return Delay(.23f);
            Require(torch.sprite != firstFlame, "La antorcha conserva el mismo fotograma.");
            Require(game.panelFrame && game.panelFrame.border.x == 20, "El marco no se importó con bordes para escalar.");
            yield return WalkTo(4.29f);
            Stage("diálogo con Iria");
            var iria = GameObject.Find("Iria").GetComponent<FaroQuestNpc>();
            VerifyNpcHint(iria);
            yield return Tap(Key.E);
            yield return WaitUntilState("Dialogue", "Iria no abrió el diálogo con E.");
            Require(iria.art.sprite == iria.speakingPose, "Iria no adoptó su gesto de diálogo.");
            VerifySpeechBubble(iria, "IRIA", "Continuar");
            yield return Frame("02-dialogo");
            yield return Tap(Key.E);
            Require(Mode() == "Dialogue", "Falta la segunda intervención de Iria.");
            VerifySpeechBubble(iria, "IRIA", "Cerrar");
            yield return Tap(Key.E);
            Require(Mode() == "Playing", "El diálogo no devolvió el control.");
            Require(iria.art.sprite == iria.idlePose, "Iria no volvió al reposo.");
            Require(!GameObject.Find("Bocadillo"), "El bocadillo quedó abierto después de cerrar el diálogo.");
            VerifyNpcHint(iria);

            Stage("pausa y caída recuperable");
            yield return Tap(Key.Escape);
            Require(Mode() == "Paused", "Esc no abrió la pausa.");
            yield return Frame("03-pausa");
            var resumeButton = EventSystem.current.currentSelectedGameObject.GetComponent<Button>();
            yield return VerifyHover(resumeButton);
            yield return Tap(Key.UpArrow);
            var slider = EventSystem.current.currentSelectedGameObject?.GetComponent<Slider>();
            Require(slider != null, "Los controles de sonido no reciben el foco desde el botón Reanudar.");
            if (done) yield break;
            float previous = slider.value;
            yield return Tap(Key.LeftArrow);
            Require(slider.value < previous, "Las flechas no mueven el control de sonido.");
            yield return Tap(Key.Enter);
            Require(Mode() == "Paused", "Intro cerró la pausa desde un control de sonido.");
            var musicSlider = GameObject.Find("Música").GetComponent<Slider>();
            var effectSlider = GameObject.Find("Efectos").GetComponent<Slider>();
            SetSliderByPointer(musicSlider, .42f);
            SetSliderByPointer(effectSlider, .65f);
            Require(Mathf.Abs(game.soundtrack.volume - .147f) < .002f && Mathf.Abs(game.fx.volume - .65f) < .002f,
                "Los controles no cambiaron el volumen de la música y los efectos por separado.");
            Require(SliderAligned(musicSlider) && SliderAligned(effectSlider),
                "El riel, relleno e indicador de volumen no están centrados.");
            yield return Frame("03-sonido-ajustado");
            yield return Tap(Key.Escape);
            Require(Mode() == "Playing", "Esc no cerró la pausa.");
            yield return WalkTo(13.9f);
            yield return Delay(1.05f);
            Require(Pos.x < 4 && game.player.GetComponent<PlayerHealth>().CurrentHealth == 8,
                "La caída debe restar un corazón y devolver al inicio, posición " + Pos);

            Stage("puente roto");
            yield return WalkTo(12.05f);
            yield return JumpTo(15.82f);
            Require(Pos.y >= .63f, "El salto no aterrizó en la plataforma del puente.");
            yield return Frame("04-puente-roto");
            yield return JumpTo(20.05f);
            Require(Pos.x > 18.3f && Pos.y > -.15f, "El salto debe llevar al otro lado del puente, posición " + Pos);
            yield return WalkTo(19.52f);
            Require(GameObject.Find("Brasas") && game.player.GetComponent<PlayerHealth>().CurrentHealth == 8,
                "Las primeras tres monedas no dieron una brasa curativa.");
            yield return Tap(Key.Q);
            Require(game.player.GetComponent<PlayerHealth>().CurrentHealth == 10 && Bits("spentEmbers") == 1,
                "Usar una brasa no restauró un corazón.");

            Stage("barrera cerrada y bloqueo");
            yield return WalkTo(33.05f);
            yield return Tap(Key.E);
            Require(Bits("opened") == 0, "El arco azul se abrió sin llave.");
            Set(Key.D, Key.Space);
            yield return Delay(.20f);
            Require(Pos.y > .50f, "El jugador no inició el salto contra la puerta.");
            Set(Key.D);
            yield return Delay(1.25f);
            Require(Pos.y < .13f && Pos.x < 34, "El jugador quedó suspendido contra el arco azul.");
            Set();
            yield return Delay(.09f);
            yield return WalkTo(guardianX() + 2.25f);
            int hp = game.player.GetComponent<PlayerHealth>().CurrentHealth;
            Set(Key.LeftCtrl);
            yield return Delay(1.6f);
            Require(game.player.GetComponent<Movimiento>().IsBlocking && game.player.GetComponent<PlayerHealth>().CurrentHealth == hp,
                "El bloqueo frontal no protegió al jugador.");
            Set();
            yield return Delay(.18f);
            yield return WalkTo(21.6f);
            Stage("combate azul");
            yield return Fight(0, 3);
            Require((Bits("collected") & 1) != 0, "Falta la llave azul.");
            Require(keys[0].color.a == 1f && keys.Skip(1).All(key => key.color.a < .5f) &&
                keys.All(key => key.rectTransform.localScale == Vector3.one),
                "Al recoger la llave no se iluminó su icono o cambió el tamaño.");
            yield return WalkTo(33.05f);
            yield return Tap(Key.E);
            Require((Bits("opened") & 1) != 0, "El arco azul no se abrió.");
            yield return WalkTo(39.15f);
            Stage("diálogo con Nuno");
            var nuno = GameObject.Find("Nuno").GetComponent<FaroQuestNpc>();
            VerifyNpcHint(nuno);
            yield return Tap(Key.E);
            Require(Mode() == "Dialogue", "Nuno no abrió el diálogo.");
            Require(nuno.art.sprite == nuno.speakingPose, "Nuno no adoptó su gesto de diálogo.");
            VerifySpeechBubble(nuno, "NUNO", "Continuar");
            yield return Frame("05-nuno");
            yield return Tap(Key.E);
            VerifySpeechBubble(nuno, "NUNO", "Cerrar");
            yield return Tap(Key.E);
            yield return WalkTo(42.0f);
            Stage("guardar en la fogata del acueducto");
            var fire = Campfire(1);
            var fireArt = fire.GetComponent<SpriteRenderer>();
            Require(!fire.IsLit && !Campfire(2).IsLit && fireArt.sprite.name.Contains("Ceniza"),
                "Las fogatas deben empezar apagadas.");
            yield return Frame("06-fogata-apagada");
            yield return Tap(Key.E);
            Require(fire.IsLit && fireArt.sprite.name.Contains("Fuego") && game.ignite && game.fx.isPlaying,
                "La primera fogata no se encendió o no reprodujo el audio de encendido.");
            var frame = fireArt.sprite;
            yield return Delay(.19f);
            Require(fireArt.sprite != frame, "La fogata encendida conserva el mismo fotograma.");
            var slot = FaroCheckpoint.Read();
            Require(slot != null && slot.checkpoint == 1 && slot.keys == 1 && slot.gates == 1 && slot.coins > 0
                && slot.litFires == 1 && slot.spentEmbers == 1,
                "El archivo de guardado no contiene el progreso anterior a la fogata.");
            Require(game.player.GetComponent<PlayerHealth>().CurrentHealth == 10, "La fogata no recuperó la vitalidad.");
            yield return Frame("06-fogata");
            slot.coins |= (1 << 5) | (1 << 8) | (1 << 12);
            slot.Save();
            Complete("Primer tramo y guardado. Cierre del ejecutable.");
        }

        private IEnumerator Finish()
        {
            Stage("recargar partida al volver a abrir el ejecutable");
            yield return Tap(Key.Enter);
            yield return WaitUntilState("Playing", "Continuar no cargó la partida.");
            Require(Mathf.Abs(Pos.x - 43.1f) < .6f && Bits("collected") == 1 && Bits("opened") == 1,
                "Continuar no restauró posición, llave y arco.");
            Require(Bits("coinMask") != 0, "Continuar perdió las monedas.");
            Require((Bits("coinMask") & ((1 << 5) | (1 << 8) | (1 << 12))) == 0,
                "La partida antigua todavía cuenta monedas retiradas.");
            Require(Bits("spentEmbers") == 1, "Continuar devolvió una brasa que ya se había usado.");
            Require(Mathf.Abs(game.MusicVolume - .42f) < .002f && Mathf.Abs(game.EffectsVolume - .65f) < .002f,
                "El juego no conservó la configuración de sonido tras cerrarse.");
            Require(Campfire(1).IsLit && !Campfire(2).IsLit, "Continuar alteró el estado de las fogatas.");
            Stage("caída al entrar al canal");
            yield return VerifyCanalFall(46.95f);
            yield return Tap(Key.E);

            Stage("caída entre la última plataforma y la orilla");
            yield return CrossCanalPlatforms();
            yield return VerifyCanalFall(57.95f);
            yield return Tap(Key.E);

            Stage("canal y llave verde");
            yield return CrossCanalPlatforms();
            Require((Bits("collected") & 2) != 0, "Falta la llave verde, posición " + Pos);
            Stage("bajada y colisión ante el arco verde");
            yield return JumpTo(59.43f);
            var animator = game.player.GetComponent<Animator>();
            Require(Pos.y < .13f && animator.GetBool("onGround"),
                "La bajada desde la plataforma no terminó antes de llegar al arco verde. Posición " + Pos);
            Set(Key.D);
            yield return Delay(1.05f);
            var greenGate = game.markers.Single(marker => marker.kind == FaroMarker.Kind.Gate && marker.index == 1);
            Require(Pos.x < greenGate.transform.position.x && Pos.y < .13f && animator.GetBool("onGround")
                && animator.GetCurrentAnimatorStateInfo(0).shortNameHash != Animator.StringToHash("Fall"),
                "Caminar contra el arco verde deja al personaje en el aire. Posición " + Pos);
            yield return Frame("08-arco-verde");
            Set();
            yield return Tap(Key.E);
            Require((Bits("opened") & 2) != 0, "El arco verde no se abrió, posición " + Pos);
            yield return WalkTo(61.82f);
            yield return Tap(Key.E);
            Require(FaroCheckpoint.Read()?.checkpoint == 2, "La segunda fogata no se activó.");
            Require(Campfire(2).IsLit && FaroCheckpoint.Read()?.litFires == 3, "Falta el estado de la segunda fogata.");

            Stage("derrota y reintento");
            Set(Key.D);
            yield return Delay(15f, () => Mode() == "Lost" || Pos.x > 68.2f);
            Set();
            yield return Delay(16f, () => Mode() == "Lost");
            Require(Mode() == "Lost", "El guardián no provocó una derrota, posición " + Pos);
            yield return Frame("08-derrota");
            yield return Tap(Key.Enter);
            yield return Delay(1.5f, () => FindAnyObjectByType<FaroAdventure>() != game && FindAnyObjectByType<FaroAdventure>() != null);
            game = FindAnyObjectByType<FaroAdventure>();
            yield return WaitUntilState("Playing", "Reintentar no abrió la segunda fogata.");
            Require(Mathf.Abs(Pos.x - 61.8f) < .7f && Bits("collected") == 3 && Bits("opened") == 3,
                "Se perdió el progreso del segundo descanso al reintentar.");
            Require(Campfire(1).IsLit && Campfire(2).IsLit, "Se apagaron las fogatas guardadas al reintentar.");

            Stage("combate rojo y último arco");
            yield return Fight(2, 4);
            Require((Bits("collected") & 4) != 0, "Falta la llave roja.");
            Require(KeyIcons()[2].color.a == 1f && KeyIcons()[2].sprite.rect.size == KeyIcons()[0].sprite.rect.size,
                "La llave roja no se iluminó o tiene un área distinta de la azul.");
            yield return Frame("08-llave-roja");
            yield return WalkTo(74.48f);
            yield return Tap(Key.E);
            Require(game.bonfires.Length == 2 && FaroCheckpoint.Read()?.checkpoint == 2 && (Bits("opened") & 4) == 0,
                "El antiguo emplazamiento de la fogata del patio sigue funcionando como punto de guardado.");
            yield return WalkTo(76.75f);
            yield return Tap(Key.E);
            Require((Bits("opened") & 4) != 0, "El arco rojo no se abrió.");
            Stage("plataformas del patio del Vigía");
            Require(GameObject.Find("Patio del Vigía").GetComponentsInChildren<PlatformEffector2D>().Length == 3,
                "Faltan las tres plataformas del patio.");
            yield return WalkTo(81.60f);
            yield return VerifyBossContact();
            yield return WalkTo(80.94f);
            yield return JumpTo(82.87f);
            Require(Pos.y >= 1.65f, "El personaje no pudo subir a la primera plataforma.");
            yield return JumpTo(88.12f);
            Require(Pos.y >= 2.0f, "El personaje no alcanzó la plataforma central.");
            Require(game.boss.IsFighting && game.boss.lifeBar.gameObject.activeSelf &&
                game.boss.entranceSeal.activeSelf && game.boss.exitSeal.activeSelf,
                "No se activó el combate o falta la barra de vida sobre el Vigía.");
            yield return Frame("08-vigia");
            yield return FightBoss();
            Require(game.boss.Defeated && !game.boss.exitSeal.activeSelf && !game.boss.entranceSeal.activeSelf,
                "Vencer al Vigía no abrió los dos sellos.");
            yield return WalkTo(104.7f);
            Require(Pos.y > -.14f && Pos.y < .28f, "El suelo de la arena no permitió cruzar a pie.");
            Stage("llave dorada y victoria");
            yield return WalkTo(106.4f);
            yield return JumpTo(109.57f);
            Require((Bits("collected") & 8) != 0, "Falta la llave dorada, posición " + Pos);
            yield return WalkTo(112.91f);
            yield return Frame("09-faro");
            yield return Tap(Key.E);
            Require(Mode() == "Won" && FaroCheckpoint.Read() == null, "El faro no cerró la aventura.");
            yield return Frame("10-victoria");
            Stage("guardado anterior en el patio");
            new FaroCheckpoint { checkpoint = FaroCheckpoint.Third, keys = 7, gates = 3, litFires = 7 }.Save();
            game.ContinueGame();
            Require(Mode() == "Playing" && Mathf.Abs(Pos.x - 74.45f) < .15f && Bits("collected") == 7
                && Bits("opened") == 3 && Campfire(1).IsLit && Campfire(2).IsLit,
                "Continuar desde un guardado antiguo del patio perdió la posición o el progreso.");
            FaroCheckpoint.Clear();
            yield return VerifyBossShield();
            Complete("Continuación desde disco, ruta completa, derrota, reintento, victoria y bloqueo del Vigía.");
        }

        private IEnumerator CrossCanalPlatforms()
        {
            yield return WalkTo(45.38f);
            yield return JumpTo(48.66f);
            Require(Pos.y >= .64f, "No aterrizó en la primera plataforma del canal.");
            yield return JumpTo(51.96f);
            Require(Pos.y >= 1.09f, "No aterrizó en la plataforma central del canal.");
            yield return JumpTo(55.83f);
            Require(Pos.y >= .54f, "No aterrizó en la tercera plataforma del canal.");
        }

        private IEnumerator VerifyCanalFall(float gapCenter)
        {
            var health = game.player.GetComponent<PlayerHealth>();
            int before = health.CurrentHealth;
            yield return WalkTo(gapCenter);
            yield return Delay(1.30f, () => Mathf.Abs(Pos.x - 43.1f) < .45f);
            Require(Mode() == "Playing" && Mathf.Abs(Pos.x - 43.1f) < .45f && health.CurrentHealth == before - 2,
                "La caída al vacío en x=" + gapCenter + " no devolvió al acueducto con un corazón menos. Posición " + Pos);
        }

        private void VerifyNpcHint(FaroQuestNpc npc)
        {
            var hint = GameObject.Find("Hablar con NPC");
            Require(hint && hint.GetComponentsInChildren<Text>().Any(label => label.text == "Hablar")
                && hint.GetComponent<CanvasGroup>().alpha == 1f,
                "Falta el aviso de interacción con " + npc.name);
            if (!hint) return;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, hint.transform.position);
            Vector3 head = game.view.WorldToScreenPoint(npc.SpeechAnchor);
            Require(Mathf.Abs(point.x - head.x) < 3f && point.y >= head.y,
                "El aviso no está encima de " + npc.name);
        }

        private void VerifySpeechBubble(FaroQuestNpc npc, string name, string action)
        {
            var bubble = GameObject.Find("Bocadillo");
            Require(bubble && bubble.GetComponent<Image>().sprite == game.panelFrame
                && !GameObject.Find("Hablar con NPC"), "Falta el marco del bocadillo o el aviso quedó duplicado.");
            if (!bubble) return;
            var labels = bubble.GetComponentsInChildren<Text>();
            Canvas.ForceUpdateCanvases();
            Require(labels.Length == 3 && labels[0].text.StartsWith(name) && labels[2].text.EndsWith(action)
                && labels[1].preferredHeight <= labels[1].rectTransform.rect.height,
                "El texto o el control para continuar no caben dentro del bocadillo de " + npc.name);
            var tail = (RectTransform)GameObject.Find("Cola del bocadillo").transform;
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, tail.TransformPoint(0, tail.rect.yMin, 0));
            Vector3 head = game.view.WorldToScreenPoint(npc.SpeechAnchor);
            Require(Mathf.Abs(point.x - head.x) < 3f && Mathf.Abs(point.y - head.y) < 3f,
                "La cola del bocadillo no apunta al NPC que habla.");
        }

        private IEnumerator VerifyBossShield()
        {
            Stage("bloqueo del Vigía");
            var health = game.player.GetComponent<PlayerHealth>();
            var move = game.player.GetComponent<Movimiento>();
            var art = game.player.GetComponent<SpriteRenderer>();
            Set(Key.D);
            yield return Delay(.06f);
            Set(Key.LeftCtrl);
            yield return Delay(.12f);
            Require(move.IsBlocking && !art.flipX, "El escudo no se levantó mirando a la derecha.");
            int hp = health.CurrentHealth;
            game.BossStrike(1f);
            game.BossStrike(0f);
            Require(health.CurrentHealth == hp, "El golpe frontal o el vertical traspasó el escudo.");
            game.BossStrike(-1f);
            Require(health.CurrentHealth == hp - 2, "Un golpe por la espalda fue bloqueado.");
            health.Recover();
            Set();
            yield return Delay(.12f);
            game.BossStrike(0f);
            Require(health.CurrentHealth == hp - 2, "El golpe vertical sin escudo no hizo daño.");
        }

        private IEnumerator VerifyPlayerActions()
        {
            Stage("espadazo único y salto");
            var playerAnimator = game.player.GetComponent<Animator>();
            var swing = playerAnimator.runtimeAnimatorController.animationClips.Single(clip => clip.name == "Espadazo");
            Require(swing.length <= .36f && swing.events.Length == 0, "El espadazo conserva duración o eventos antiguos.");

            var body = game.player.GetComponent<Rigidbody2D>();
            var movement = game.player.GetComponent<Movimiento>();
            int attackHash = Animator.StringToHash("Attack");
            int triggers = 0;
            void CountSwing() => triggers++;
            movement.AttackStarted += CountSwing;
            yield return Delay(.10f);
            float startY = body.position.y;
            float apex = startY;
            float startTime = Time.time;
            Set(Key.Space);
            yield return Delay(.08f);
            Set();
            yield return Delay(.06f);
            bool sawSwing = false;
            Set(Key.J);
            yield return Delay(.18f, () => {
                sawSwing |= playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash == attackHash;
                return false;
            });
            Set();
            yield return Delay(1f, () => {
                apex = Mathf.Max(apex, body.position.y);
                return playerAnimator.GetBool("onGround");
            });
            float rise = apex - startY;
            float duration = Time.time - startTime;
            movement.AttackStarted -= CountSwing;
            Debug.Log($"Salto vertical: altura {rise:F2}, duración {duration:F2} s, pulsaciones de ataque {triggers}");
            Require(sawSwing && triggers == 1, "El espadazo en el aire no se mostró una sola vez. Pulsaciones registradas: " + triggers);
            Require(rise > 1.86f && rise < 2.02f && duration < .94f && playerAnimator.GetBool("onGround"),
                "El salto no alcanza la altura o el tiempo de caída previstos.");

            Set(Key.LeftCtrl);
            yield return Delay(.34f);
            Set();
            bool accidentalSwing = false;
            yield return Delay(.45f, () => accidentalSwing = playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash == attackHash);
            Require(!accidentalSwing && playerAnimator.GetCurrentAnimatorStateInfo(0).shortNameHash == Animator.StringToHash("Idle"),
                "Soltar el bloqueo muestra un espadazo o deja atascada la animación.");
        }

        private IEnumerator FightBoss()
        {
            Stage("combate contra el Vigía");
            int strikes = 0;
            int observedPhase = 0;
            bool sawAttack = false;
            for (int attempt = 0; attempt < 21 && game.boss.IsFighting && !done; attempt++)
            {
                if (game.player.GetComponent<PlayerHealth>().CurrentHealth <= 8 && GameObject.Find("Brasas"))
                    yield return Tap(Key.Q);

                float difference = game.boss.transform.position.x - Pos.x;
                if (Mathf.Abs(difference) > 2.3f)
                    yield return WalkTo(game.boss.transform.position.x - Mathf.Sign(difference) * 1.7f);
                difference = game.boss.transform.position.x - Pos.x;
                Set(difference < 0 ? Key.A : Key.D);
                yield return Delay(.035f);
                Set();
                yield return Delay(.045f);
                int before = game.boss.CurrentHealth;
                yield return Tap(Key.J);
                yield return Delay(.16f, () => game.boss.art.sprite == game.boss.strikePose);
                Require(before - game.boss.CurrentHealth <= 1, "Un solo espadazo dañó al Vigía más de una vez.");
                if (game.boss.CurrentHealth < before) strikes++;
                if (game.boss.Phase > observedPhase)
                {
                    observedPhase = game.boss.Phase;
                    Require(game.boss.CurrentHealth == game.boss.MaxHealth - observedPhase * 3,
                        "El cambio de ataque no ocurrió al quitarle otro 25 % de vida.");
                    string visual = observedPhase switch {
                        1 => "Barrido largo", 2 => "Llamarada doble", _ => "Brasa descendente"
                    };
                    Debug.Log("FARO SMOKE: " + observedPhase * 25 + "% de daño, " + visual);
                    yield return Delay(1.45f, () => GameObject.Find(visual));
                    Require(GameObject.Find(visual) && game.boss.art.transform.localRotation == Quaternion.identity,
                        "La fase no lanzó su ataque propio o el Vigía se inclinó.");
                    if (done) yield break;
                    yield return Frame("08-vigia-fase-" + observedPhase);
                }
                if (!sawAttack && game.boss.art.sprite == game.boss.strikePose)
                {
                    sawAttack = true;
                    yield return Frame("08-vigia-ataca");
                }
                yield return Delay(.29f);
            }
            yield return Delay(1.10f, () => game.boss.art.sprite == game.boss.deathPoses[2]);
            Require(game.boss.art.sprite == game.boss.deathPoses[2], "No apareció la pose final de caída del Vigía.");
            yield return Frame("08-vigia-caida");
            yield return Delay(1.05f, () => game.boss.Defeated);
            Require(strikes >= 10 && observedPhase == 3 && game.boss.Defeated,
                "No se completaron los tres cambios de ataque y la caída del Vigía.");
        }

        private IEnumerator VerifyBossContact()
        {
            Stage("colisión y daño de contacto");
            Require(game.boss.IsFighting && game.boss.solid.enabled && !game.boss.solid.isTrigger &&
                game.boss.walkPoses.Length == 3 && game.boss.deathPoses.Length == 3,
                "El Vigía no activó la colisión sólida al entrar en " + Pos + " o le faltan las poses nuevas.");
            var field = typeof(FaroBoss).GetField("nextContactAt", BindingFlags.Instance | BindingFlags.NonPublic);
            int walkFrames = 0;
            yield return Delay(.68f, () => {
                int index = Array.IndexOf(game.boss.walkPoses, game.boss.art.sprite);
                if (index >= 0) walkFrames |= 1 << index;
                return (walkFrames & (walkFrames - 1)) != 0;
            });
            Require((walkFrames & (walkFrames - 1)) != 0, "El Vigía se desplazó sin alternar las poses de los pies.");
            int hp = game.player.GetComponent<PlayerHealth>().CurrentHealth;
            Set(Key.D);
            yield return Delay(1.85f, () => (float)field.GetValue(game.boss) > 0);
            Set();
            yield return Delay(.16f);
            Require((float)field.GetValue(game.boss) > 0 && game.player.GetComponent<PlayerHealth>().CurrentHealth < hp &&
                Pos.x < game.boss.transform.position.x - 1.05f,
                "El jugador atravesó al Vigía o el contacto no hizo daño.");

            var movement = game.player.GetComponent<Movimiento>();
            var playerBody = game.player.GetComponent<Rigidbody2D>();
            var playerBefore = playerBody.position;
            var bossBefore = game.boss.body.position;
            Set(Key.D, Key.Space);
            yield return Delay(.17f);
            Set(Key.D);
            yield return Delay(1.15f);
            Set();
            Require(Pos.y < 2.25f, "El personaje quedó suspendido al saltar contra el Vigía.");
            if (done) yield break;

            game.boss.body.position = new Vector2(86.05f, 0);
            playerBody.position = new Vector2(86.05f, 3.40f);
            playerBody.linearVelocity = Vector2.zero;
            movement.SuspendInput();
            Physics2D.SyncTransforms();
            yield return Delay(.60f);
            var playerAnimator = game.player.GetComponent<Animator>();
            Require(Mathf.Abs(Pos.y - 1.92f) < .20f && playerAnimator.GetBool("onGround"),
                "Aterrizar sobre el Vigía dejó al jugador en la animación de caída. Posición " + Pos);
            Set(Key.Space);
            yield return Delay(.16f);
            Require(Pos.y > 2.45f, "El jugador no pudo volver a saltar desde encima del Vigía.");
            Set();
            game.boss.body.position = bossBefore;
            playerBody.position = playerBefore;
            playerBody.linearVelocity = Vector2.zero;
            movement.SuspendInput();
            Physics2D.SyncTransforms();
        }

        private IEnumerator Fight(int index, int swings)
        {
            var guardian = game.guardians.Single(g => g.keyIndex == index);
            yield return WalkTo(guardian.transform.position.x - 2.45f);
            yield return Delay(.72f);
            for (int attempt = 0; attempt < swings + 5 && guardian.life > 0 && !done; attempt++)
            {
                float difference = guardian.transform.position.x - Pos.x;
                if (Mathf.Abs(difference) > 2.1f)
                    yield return WalkTo(guardian.transform.position.x - Mathf.Sign(difference) * 1.65f);
                difference = guardian.transform.position.x - Pos.x;
                Set(difference < 0 ? Key.A : Key.D);
                yield return Delay(.035f);
                Set();
                yield return Delay(.045f);
                int before = guardian.life;
                yield return Tap(Key.J);
                if (index == 0 && attempt == 0) yield return Frame("04-combate");
                else yield return Delay(.54f);
                Require(before - guardian.life <= 1, "Un solo espadazo dañó al centinela más de una vez.");
            }
            Require(guardian.life == 0 && guardian.sprite.sprite == guardian.fallenPose,
                "El centinela no cayó con la animación nueva. Posiciones " + Pos + " / " + guardian.transform.position);
            if (done) yield break;
            yield return Frame(index == 0 ? "05-centinela-azul-caido" : "08-centinela-rojo-caido");
            yield return WalkTo(guardian.transform.position.x);
            yield return Delay(.20f);
            if (index == 0) yield return Frame("05-llave");
        }

        private float guardianX() => game.guardians[0].transform.position.x;
        private static Image[] KeyIcons() => FindObjectsByType<Image>(FindObjectsSortMode.None)
            .Where(image => image.gameObject.name.StartsWith("Icono de llave ")).OrderBy(image => image.name).ToArray();

        private IEnumerator VerifyHover(Button button)
        {
            var pointer = new PointerEventData(EventSystem.current);
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            yield return null;
            Require(game.buttonHover && game.fx.isPlaying, "El hover del botón no reprodujo el sonido.");
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        }

        private static void SetSliderByPointer(Slider slider, float value)
        {
            Canvas.ForceUpdateCanvases();
            var range = (RectTransform)slider.handleRect.parent;
            var point = range.TransformPoint(new Vector3(range.rect.xMin + range.rect.width * value, range.rect.center.y));
            var pointer = new PointerEventData(EventSystem.current) {
                position = RectTransformUtility.WorldToScreenPoint(null, point),
                button = PointerEventData.InputButton.Left
            };
            ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(slider.gameObject, pointer, ExecuteEvents.pointerUpHandler);
        }

        private static bool SliderAligned(Slider slider)
        {
            Canvas.ForceUpdateCanvases();
            var rail = (RectTransform)slider.transform.Find("Riel");
            var fill = slider.fillRect;
            var handle = slider.handleRect;
            var railCenter = rail.TransformPoint(rail.rect.center);
            var fillCenter = fill.TransformPoint(fill.rect.center);
            var fillEnd = fill.TransformPoint(new Vector2(fill.rect.xMax, fill.rect.center.y));
            var handleCenter = handle.TransformPoint(handle.rect.center);
            return Mathf.Approximately(handle.rect.height, 23) && Mathf.Abs(railCenter.y - fillCenter.y) < .05f &&
                Mathf.Abs(fillCenter.y - handleCenter.y) < .05f
                && Mathf.Abs(fillEnd.x - handleCenter.x) < .05f;
        }
        private FaroFire Campfire(int index) => game.markers.Single(marker =>
            marker.kind == FaroMarker.Kind.Checkpoint && marker.index == index).fire;
        private Vector3 Pos => game.player.position;

        private int Bits(string field) => (int)game.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game);
        private string Mode() => game.GetType().GetField("mode", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(game).ToString();

        private IEnumerator WaitUntilState(string expected, string message)
        {
            yield return Delay(1f, () => Mode() == expected);
            Require(Mode() == expected, message);
        }

        private IEnumerator WalkTo(float x)
        {
            float direction = Mathf.Sign(x - Pos.x);
            Set(direction > 0 ? Key.D : Key.A);
            yield return Delay(Mathf.Max(1f, Mathf.Abs(x - Pos.x) / 5f + .5f),
                () => (x - Pos.x) * direction < .10f || Mode() == "Lost");
            Set();
            yield return Delay(.07f);
            Require(Mathf.Abs(Pos.x - x) < .75f, "El camino se detuvo antes de x=" + x + " en " + Pos + ", estado " + Mode());
        }

        private IEnumerator JumpTo(float x)
        {
            Set(Key.D, Key.Space);
            yield return Delay(.08f);
            Set(Key.D);
            yield return Delay(.91f, () => Pos.x >= x - .12f);
            Set();
            yield return Delay(.74f);
            Require(Mathf.Abs(Pos.x - x) < .60f && Pos.y > -.16f, "No aterrizó en x=" + x + ", posición " + Pos);
        }

        private IEnumerator Tap(Key key)
        {
            Set(key);
            yield return Delay(.095f);
            Debug.Log("Entrada " + key + ": pulsada=" + keyboard[key].isPressed + " actual=" + (keyboard == Keyboard.current));
            Set();
            yield return Delay(.08f);
        }

        private IEnumerator Frame(string filename)
        {
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, filename + ".png"));
            yield return Delay(.31f);
        }

        private IEnumerator Delay(float seconds, Func<bool> until = null)
        {
            int steps = Mathf.CeilToInt(seconds * 60);
            for (int i = 0; i < steps && !done && !(until?.Invoke() ?? false); i++)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(held));
                yield return null;
            }
        }

        private void Set(params Key[] keys)
        {
            held = keys;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(held));
        }

        private void Stage(string name) { stage = name; Debug.Log("FARO SMOKE: " + name); }

        private void Require(bool value, string message)
        {
            if (!value) Fail(message);
        }

        private void ReportException(string message, string trace, LogType type)
        {
            if (type is LogType.Exception or LogType.Assert)
                Fail(message + "\n" + trace);
        }

        private void Fail(string message)
        {
            if (done) return;
            done = true;
            Debug.LogError("FARO FAIL (" + stage + "): " + message);
            File.WriteAllText(Path.Combine(folder, "fail.txt"), stage + ": " + message);
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, "error.png"));
            Invoke(nameof(ExitFailure), .1f);
            Time.timeScale = 1;
        }

        private static void Quit(int code) => Application.Quit(code);
        private void ExitFailure() => Quit(2);

        private void Complete(string result)
        {
            if (done) return;
            done = true;
            Debug.Log("FARO PASS: " + result);
            File.WriteAllText(Path.Combine(folder, "pass.txt"), result);
            Quit(0);
        }
    }
}
#endif
