
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Faro
{
    internal static class FaroBuild
    {
        private const string ScenePath = "Assets/Faro/El Faro.unity";
        private const string Root = "Assets/Assets/";
        private static Material unlit;
        private static PhysicsMaterial2D wallMaterial;

        [MenuItem("Faro/Reconstruir escena de la demo")]
        public static void Bake()
        {
            foreach (var file in Directory.GetFiles("Assets/Faro/Art", "*.png"))
            {
                string path = file.Replace('\\', '/');
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                string artName = Path.GetFileNameWithoutExtension(path);
                bool ui = artName is "PanelFaro" or "BotonFaro" or "RielFaro" or "RellenoFaro" or "CursorFaro";
                importer.spritePixelsPerUnit = ui ? 100 : 32;
                importer.spriteBorder = artName switch {
                    "PanelFaro" => new Vector4(20, 20, 20, 20),
                    "BotonFaro" => new Vector4(19, 12, 19, 12),
                    "RielFaro" => new Vector4(9, 3, 9, 3),
                    "RellenoFaro" => new Vector4(4, 2, 4, 2),
                    _ => Vector4.zero
                };
                importer.filterMode = ui ? FilterMode.Bilinear : FilterMode.Point;
                var textureSettings = new TextureImporterSettings();
                importer.ReadTextureSettings(textureSettings);
                textureSettings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(textureSettings);
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            wallMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Root + "PhysicMaterials/Mapa.physicsMaterial2D");
            unlit = CreateMaterial("Sprites", Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default"));
            var particleMaterial = CreateMaterial("Particulas", Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            particleMaterial.SetFloat("_Surface", 1f);
            particleMaterial.SetFloat("_Blend", 0f);
            particleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            particleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            particleMaterial.SetInt("_ZWrite", 0);
            particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particleMaterial.renderQueue = 3000;

            var world = new GameObject("El Faro de las Ruinas").AddComponent<FaroAdventure>();
            var cameraObject = new GameObject("Cámara principal");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(7.5f, 3f, -10);
            world.view = cameraObject.AddComponent<Camera>();
            world.view.orthographic = true;
            world.view.orthographicSize = 5.32f;
            world.view.clearFlags = CameraClearFlags.SolidColor;
            world.view.backgroundColor = new Color(.22f, .18f, .36f);
            cameraObject.AddComponent<AudioListener>();

            var lighting = new GameObject("Luz ambiental").AddComponent<Light2D>();
            lighting.lightType = Light2D.LightType.Global;
            lighting.intensity = 1;
            world.backdrop = new[] {
                Image("Cielo", Art("Cielo"), Vector2.zero, 1, -60),
                Image("Montañas", Art("Montanas"), Vector2.zero, 1, -50),
                Image("Ruinas lejanas", Art("Ruinas"), Vector2.zero, 1, -40)
            };
            foreach (var layer in world.backdrop)
                layer.gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");

            var terrain = new GameObject("Terreno").transform;
            Ground(terrain, -8, 13, 0);
            Ground(terrain, 14.72f, 16.50f, .7f, true);
            Ground(terrain, 18.42f, 46, 0);
            Ground(terrain, 47.90f, 49.50f, .7f, true);
            Ground(terrain, 51.40f, 53.0f, 1.15f, true);
            Ground(terrain, 55.10f, 56.90f, .60f, true);
            Ground(terrain, 59.0f, 122, 0);
            var courtyard = new GameObject("Patio del Vigía").transform;
            courtyard.SetParent(terrain);
            Ground(courtyard, 81.4f, 84.6f, 1.75f, true, true);
            Ground(courtyard, 87.4f, 90.8f, 2.12f, true, true);
            Ground(courtyard, 94.7f, 98.25f, 1.72f, true, true);
            Ground(terrain, 107.4f, 111.9f, .65f, true);
            Boundary(terrain, -6.8f);
            Boundary(terrain, 116.9f);

            var scenery = new GameObject("Decoración del camino").transform;
            var torchFrames = Frames("AntorchaFuego");
            float[] supports = { -2f, 7.15f, 11.6f, 19.2f, 32.5f, 39.5f, 44.6f, 59.58f, 70f, 76.2f, 80.4f, 100.6f, 115.1f };
            for (int i = 0; i < supports.Length; i++)
            {
                var column = Image("Columna de piedra", Art("Columna" + i % 3),
                    new Vector2(supports[i], 1.02f), .98f, -4, scenery);
                Fire(Image("Antorcha", torchFrames[0], new Vector2(supports[i], 1.16f), .86f, -2, column.transform),
                    torchFrames, null, true);
            }

            world.beaconArt = Image("Faro de llegada", Art("FaroApagado"), new Vector2(112.2f, 3.34f), 1.72f, -3, scenery);
            world.litBeacon = Art("Faro");

            world.start = Position("Inicio", new Vector2(1.9f, .05f), world.transform);
            world.bonfires = new[] {
                Position("Reaparición del acueducto", new Vector2(43.1f, .06f), world.transform),
                Position("Reaparición de la torre", new Vector2(61.8f, .06f), world.transform)
            };
            world.legacyPatioSpawn = Position("Reaparición de partidas anteriores en el patio",
                new Vector2(74.45f, .06f), world.transform);

            var player = InstantiatePrefab("Player");
            player.transform.position = world.start.position;
            foreach (Transform child in player.transform.Cast<Transform>().ToArray())
                if (child.name is "Main Camera" or "CinemachineCamera" or "RadioInteraccion")
                    UnityEngine.Object.DestroyImmediate(child.gameObject);

            world.player = player.transform;
            var movement = player.GetComponent<Movimiento>();
            SetFloat(movement, "speed", 6.4f);
            SetFloat(movement, "fuerzaSalto", 8.82f);
            SetFloat(movement, "fallGravityMultiplier", 1.24f);
            SetFloat(movement, "coyoteTime", .105f);
            SetFloat(movement, "jumpBuffer", .125f);
            SetFloat(movement, "attackRecovery", .39f);
            var movementSettings = new SerializedObject(movement);
            movementSettings.FindProperty("walkableBodies").intValue = LayerMask.GetMask("Default");
            movementSettings.ApplyModifiedPropertiesWithoutUndo();
            player.GetComponent<Collider2D>().sharedMaterial = wallMaterial;
            player.GetComponent<Rigidbody2D>().gravityScale = 1.92f;
            player.GetComponent<Rigidbody2D>().interpolation = RigidbodyInterpolation2D.Interpolate;
            player.GetComponent<Rigidbody2D>().collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player.GetComponent<SpriteRenderer>().sortingOrder = 8;
            ConfigurePlayerAnimator(player.GetComponent<Animator>());
            var health = new SerializedObject(player.GetComponent<PlayerHealth>());
            health.FindProperty("disableOnDeath").boolValue = false;
            health.ApplyModifiedPropertiesWithoutUndo();

            world.hearts = new[] { SpriteAt("hud_heart"), SpriteAt("hud_heart_half"), SpriteAt("hud_heart_empty") };
            world.keys = Enumerable.Range(0, 4).Select(i => Art("LlaveHud" + i)).ToArray();
            world.coin = SpriteAt("hud_coin");
            world.emberIcon = Art("VigiaLlama");
            world.particle = Art("Particula");
            world.panelFrame = Art("PanelFaro");
            world.buttonFrame = Art("BotonFaro");
            world.sliderTrack = Art("RielFaro");
            world.sliderFill = Art("RellenoFaro");
            world.sliderKnob = Art("CursorFaro");
            world.particleMaterial = particleMaterial;
            world.displayFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Faro/Fonts/Cinzel.ttf");
            world.bodyFont = AssetDatabase.LoadAssetAtPath<Font>("Assets/Faro/Fonts/Barlow-Medium.ttf");
            world.swordHit = Sound("SwordHit.mp3");
            world.swordMiss = Sound("SwordMissHit.mp3");
            world.pickup = Sound("MoneySFX.mp3");
            world.ignite = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Faro/Sonido/EncenderFogata.wav");
            world.buttonHover = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Faro/Sonido/PasarBoton.wav");
            world.healEmber = FaroSound("BrasaCurativa");
            world.soundtrack = world.gameObject.AddComponent<AudioSource>();
            world.soundtrack.clip = Sound("LofiMusic.mp3");
            world.soundtrack.loop = true;
            world.soundtrack.volume = .21f;
            world.soundtrack.playOnAwake = true;
            world.fx = world.gameObject.AddComponent<AudioSource>();
            world.fx.playOnAwake = false;

            var markers = new GameObject("Interacciones").transform;
            MakeNpc("Iria", 0, 5.5f, markers);
            MakeNpc("Nuno", 1, 40.2f, markers);
            var hotFrames = Frames("FogataFuego");
            var coldFrames = Frames("FogataCeniza");
            Campfire(1, "Fogata del acueducto", 43.1f, markers, hotFrames, coldFrames);
            Campfire(2, "Fogata de la torre", 61.8f, markers, hotFrames, coldFrames);

            Gate(0, 34, markers);
            Gate(1, 60.55f, markers);
            Gate(2, 77.75f, markers);
            var positions = new[] { new Vector2(0, -8), new Vector2(51.96f, 1.69f),
                new Vector2(0, -8), new Vector2(109.57f, 1.23f) };
            for (int i = 0; i < positions.Length; i++)
            {
                var art = Image("Llave", world.keys[i], positions[i], 1, 6, markers);
                Size(art, .71f);
                Marker(FaroMarker.Kind.Key, i, "Llave " + i, art);
            }

            (int Id, Vector2 Position)[] coins = {
                (0,new(7.85f,.45f)), (1,new(15.57f,1.22f)), (2,new(19.52f,.45f)), (3,new(26.9f,.45f)),
                (4,new(35.85f,.45f)), (6,new(48.63f,1.22f)), (7,new(52.66f,1.83f)),
                (9,new(67.9f,.45f)), (10,new(82.65f,2.24f)), (11,new(96.8f,2.19f))
            };
            foreach (var coin in coins)
            {
                var art = Image("Moneda", world.coin, coin.Position, 1, 5, markers);
                Size(art, .34f);
                Marker(FaroMarker.Kind.Coin, coin.Id, "Moneda " + (coin.Id + 1), art);
            }

            var beacon = new GameObject("Encender el faro").transform;
            beacon.SetParent(markers);
            beacon.position = new Vector3(113.0f, .3f);
            beacon.gameObject.AddComponent<FaroMarker>().kind = FaroMarker.Kind.Beacon;
            world.markers = markers.GetComponentsInChildren<FaroMarker>(true);
            world.guardians = new[] { Guardian(0, 27.5f, 22.75f, 30.85f, 3), Guardian(2, 68.0f, 64.5f, 71.8f, 4) };
            world.boss = MakeBoss(courtyard);

            PlayerSettings.productName = "El Faro de las Ruinas";
            PlayerSettings.companyName = "Ventura Manuel Sampedro";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("No se pudo guardar la escena.");
            EditorBuildSettings.scenes = new[] {
                new EditorBuildSettingsScene(ScenePath, true)
            };
            AssetDatabase.SaveAssets();
        }

        public static void BuildWindows()
        {
            string target = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("-faro-output="));
            if (string.IsNullOrEmpty(target)) throw new ArgumentException("Indica -faro-output=ruta al ejecutable.");
            target = target.Substring("-faro-output=".Length);
            var summary = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath },
                locationPathName = target,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = Environment.GetCommandLineArgs().Contains("-faro-test")
                    ? new[] { "FARO_SMOKE" } : Array.Empty<string>()
            }).summary;
            if (summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Falló la compilación: " + summary.result);
        }

        public static void BakeAndBuild()
        {
            Bake();
            BuildWindows();
        }

        private static void ConfigurePlayerAnimator(Animator animator)
        {
            const string controllerPath = "Assets/Faro/Personaje.controller";
            var originalSwing = AssetDatabase.LoadAssetAtPath<AnimationClip>(Root + "Player/Animaciones/Attack.anim");
            var quickSwing = CreateQuickSwing(originalSwing);
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (!controller)
            {
                string originalPath = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
                if (!AssetDatabase.CopyAsset(originalPath, controllerPath))
                    throw new InvalidOperationException("No se pudo copiar el controlador del personaje.");

                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
                var machine = controller.layers[0].stateMachine;
                AnimatorState State(string name) => machine.states.Single(child => child.state.name == name).state;
                var attack = State("Attack");
                var idle = State("Idle");
                var walk = State("Walk");
                var block = State("Block");
                var up = State("Up");
                var fall = State("Fall");
                attack.motion = quickSwing;

                var startAttack = machine.anyStateTransitions.Single(transition => transition.destinationState == attack);
                startAttack.duration = 0f;
                startAttack.canTransitionToSelf = false;
                EditorUtility.SetDirty(startAttack);

                foreach (var transition in machine.anyStateTransitions.Where(
                    transition => transition.destinationState == up || transition.destinationState == fall).ToArray())
                    machine.RemoveAnyStateTransition(transition);

                foreach (var state in new[] { idle, walk, block, attack })
                {
                    if (state == block || state == attack)
                        foreach (var transition in state.transitions)
                            state.RemoveTransition(transition);

                    var rise = state.AddTransition(up);
                    rise.AddCondition(AnimatorConditionMode.IfNot, 0f, "onGround");
                    rise.AddCondition(AnimatorConditionMode.Greater, .1f, "Vertical");
                    var drop = state.AddTransition(fall);
                    drop.AddCondition(AnimatorConditionMode.IfNot, 0f, "onGround");
                    drop.AddCondition(AnimatorConditionMode.Less, 0f, "Vertical");
                    foreach (var transition in new[] { rise, drop })
                    {
                        transition.hasExitTime = state == attack;
                        transition.exitTime = 1f;
                        transition.duration = 0f;
                    }
                }

                var blockAfterAttack = attack.AddTransition(block);
                blockAfterAttack.AddCondition(AnimatorConditionMode.If, 0f, "Block");
                var walkAfterAttack = attack.AddTransition(walk);
                walkAfterAttack.AddCondition(AnimatorConditionMode.Greater, .1f, "Horizontal");
                foreach (var transition in new[] { blockAfterAttack, walkAfterAttack, attack.AddTransition(idle) })
                {
                    transition.hasExitTime = true;
                    transition.exitTime = 1f;
                    transition.duration = 0f;
                }
                var releaseBlock = block.AddTransition(idle);
                releaseBlock.hasExitTime = false;
                releaseBlock.duration = 0f;
                releaseBlock.AddCondition(AnimatorConditionMode.IfNot, 0f, "Block");

                EditorUtility.SetDirty(machine);
                foreach (var state in new[] { idle, walk, block, attack })
                    EditorUtility.SetDirty(state);
            }
            animator.runtimeAnimatorController = controller;
        }

        private static AnimationClip CreateQuickSwing(AnimationClip original)
        {
            const string clipPath = "Assets/Faro/Espadazo.anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (!clip)
            {
                clip = new AnimationClip { name = "Espadazo" };
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.frameRate = 20f;
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(original))
            {
                var frames = AnimationUtility.GetObjectReferenceCurve(original, binding);
                for (int i = 0; i < frames.Length; i++)
                    frames[i].time = i / clip.frameRate;
                AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
            }
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static Material CreateMaterial(string name, Shader shader)
        {
            if (!shader) throw new InvalidOperationException("No se encontró el shader de " + name);
            string path = "Assets/Faro/Art/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Ground(Transform terrain, float left, float right, float top,
            bool floating = false, bool oneWay = false)
        {
            float length = right - left;
            float depth = oneWay ? .16f : floating ? .65f : 5f;
            var floor = new GameObject("Piso " + left.ToString("0.#") + " a " + right.ToString("0.#"));
            floor.layer = LayerMask.NameToLayer("Suelo");
            floor.transform.SetParent(terrain);
            floor.transform.position = new Vector3((left + right) / 2f, top - depth / 2f);
            var collider = floor.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(length, depth);
            if (oneWay)
            {
                collider.usedByEffector = true;
                var effector = floor.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.useOneWayGrouping = true;
                effector.surfaceArc = 130f;
            }
            for (float x = left; x < right - .001f; x += 2)
            {
                float width = Mathf.Min(2, right - x);
                Image(floating ? "Piedra suspendida" : "Cornisa", Art(floating ? "Plataforma" : "Piedra"),
                    new Vector2(x + width / 2, top - .5f), 1, 0, floor.transform)
                    .transform.localScale = new Vector3(width / 2f, 1, 1);
                if (floating) continue;
                for (int row = 1; row < 5; row++)
                {
                    var stone = Image("Mampostería", Art("Piedra"), new Vector2(x + width / 2, top - .5f - row), 1, -1, floor.transform);
                    stone.transform.localScale = new Vector3(width / 2f, 1, 1);
                    stone.color = Color.Lerp(new Color(.37f, .32f, .42f), new Color(.14f, .13f, .21f), row / 5f);
                }
            }
        }

        private static void Boundary(Transform terrain, float x)
        {
            var wall = new GameObject("Límite");
            wall.transform.SetParent(terrain);
            wall.transform.position = new Vector3(x, 4);
            var collider = wall.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.5f, 12);
            collider.sharedMaterial = wallMaterial;
        }

        private static void Gate(int index, float x, Transform markers)
        {
            var arch = Image("Arco", Art("Arco" + index), new Vector2(x, 2.0f), 1, 4, markers);
            var gate = Marker(FaroMarker.Kind.Gate, index, "Arco " + index, arch);
            gate.transform.position = new Vector3(x, .3f);
            arch.transform.position = new Vector3(x, 2.0f);
            var collider = gate.gameObject.AddComponent<BoxCollider2D>();
            collider.offset = new Vector2(0, 3.9f);
            collider.size = new Vector2(.53f, 8.7f);
            collider.sharedMaterial = wallMaterial;
        }

        private static FaroMarker Marker(FaroMarker.Kind kind, int index, string name, SpriteRenderer art)
        {
            var group = new GameObject(name).transform;
            group.SetParent(art.transform.parent);
            group.position = art.transform.position;
            art.transform.SetParent(group, true);
            var marker = group.gameObject.AddComponent<FaroMarker>();
            marker.kind = kind;
            marker.index = index;
            return marker;
        }

        private static Sprite[] Frames(string prefix) =>
            Enumerable.Range(0, 8).Select(i => Art(prefix + i)).ToArray();

        private static FaroFire Fire(SpriteRenderer art, Sprite[] hot, Sprite[] cold, bool lit)
        {
            var fire = art.gameObject.AddComponent<FaroFire>();
            fire.Configure(hot, cold, lit);
            return fire;
        }

        private static void Campfire(int index, string name, float x, Transform markers, Sprite[] hot, Sprite[] cold)
        {
            var art = Image("Fogata", cold[0], new Vector2(x, .63f), .93f, 9, markers);
            var marker = Marker(FaroMarker.Kind.Checkpoint, index, name, art);
            marker.fire = Fire(art, hot, cold, false);
        }

        private static void MakeNpc(string name, int index, float x, Transform parent)
        {
            Sprite idle = Art(name + "Idle");
            var art = Image(name + " visual", idle, new Vector2(x, .94f), 1, 5, parent);
            var marker = Marker(FaroMarker.Kind.Npc, index, name, art);
            marker.transform.position = new Vector3(x, .17f);
            art.transform.position = new Vector3(x, .94f);
            var npc = marker.gameObject.AddComponent<FaroQuestNpc>();
            npc.art = art;
            npc.idlePose = idle;
            npc.speakingPose = Art(name + "Habla");
            marker.npc = npc;
        }

        private static FaroGuardian Guardian(int key, float x, float left, float right, int life)
        {
            string prefix = key == 0 ? "CentinelaAzul" : "CentinelaRojo";
            var guardian = new GameObject(key == 0 ? "Centinela de la lanza" : "Centinela del martillo").AddComponent<FaroGuardian>();
            guardian.transform.position = new Vector3(x, 0);
            guardian.keyIndex = key;
            guardian.life = life;
            guardian.patrolLimits = new Vector2(left, right);
            guardian.idlePose = Art(prefix + "Idle");
            guardian.stridePose = Art(prefix + "Paso");
            guardian.strikePose = Art(prefix + "Ataque");
            guardian.fallenPose = Art(prefix + "Caida");
            guardian.weaponSound = key == 0 ? Sound("SwordMissHit.mp3") : FaroSound("VigiaGolpe");
            guardian.sprite = Image("Armadura del centinela", guardian.idlePose, new Vector2(x, .975f), 1, 7, guardian.transform);
            return guardian;
        }

        private static FaroBoss MakeBoss(Transform courtyard)
        {
            var boss = new GameObject("El Vigía de la Ceniza").AddComponent<FaroBoss>();
            boss.transform.SetParent(courtyard);
            float x = FaroBoss.HomeX;
            boss.transform.position = new Vector3(x, 0);
            boss.body = boss.gameObject.AddComponent<Rigidbody2D>();
            boss.body.bodyType = RigidbodyType2D.Kinematic;
            boss.body.interpolation = RigidbodyInterpolation2D.Interpolate;
            boss.solid = boss.gameObject.AddComponent<BoxCollider2D>();
            boss.solid.offset = new Vector2(0, .96f);
            boss.solid.size = new Vector2(1.48f, 1.92f);
            boss.solid.sharedMaterial = wallMaterial;
            boss.idlePose = Art("VigiaReposo");
            boss.walkPoses = Enumerable.Range(0, 3).Select(i => Art("VigiaPaso" + i)).ToArray();
            boss.deathPoses = Enumerable.Range(0, 3).Select(i => Art("VigiaCaida" + i)).ToArray();
            boss.warningPose = Art("VigiaAviso");
            boss.strikePose = Art("VigiaGolpe");
            boss.hurtPose = Art("VigiaHerido");
            boss.waveSprite = Art("VigiaOnda");
            boss.flareSprite = Art("VigiaLlama");
            boss.art = Image("Armadura del Vigía", boss.idlePose, new Vector2(x, 1.67f), 1, 7, boss.transform);
            boss.lifeBar = Position("Vida del Vigía", new Vector2(x, 4.12f), boss.transform);
            var frame = Image("Marco", Art("VigiaVida"), new Vector2(x, 4.12f), 1, 15, boss.lifeBar);
            frame.transform.localScale = new Vector3(.82f, .72f, 1);
            boss.lifeFill = Image("Vida restante", Art("Particula"), new Vector2(x, 4.12f), 1, 16, boss.lifeBar);
            boss.lifeBar.gameObject.SetActive(false);
            boss.entranceSeal = BossSeal("Sello de entrada", FaroBoss.ArenaLeft, courtyard);
            boss.entranceSeal.SetActive(false);
            boss.exitSeal = BossSeal("Sello de salida", FaroBoss.ArenaRight, courtyard);
            boss.warningSound = FaroSound("VigiaAviso");
            boss.strikeSound = FaroSound("VigiaGolpe");
            boss.defeatSound = FaroSound("VigiaCae");
            return boss;
        }

        private static GameObject BossSeal(string name, float x, Transform courtyard)
        {
            var art = Image(name, Art("VigiaSello"), new Vector2(x, 2.22f), 1, 4, courtyard);
            var collider = art.gameObject.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(.51f, 8.6f);
            collider.offset = new Vector2(0, 2.0f);
            collider.sharedMaterial = wallMaterial;
            return art.gameObject;
        }

        private static SpriteRenderer Image(string name, Sprite sprite, Vector2 position, float scale, int order, Transform parent = null)
        {
            if (!sprite) throw new InvalidOperationException("Falta el sprite de " + name);
            var art = new GameObject(name).AddComponent<SpriteRenderer>();
            art.transform.SetParent(parent);
            art.transform.position = position;
            art.transform.localScale = Vector3.one * scale;
            art.sprite = sprite;
            art.sharedMaterial = unlit;
            art.sortingOrder = order;
            return art;
        }

        private static void Size(SpriteRenderer art, float height) =>
            art.transform.localScale = Vector3.one * (height / art.sprite.bounds.size.y);

        private static Transform Position(string name, Vector2 position, Transform parent)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent);
            marker.position = position;
            return marker;
        }

        private static void SetFloat(UnityEngine.Object target, string field, float value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject InstantiatePrefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + name + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            return instance;
        }

        [MenuItem("Faro/Abrir escena de la demo")]
        private static void OpenDemo()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ScenePath);
        }

        private static Sprite LoadSprite(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().FirstOrDefault();
        private static Sprite Art(string name) => LoadSprite("Assets/Faro/Art/" + name + ".png");
        private static Sprite SpriteAt(string name) => LoadSprite(Root + "Interfaz/" + name + ".png");
        private static AudioClip Sound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Root + "Sonido/" + name);
        private static AudioClip FaroSound(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Faro/Sonido/" + name + ".wav");
    }
}
