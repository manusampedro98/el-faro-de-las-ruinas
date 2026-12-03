
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Faro
{
    internal sealed class FaroHud
    {
        private static readonly Color Ink = new(0.055f, 0.058f, 0.11f, 0.96f);
        private static readonly Color Cream = new(1f, 0.92f, 0.78f);
        private static readonly Color Gold = new(0.99f, 0.72f, 0.40f);
        private static readonly Color Muted = new(0.75f, 0.71f, 0.76f);
        private readonly FaroAdventure game;
        private readonly Font body;
        private readonly Font display;
        private readonly Sprite panelFrame;
        private readonly Sprite buttonFrame;
        private readonly RectTransform root;
        private readonly RectTransform hud;
        private readonly RectTransform prompt;
        private readonly Text promptText;
        private readonly Text objective;
        private readonly Text area;
        private readonly Text score;
        private readonly RectTransform emberBadge;
        private readonly Text emberCount;
        private readonly Text toast;
        private readonly Image[] hearts = new Image[5];
        private readonly Image[] keys = new Image[4];
        private readonly Image[] keySlots = new Image[4];
        private readonly Sprite[] heartSprites;
        private readonly RectTransform npcHint;
        private readonly CanvasGroup npcHintOpacity;
        private readonly RectTransform dialogue;
        private readonly RectTransform dialogueTail;
        private readonly Text speaker;
        private readonly Text line;
        private readonly Text advance;
        private readonly RectTransform menu;
        private readonly RectTransform overlay;
        private readonly RectTransform overlayWindow;
        private readonly RectTransform audioControls;
        private Text overlayEyebrow;
        private Text overlayTitle;
        private Text overlayDetail;
        private Button overlayPrimary;
        private readonly Button overlayMenu;
        private Text overlayPrimaryLabel;
        private Button continueButton;
        private Button newButton;
        private float pulseAt = -10;
        private int pulseIndex;
        private float toastUntil;

        public FaroHud(FaroAdventure game, Font body, Font display, Sprite[] heartSprites, Sprite[] keySprites,
            Sprite coin, Sprite panelFrame, Sprite buttonFrame)
        {
            this.game = game;
            this.body = body ? body : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            this.display = display ? display : this.body;
            this.panelFrame = panelFrame;
            this.buttonFrame = buttonFrame;
            this.heartSprites = heartSprites;
            var canvas = new GameObject("Interfaz del Faro", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas.transform.SetParent(game.transform, false);
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 0.55f;
            root = (RectTransform)canvas.transform;

            menu = Full(root, "Menú");
            Block(menu, new Color(0.07f, 0.065f, 0.14f, 0.44f), Vector2.one * 4000, Vector2.zero, Vector2.one * 0.5f);
            var menuLockup = Node(menu, "Portada", new Vector2(610, 500), new Vector2(44, 0), new Vector2(0, .51f), new Vector2(0, .5f));
            var card = Frame(menuLockup, "Portada", new Vector2(514, 424), Vector2.zero, new Vector2(0, .5f), new Vector2(0, .5f));
            Label(card, "EL FARO DE", 53, Cream, 446, 76, 31, -40, font: this.display);
            Label(card, "LAS RUINAS", 53, Cream, 446, 76, 31, -100, font: this.display);
            Ornament(card, 35, -190, 412);
            Label(card, "El último fuego del valle se ha apagado.\nCruza las ruinas y vuelve a encenderlo.", 21, Cream, 436, 64, 34, -211);
            continueButton = ButtonAt(card, "Continuar", 34, -294, 213, game.ContinueGame, true);
            newButton = ButtonAt(card, "Nueva partida", 34, -294, 213, game.NewGame, true);
            ButtonAt(card, "Salir", 34, -357, 111, Application.Quit, false);
            var controlStrip = Frame(menu, "Controles", new Vector2(592, 46), new Vector2(44, 27), Vector2.zero, Vector2.zero);
            Label(controlStrip, "A / D  Moverse    ·    ESPACIO  Saltar    ·    J  Espada    ·    E  Interactuar", 17,
                Muted, 552, 36, 20, -4);

            hud = Full(root, "HUD");
            var vital = Frame(hud, "Vida y monedas", new Vector2(282, 64), new Vector2(24, -23), new Vector2(0, 1), new Vector2(0, 1));
            for (int i = 0; i < hearts.Length; i++)
                hearts[i] = Icon(vital, heartSprites[2], 29, 22 + i * 34, -18, Cream);
            Icon(vital, coin, 22, 211, -21, Gold);
            score = Label(vital, "0", 22, Cream, 35, 32, 235, -15);
            emberBadge = Frame(hud, "Brasas", new Vector2(151, 41), new Vector2(24, -93),
                new Vector2(0, 1), new Vector2(0, 1));
            Icon(emberBadge, game.emberIcon, 23, 14, -9, Color.white);
            emberCount = Label(emberBadge, "", 17, Gold, 106, 29, 42, -6);
            emberBadge.gameObject.SetActive(false);

            var progress = Frame(hud, "Misión", new Vector2(268, 83), new Vector2(-24, -23),
                new Vector2(1, 1), new Vector2(1, 1));
            area = Label(progress, "", 13, Gold, 236, 19, 17, -10);
            objective = Label(progress, "", 17, Cream, 234, 21, 17, -28);
            var topLeft = new Vector2(0, 1);
            for (int i = 0; i < keys.Length; i++)
            {
                float x = 16 + i * 32;
                var slot = Frame(progress, "Ranura de llave " + (i + 1), new Vector2(28, 19),
                    new Vector2(x, -55), topLeft, topLeft);
                keySlots[i] = slot.GetComponent<Image>();
                keys[i] = Icon(slot, keySprites[i], 20, 4, .5f, Color.white);
                keys[i].name = "Icono de llave " + (i + 1);
            }
            Label(progress, "Esc  Pausa", 13, Muted, 82, 19, 169, -55, TextAnchor.MiddleRight);

            prompt = Frame(hud, "Interacción", new Vector2(436, 50), new Vector2(0, 30), new Vector2(.5f, 0), new Vector2(.5f, 0));
            promptText = Label(prompt, "", 20, Cream, 416, 40, 10, -5, TextAnchor.MiddleCenter);
            var toastRoot = Frame(hud, "Aviso", new Vector2(350, 49), new Vector2(0, -23), new Vector2(.5f, 1), new Vector2(.5f, 1));
            toast = Label(toastRoot, "", 20, Gold, 330, 40, 10, -5, TextAnchor.MiddleCenter);

            var bottomCenter = new Vector2(.5f, 0);
            npcHint = Frame(hud, "Hablar con NPC", new Vector2(122, 34), Vector2.zero, Vector2.zero, bottomCenter);
            npcHint.GetComponent<Image>().raycastTarget = false;
            npcHintOpacity = npcHint.gameObject.AddComponent<CanvasGroup>();
            var keyBadge = Node(npcHint, "Tecla de interacción", new Vector2(24, 22), new Vector2(10, -6), topLeft, topLeft);
            var keyImage = keyBadge.gameObject.AddComponent<Image>();
            keyImage.sprite = buttonFrame;
            keyImage.type = Image.Type.Sliced;
            keyImage.raycastTarget = false;
            Label(keyBadge, "E", 15, Gold, 24, 22, 0, 0, TextAnchor.MiddleCenter);
            Label(npcHint, "Hablar", 17, Cream, 70, 24, 41, -5);

            dialogue = Node(hud, "Diálogo", new Vector2(426, 150), Vector2.zero, Vector2.zero, bottomCenter);
            dialogueTail = Node(dialogue, "Cola del bocadillo", new Vector2(30, 23), new Vector2(0, 5), bottomCenter,
                new Vector2(.5f, 1));
            dialogueTail.gameObject.AddComponent<FaroDialogueTail>().raycastTarget = false;
            var bubble = Frame(dialogue, "Bocadillo", dialogue.sizeDelta, Vector2.zero, bottomCenter, bottomCenter);
            bubble.GetComponent<Image>().raycastTarget = false;
            speaker = Label(bubble, "", 15, Gold, 384, 23, 21, -11);
            line = Label(bubble, "", 21, Cream, 384, 78, 21, -37, TextAnchor.UpperLeft);
            advance = Label(bubble, "", 15, Muted, 384, 23, 21, -118, TextAnchor.MiddleRight);
            npcHint.gameObject.SetActive(false);
            dialogue.gameObject.SetActive(false);

            overlay = Full(root, "Pausa y resultados");
            Block(overlay, new Color(.055f, .05f, .11f, .74f), Vector2.one * 4000, Vector2.zero, Vector2.one * .5f);
            var window = Frame(overlay, "Ventana", new Vector2(527, 337), Vector2.zero, Vector2.one * .5f);
            overlayWindow = window;
            overlayEyebrow = Label(window, "", 16, Gold, 474, 28, 27, -31, TextAnchor.MiddleCenter);
            overlayTitle = Label(window, "", 35, Cream, 474, 72, 27, -66, TextAnchor.MiddleCenter, this.display);
            Ornament(window, 81, -139, 365);
            overlayDetail = Label(window, "", 22, Muted, 450, 62, 39, -147, TextAnchor.MiddleCenter);
            overlayPrimary = ButtonAt(window, "", 51, -238, 210, game.ConfirmOverlay, true);
            overlayPrimaryLabel = overlayPrimary.GetComponentInChildren<Text>();
            overlayMenu = ButtonAt(window, "Menú principal", 276, -238, 199, game.ReturnToMenu, false);

            audioControls = Node(window, "Sonido", new Vector2(433, 112), new Vector2(47, -220),
                new Vector2(0, 1), new Vector2(0, 1));
            Ornament(audioControls, 1, 0, 431);
            VolumeSlider(audioControls, "Música", -12, game.MusicVolume, game.SetMusicVolume);
            VolumeSlider(audioControls, "Efectos", -59, game.EffectsVolume, game.SetEffectsVolume);

            ShowMenu(false);
        }

        public void ShowMenu(bool hasSave)
        {
            menu.gameObject.SetActive(true);
            hud.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            continueButton.gameObject.SetActive(hasSave);
            newButton.GetComponent<RectTransform>().anchoredPosition = new Vector2(hasSave ? 259 : 34, -294);
            (hasSave ? continueButton : newButton).Select();
        }

        public void ShowGame()
        {
            menu.gameObject.SetActive(false);
            overlay.gameObject.SetActive(false);
            hud.gameObject.SetActive(true);
            Dialogue(null, null, false);
            Prompt(null);
            toast.transform.parent.gameObject.SetActive(false);
        }

        public void ShowOverlay(string label, string title, string detail, string button, bool showAudio)
        {
            overlayEyebrow.text = label;
            overlayTitle.text = title;
            overlayDetail.text = detail;
            overlayPrimaryLabel.text = button;
            overlayWindow.sizeDelta = new Vector2(527, showAudio ? 447 : 337);
            ((RectTransform)overlayPrimary.transform).anchoredPosition = new Vector2(51, showAudio ? -352 : -238);
            ((RectTransform)overlayMenu.transform).anchoredPosition = new Vector2(276, showAudio ? -352 : -238);
            audioControls.gameObject.SetActive(showAudio);
            overlay.gameObject.SetActive(true);
            overlayPrimary.Select();
        }

        public void CloseOverlay() => overlay.gameObject.SetActive(false);

        public void UpdateHud(int health, int collected, int coins, int embers, string areaName, string objectiveText)
        {
            for (int i = 0; i < hearts.Length; i++)
                hearts[i].sprite = heartSprites[2 - Mathf.Clamp(health - i * 2, 0, 2)];

            for (int i = 0; i < keys.Length; i++)
            {
                bool acquired = (collected & (1 << i)) != 0;
                float age = Time.unscaledTime - pulseAt;
                keys[i].color = acquired ? Color.white : new Color(.63f, .64f, .70f, .33f);
                float pulse = pulseIndex == i && age >= 0 && age < .70f ? Mathf.Sin(age / .70f * Mathf.PI) : 0;
                Color baseColor = acquired ? new Color(1f, 1f, 1f, .90f) : new Color(.83f, .82f, .94f, .52f);
                keySlots[i].color = Color.Lerp(baseColor, FaroAdventure.KeyColors[i], pulse * .75f);
            }

            score.text = coins.ToString();
            emberBadge.gameObject.SetActive(embers > 0);
            emberCount.text = "Q   Brasa  ×" + embers;
            area.text = areaName;
            objective.text = objectiveText;
            if (Time.unscaledTime >= toastUntil) toast.transform.parent.gameObject.SetActive(false);
        }

        public void Pulse(int index)
        {
            pulseAt = Time.unscaledTime;
            pulseIndex = index;
        }

        public void Notify(string message)
        {
            toast.text = message;
            toast.transform.parent.gameObject.SetActive(true);
            toastUntil = Time.unscaledTime + 2.7f;
        }

        public void Prompt(string message)
        {
            prompt.gameObject.SetActive(message != null);
            promptText.text = message;
        }

        public void Dialogue(string name, string text, bool last)
        {
            dialogue.gameObject.SetActive(text != null);
            speaker.text = name;
            line.text = text;
            advance.text = last ? "E   Cerrar" : "E   Continuar";
        }

        public void TrackNpc(FaroQuestNpc npc, bool speaking, bool inReach)
        {
            Vector3 screenPoint = npc ? game.view.WorldToScreenPoint(npc.SpeechAnchor) : Vector3.zero;
            bool visible = screenPoint.z > 0 && game.view.pixelRect.Contains(screenPoint);
            npcHint.gameObject.SetActive(visible && !speaking);
            if (!visible || !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screenPoint, null, out var point))
                return;

            point -= root.rect.min;
            if (!speaking)
            {
                npcHint.anchoredPosition = KeepInView(npcHint, point + Vector2.up * 3);
                npcHintOpacity.alpha = inReach ? 1f : .76f;
                return;
            }

            dialogue.anchoredPosition = KeepInView(dialogue, point + Vector2.up * 18);
            float tailX = Mathf.Clamp(point.x - dialogue.anchoredPosition.x, -dialogue.rect.width * .5f + 25,
                dialogue.rect.width * .5f - 25);
            dialogueTail.anchoredPosition = new Vector2(tailX, 5);
        }

        private Vector2 KeepInView(RectTransform widget, Vector2 position)
        {
            float side = widget.rect.width * .5f + 16;
            return new Vector2(Mathf.Clamp(position.x, side, Mathf.Max(side, root.rect.width - side)),
                Mathf.Clamp(position.y, 22, Mathf.Max(22, root.rect.height - widget.rect.height - 16)));
        }

        private static RectTransform Full(RectTransform parent, string name)
        {
            var r = Node(parent, name, Vector2.zero, Vector2.zero, Vector2.zero);
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            return r;
        }

        private static RectTransform Node(RectTransform parent, string name, Vector2 size, Vector2 position,
            Vector2 anchor, Vector2? pivot = null)
        {
            var node = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)node.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = pivot ?? new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        private static RectTransform Block(RectTransform parent, Color color, Vector2 size, Vector2 position,
            Vector2 anchor, Vector2? pivot = null)
        {
            var rect = Node(parent, "Panel", size, position, anchor, pivot);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return rect;
        }

        private RectTransform Frame(RectTransform parent, string name, Vector2 size, Vector2 position,
            Vector2 anchor, Vector2? pivot = null)
        {
            var rect = Node(parent, name, size, position, anchor, pivot);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = panelFrame;
            image.type = Image.Type.Sliced;
            image.color = panelFrame ? Color.white : Ink;
            return rect;
        }

        private static void Ornament(RectTransform parent, float x, float y, float width)
        {
            var origin = new Vector2(0, 1);
            Block(parent, new Color(.52f, .33f, .37f), new Vector2(width, 1), new Vector2(x, y), origin, origin);
            var diamond = Block(parent, Gold, new Vector2(6, 6), new Vector2(x + width * .5f, y), origin);
            diamond.localRotation = Quaternion.Euler(0, 0, 45);
        }

        private Text Label(RectTransform parent, string value, int size, Color shade, int width, int height,
            float x, float y, TextAnchor align = TextAnchor.MiddleLeft, Font font = null)
        {
            var rect = Node(parent, "Texto", new Vector2(width, height), new Vector2(x, y), new Vector2(0, 1), new Vector2(0, 1));
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font ? font : body;
            text.text = value;
            text.fontSize = size;
            text.alignment = align;
            text.color = shade;
            text.raycastTarget = false;
            return text;
        }

        private static Image Icon(RectTransform parent, Sprite sprite, int size, float x, float y, Color shade)
        {
            var rect = Node(parent, "Icono", Vector2.one * size, new Vector2(x, y), new Vector2(0, 1), new Vector2(0, 1));
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = shade;
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private Button ButtonAt(RectTransform parent, string caption, float x, float y, int width,
            UnityAction action, bool primary)
        {
            var rect = Block(parent, Color.white, new Vector2(width, 46), new Vector2(x, y), new Vector2(0, 1), new Vector2(0, 1));
            var art = rect.GetComponent<Image>();
            art.sprite = buttonFrame;
            art.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = primary ? new Color(1f, .83f, .65f) : new Color(.76f, .78f, .94f);
            colors.highlightedColor = primary ? new Color(1f, .91f, .78f) : new Color(.96f, .97f, 1f);
            colors.selectedColor = primary ? new Color(1f, .91f, .71f) : new Color(.94f, .93f, 1f);
            colors.pressedColor = primary ? new Color(.76f, .57f, .43f) : new Color(.63f, .62f, .75f);
            colors.disabledColor = new Color(.47f, .43f, .55f);
            colors.colorMultiplier = 1.18f;
            button.colors = colors;
            button.name = caption;
            button.onClick.AddListener(action);
            rect.gameObject.AddComponent<FaroButtonHover>().play = game.PlayButtonHover;
            Label(rect, caption, 22, Cream, width, 46, 0, 0, TextAnchor.MiddleCenter);
            return button;
        }

        private void VolumeSlider(RectTransform parent, string title, float y, float initial, UnityAction<float> apply)
        {
            var left = new Vector2(0, 1);
            Label(parent, title, 21, Cream, 99, 35, 3, y);
            var percent = Label(parent, "", 19, Gold, 68, 35, 363, y, TextAnchor.MiddleRight);
            var region = Block(parent, Color.clear, new Vector2(246, 35), new Vector2(105, y), left, left);
            region.name = title;
            var middleLeft = new Vector2(0, .5f);
            SliderArt(region, "Riel", game.sliderTrack, new Vector2(246, 16), middleLeft, middleLeft, true);
            var range = Node(region, "Recorrido", new Vector2(228, 35), new Vector2(9, 0), middleLeft, middleLeft);
            for (int mark = 1; mark <= 3; mark++)
                Block(range, new Color(.50f, .36f, .40f), new Vector2(1, 4),
                    new Vector2(mark * 57, 0), middleLeft).GetComponent<Image>().raycastTarget = false;
            var fillArea = Node(range, "Rango de relleno", new Vector2(228, 8), Vector2.zero, middleLeft, middleLeft);
            var fill = SliderArt(fillArea, "Relleno", game.sliderFill, new Vector2(228, 8), middleLeft, middleLeft, true);
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var handleArea = Node(range, "Rango del indicador", new Vector2(228, 23), Vector2.zero, middleLeft, middleLeft);
            var handle = SliderArt(handleArea, "Indicador", game.sliderKnob, new Vector2(17, 0),
                middleLeft, Vector2.one * .5f, false);
            var slider = region.gameObject.AddComponent<Slider>();
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.fillRect = fill;
            slider.handleRect = handle;
            var states = slider.colors;
            states.normalColor = new Color(.88f, .81f, .76f);
            states.highlightedColor = new Color(1f, .97f, .90f);
            states.selectedColor = Color.white;
            states.pressedColor = Color.white;
            states.colorMultiplier = 1.10f;
            slider.colors = states;
            slider.onValueChanged.AddListener(value => {
                percent.text = Mathf.RoundToInt(value * 100) + "%";
                apply(value);
            });
            slider.SetValueWithoutNotify(initial);
            percent.text = Mathf.RoundToInt(initial * 100) + "%";
        }

        private static RectTransform SliderArt(RectTransform parent, string name, Sprite sprite, Vector2 size,
            Vector2 anchor, Vector2 pivot, bool sliced)
        {
            var rect = Node(parent, name, size, Vector2.zero, anchor, pivot);
            var art = rect.gameObject.AddComponent<Image>();
            art.sprite = sprite;
            art.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            art.raycastTarget = false;
            return rect;
        }
    }

    internal sealed class FaroDialogueTail : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = GetPixelAdjustedRect();
            AddTriangle(mesh, rect, 0, new Color32(29, 23, 42, 255));
            AddTriangle(mesh, rect, 2, new Color32(97, 65, 83, 255));
            AddTriangle(mesh, rect, 4, new Color32(36, 32, 54, 255));
        }

        private static void AddTriangle(VertexHelper mesh, Rect rect, float inset, Color32 color)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(rect.xMin + inset, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax - inset, rect.yMax), color, Vector2.zero);
            mesh.AddVert(new Vector2(rect.center.x, rect.yMin + inset * 1.6f), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
        }
    }
}
