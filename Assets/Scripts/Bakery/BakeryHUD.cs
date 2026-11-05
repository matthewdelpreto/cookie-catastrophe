using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FoxAndFlour
{
    /// <summary>Builds a small, resolution-independent HUD and keyboard-accessible start/retry screens.</summary>
    public sealed class BakeryHUD : MonoBehaviour
    {
        BakeryGame game;
        Font font;
        Text stopwatch, fastest, progress, score, best, orderTitle, dashLabel, toast, muteLabel;
        Text overlayTitle, overlaySubtitle, overlayRules, overlayBody, overlayFooter, startLabel;
        Image dashFill, toastBackground, hero;
        GameObject overlay, pauseButton;
        readonly Text[] ingredientLabels = new Text[3];
        readonly Image[] ingredientIcons = new Image[3], ingredientCards = new Image[3];
        static Sprite rounded;
        static readonly Color Plum = new Color(.23f, .105f, .17f);
        static readonly Color Cream = new Color(1, .96f, .87f);
        static readonly Color Rose = new Color(.87f, .32f, .48f);
        static readonly Color Teal = new Color(.12f, .49f, .43f);
        RoundState lastState = (RoundState)(-1);

        public void Build(BakeryGame controller)
        {
            game = controller;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var canvasGo = new GameObject("Cookie Catastrophe UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            var root = canvasGo.transform;
            if (!Object.FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            var header = Panel(root, "Top HUD", new Vector4(0,.872f,1,1), Plum, false);
            Label(header.transform, "Game title", "COOKIE CATASTROPHE", new Vector4(.02f,.66f,.20f,.98f), 20, Cream, TextAnchor.MiddleLeft);
            stopwatch = Label(header.transform, "Stopwatch", "TIME  00:00.00", new Vector4(.02f,.22f,.20f,.68f), 29, Cream, TextAnchor.MiddleLeft);
            fastest = Label(header.transform, "Fastest batch", "FASTEST  --:--.--", new Vector4(.02f,.02f,.20f,.25f), 13, new Color(1,.72f,.78f), TextAnchor.MiddleLeft);
            orderTitle = Label(header.transform, "Order heading", "NEXT COOKIE", new Vector4(.22f,.72f,.66f,.97f), 16, Cream, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
            {
                float x = .22f + i * .145f;
                var card = Panel(header.transform, "Recipe ingredient " + i, new Vector4(x,.12f,x+.135f,.67f), new Color(1,1,1,.10f));
                ingredientCards[i] = card.GetComponent<Image>();
                ingredientIcons[i] = Picture(card.transform, "Icon", null, new Vector4(.04f,.12f,.30f,.88f));
                ingredientLabels[i] = Label(card.transform, "Name and progress", "", new Vector4(.34f,.08f,.97f,.92f), 17, Cream, TextAnchor.MiddleLeft);
            }
            Label(header.transform, "Goal caption", "COOKIES", new Vector4(.71f,.72f,.82f,.96f), 14, new Color(1,.72f,.78f), TextAnchor.MiddleCenter);
            progress = Label(header.transform, "Cookies made", "0 / 5", new Vector4(.71f,.07f,.82f,.76f), 46, Cream, TextAnchor.MiddleCenter);
            Label(header.transform, "Score caption", "SCORE", new Vector4(.85f,.72f,.98f,.96f), 14, new Color(1,.72f,.78f), TextAnchor.MiddleRight);
            score = Label(header.transform, "Current score", "0", new Vector4(.85f,.23f,.98f,.78f), 37, Cream, TextAnchor.MiddleRight);
            best = Label(header.transform, "Personal best", "", new Vector4(.85f,.02f,.98f,.27f), 13, Cream, TextAnchor.MiddleRight);

            var footer = Panel(root, "Controls strip", new Vector4(0,0,1,.064f), Plum, false);
            Label(footer.transform, "Movement help", "WASD / ARROWS  Move", new Vector4(.02f,.1f,.29f,.9f), 18, Cream, TextAnchor.MiddleLeft);
            var track = Panel(footer.transform, "Dash cooldown track", new Vector4(.34f,.25f,.48f,.75f), new Color(1,1,1,.15f));
            dashFill = Panel(track.transform, "Dash charge", new Vector4(0,0,1,1), new Color(.95f,.61f,.70f)).GetComponent<Image>();
            dashLabel = Label(footer.transform, "Dash status", "SPACE  Dash ready", new Vector4(.50f,.1f,.71f,.9f), 18, Cream, TextAnchor.MiddleLeft);
            var mute = Button(footer.transform, "Sound toggle", "MUTE [M]", new Vector4(.76f,.1f,.87f,.9f), () => game.ToggleMute(), out muteLabel);
            mute.GetComponent<Image>().color = new Color(1,1,1,.10f);
            pauseButton = Button(footer.transform, "Pause", "PAUSE [ESC]", new Vector4(.88f,.1f,.98f,.9f), () => game.TogglePause(), out _).gameObject;
            pauseButton.GetComponent<Image>().color = new Color(1,1,1,.10f);

            var toastPanel = Panel(root, "Cookie reward toast", new Vector4(.23f,.795f,.77f,.85f), Plum);
            toastBackground = toastPanel.GetComponent<Image>();
            toast = Label(toastPanel.transform, "Reward text", "", new Vector4(.03f,.03f,.97f,.97f), 23, Cream, TextAnchor.MiddleCenter);
            overlay = Panel(root, "Start pause and results overlay", new Vector4(0,0,1,1), new Color(.12f,.035f,.08f,.67f), false).gameObject;
            overlay.GetComponent<Image>().raycastTarget = true;
            var panel = Panel(overlay.transform, "Bakery card", new Vector4(.5f,.5f,.5f,.5f), Cream);
            var rect = panel.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(790,610); rect.anchoredPosition = Vector2.zero;
            overlayTitle = Label(panel.transform, "Title", "COOKIE CATASTROPHE", new Vector4(.06f,.82f,.94f,.96f), 41, Plum, TextAnchor.MiddleCenter);
            overlaySubtitle = Label(panel.transform, "Subtitle", "", new Vector4(.06f,.73f,.94f,.82f), 22, Rose, TextAnchor.MiddleCenter);
            hero = Picture(panel.transform, "Fox or cookie portrait", game.fox.walkFrames[1], new Vector4(.07f,.45f,.25f,.72f));
            overlayRules = Label(panel.transform, "Rules or score breakdown", "", new Vector4(.29f,.44f,.94f,.72f), 25, Plum, TextAnchor.MiddleLeft);
            overlayBody = Label(panel.transform, "Instructions or result", "", new Vector4(.08f,.27f,.92f,.44f), 21, Plum, TextAnchor.MiddleCenter);
            Button(panel.transform, "Start resume or retry", "LET'S BAKE [ENTER]", new Vector4(.16f,.11f,.84f,.23f), () => { if (game.State == RoundState.Paused) game.TogglePause(); else game.StartRound(); }, out startLabel);
            overlayFooter = Label(panel.transform, "Keyboard help", "", new Vector4(.05f,.025f,.95f,.09f), 16, Plum, TextAnchor.MiddleCenter);
            RefreshOverlay();
        }
        void Update()
        {
            if (!game || !progress) return;
            stopwatch.text = "TIME  " + BakeryGame.FormatTime(game.ElapsedSeconds);
            fastest.text = "FASTEST  " + (game.FastestSeconds > 0 ? BakeryGame.FormatTime(game.FastestSeconds) : "--:--.--");
            progress.text = game.CookiesMade + " / " + game.CookieGoal;
            progress.color = game.CookiesMade >= game.CookieGoal ? new Color(.55f,.85f,.72f) : Cream;
            score.text = game.Score.ToString();
            best.text = "BEST  " + game.Best;
            orderTitle.text = "NEXT COOKIE: " + (game.RequestedFlavor == Ingredient.Bolt ? "BUBBLE-BOLT CRUNCH" : "SOCK-PICKLE SWIRL") + (game.Streak > 1 ? "   |   STREAK " + game.Streak : "");
            SetIngredient(0, Ingredient.Sock, game.HasSock, false);
            SetIngredient(1, Ingredient.Soap, game.HasSoap, false);
            SetIngredient(2, game.PickedFlavor ?? game.RequestedFlavor, game.PickedFlavor.HasValue, game.PickedFlavor.HasValue && game.PickedFlavor.Value != game.RequestedFlavor);
            dashFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.01f, game.fox.DashCharge), 1);
            dashLabel.text = game.fox.DashCharge >= .99f ? "SPACE  Dash ready" : "Dash recharging...";
            dashFill.color = game.fox.DashCharge >= .99f ? new Color(.55f,.85f,.72f) : new Color(.95f,.61f,.70f);
            muteLabel.text = game.Muted ? "SOUND ON [M]" : "MUTE [M]";
            pauseButton.SetActive(game.State == RoundState.Playing || game.State == RoundState.Paused);
            toast.text = game.Toast;
            toast.color = new Color(1,.96f,.87f, game.ToastAlpha);
            toastBackground.color = new Color(Plum.r,Plum.g,Plum.b, game.ToastAlpha * .92f);
            if (lastState != game.State) RefreshOverlay();
        }
        void SetIngredient(int index, Ingredient ingredient, bool collected, bool surprise)
        {
            ingredientIcons[index].sprite = game.ingredientSprites[(int)ingredient];
            string name = ingredient.ToString().ToUpperInvariant();
            ingredientLabels[index].text = name + (collected ? (surprise ? "\nA HAPPY TWIST" : "\nCOLLECTED") : "\nFIND IT");
            ingredientCards[index].color = collected ? (surprise ? new Color(.83f,.29f,.43f,.85f) : new Color(.18f,.52f,.44f,.9f)) : new Color(1,1,1,.1f);
        }
        void RefreshOverlay()
        {
            lastState = game.State;
            overlay.SetActive(game.State != RoundState.Playing);
            if (game.State == RoundState.Ready)
            {
                overlayTitle.text = "COOKIE CATASTROPHE";
                overlaySubtitle.text = "Make " + game.CookieGoal + " impossible cookies. Beat your best time!";
                hero.sprite = game.fox.walkFrames[1];
                overlayRules.text = "SOCK + SOAP + BOLT / PICKLE\nTouch one of each to collect.\nYour strange cookie bakes itself!";
                overlayBody.text = "Normal baking: failed. Customer satisfaction: somehow perfect!\nEvery cookie earns 100 points. Matching orders adds streak bonuses.";
                overlayFooter.text = "No time limit. Stopwatch starts when you begin. Pauses stop the clock.";
                startLabel.text = "LET'S BAKE  [ENTER]";
            }
            else if (game.State == RoundState.Paused)
            {
                overlayTitle.text = "TAKE A BREATHER";
                overlaySubtitle.text = "Stopwatch paused at " + BakeryGame.FormatTime(game.ElapsedSeconds);
                hero.sprite = game.fox.walkFrames[1];
                overlayRules.text = game.CookiesMade + " / " + game.CookieGoal + " cookies baked\n" + game.Score + " points\nNo rush. No time limit.";
                overlayBody.text = "Find a sock, soap and either a bolt or a pickle.\nOdd ingredients. Somehow delighted customers.";
                overlayFooter.text = "ESC resumes the round   |   M toggles sound";
                startLabel.text = "BACK TO BAKING  [ESC]";
            }
            else if (game.State == RoundState.Results)
            {
                overlayTitle.text = "FAILED SUCCESSFULLY!";
                overlaySubtitle.text = "TIME  " + BakeryGame.FormatTime(game.ElapsedSeconds) + "     |     FASTEST  " + BakeryGame.FormatTime(game.FastestSeconds);
                hero.sprite = game.cookieSprites[game.SurpriseCookies > 0 ? 1 : 0];
                overlayRules.text = game.CookiesMade + " / " + game.CookieGoal + " cookies delivered\n" + game.PerfectCookies + " absurd orders matched\n" + game.SurpriseCookies + " happy accidents";
                overlayBody.text = (game.IsNewTimeRecord ? "NEW FASTEST BATCH!  " : "") + game.Score + " points  |  Best score " + game.Best + "\nYou failed every rule of baking. The customers loved it!";
                overlayFooter.text = "ENTER or R to retry instantly   |   M toggles sound";
                startLabel.text = "BAKE AGAIN  [ENTER]";
            }
        }
        RectTransform Panel(Transform parent, string name, Vector4 anchors, Color color, bool round = true)
        {
            var rect = Rect(parent, name, anchors);
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            if (round) { image.sprite = Rounded(); image.type = Image.Type.Sliced; }
            return rect;
        }
        Image Picture(Transform parent, string name, Sprite sprite, Vector4 anchors)
        {
            var rect = Rect(parent,name,anchors); var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        Text Label(Transform parent, string name, string value, Vector4 anchors, int size, Color color, TextAnchor alignment)
        {
            var rect = Rect(parent,name,anchors); var label = rect.gameObject.AddComponent<Text>(); label.font = font; label.text = value; label.fontSize = size; label.color = color; label.alignment = alignment; label.raycastTarget = false;
            label.resizeTextForBestFit = true; label.resizeTextMinSize = Mathf.Max(11,size-6); label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
        RectTransform Button(Transform parent, string name, string value, Vector4 anchors, UnityEngine.Events.UnityAction action, out Text label)
        {
            var rect = Panel(parent,name,anchors,Rose); var image = rect.GetComponent<Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            var colors = button.colors; colors.highlightedColor = new Color(1,.88f,.9f); colors.pressedColor = new Color(.82f,.70f,.75f); button.colors = colors;
            label = Label(rect,name + " label",value,new Vector4(.03f,.04f,.97f,.96f),24,Cream,TextAnchor.MiddleCenter);
            return rect;
        }
        static RectTransform Rect(Transform parent, string name, Vector4 anchors)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.layer = 5; var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent,false);
            rect.anchorMin = new Vector2(anchors.x,anchors.y); rect.anchorMax = new Vector2(anchors.z,anchors.w); rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        static Sprite Rounded()
        {
            if (rounded) return rounded;
            const int size = 64, radius = 14;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false); texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size*size];
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                float dx = Mathf.Max(radius-x,0,x-(size-1-radius)), dy = Mathf.Max(radius-y,0,y-(size-1-radius));
                pixels[y*size+x] = new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)));
            }
            texture.SetPixels(pixels); texture.Apply();
            rounded = Sprite.Create(texture,new UnityEngine.Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
            return rounded;
        }
    }
}
