// imports (ui, buttons, keyboard input)
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace FoxAndFlour
{
    public sealed class BakeryHUD : MonoBehaviour
    {
        //--------------------------------------------------
        // UI VARIABLES
        //--------------------------------------------------
        // game reference, font, labels, and images
        BakeryGame game;
        Font font;
        Text stopwatch, fastest, progress, score, best, dashLabel, toast, muteLabel;
        Text overlayTitle, overlaySubtitle, overlayRules, overlayBody, overlayFooter, startLabel;
        Image dashFill, toastBackground, hero;
        GameObject overlay, pauseButton;
        // ingredient cards (three slots)
        readonly Text[] ingredientLabels = new Text[3];
        readonly Image[] ingredientIcons = new Image[3], ingredientCards = new Image[3];
        // ui colors and rounded panel sprite
        static Sprite rounded;
        static readonly Color Plum = new Color(.23f, .105f, .17f);
        static readonly Color Cream = new Color(1, .96f, .87f);
        static readonly Color Rose = new Color(.87f, .32f, .48f);
        static readonly Color Teal = new Color(.12f, .49f, .43f);
        // last screen shown
        RoundState lastState = (RoundState)(-1);

        //--------------------------------------------------
        // CREATING THE UI
        //--------------------------------------------------
        // create ui and connect to game
        public void Build(BakeryGame controller)
        {
            // set game reference and font
            game = controller;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // create canvas for ui
            var canvasGo = new GameObject("Cookie Catastrophe UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.layer = 5;
            // set ui drawing order and reference screen size
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f;
            // set up button input if needed
            var root = canvasGo.transform;
            if (!Object.FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("UI Event System", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            //--------------------------------------------------
            // TOP BAR: STILL INSIDE BUILD
            //--------------------------------------------------
            // create top bar (title, time, ingredients, cookies, score)
            var header = Panel(root, "Top HUD", new Vector4(0,.872f,1,1), Plum, false);
            Label(header.transform, "Game title", "COOKIE CATASTROPHE", new Vector4(.02f,.66f,.20f,.98f), 20, Cream, TextAnchor.MiddleLeft);
            stopwatch = Label(header.transform, "Stopwatch", "TIME  00:00.00", new Vector4(.02f,.22f,.20f,.68f), 29, Cream, TextAnchor.MiddleLeft);
            fastest = Label(header.transform, "Fastest batch", "FASTEST  --:--.--", new Vector4(.02f,.02f,.20f,.25f), 13, new Color(1,.72f,.78f), TextAnchor.MiddleLeft);
            // create three ingredient cards
            for (int i = 0; i < 3; i++)
            {
                // set card position, icon, and label
                float x = .22f + i * .145f;
                var card = Panel(header.transform, "Recipe ingredient " + i, new Vector4(x,.12f,x+.135f,.67f), new Color(1,1,1,.10f));
                ingredientCards[i] = card.GetComponent<Image>();
                ingredientIcons[i] = Picture(card.transform, "Icon", null, new Vector4(.04f,.12f,.30f,.88f));
                ingredientLabels[i] = Label(card.transform, "Name and progress", "", new Vector4(.34f,.08f,.97f,.92f), 17, Cream, TextAnchor.MiddleLeft);
            }
            // create cookie counter and score display
            Label(header.transform, "Goal caption", "COOKIES", new Vector4(.71f,.72f,.82f,.96f), 14, new Color(1,.72f,.78f), TextAnchor.MiddleCenter);
            progress = Label(header.transform, "Cookies made", "0 / 5", new Vector4(.71f,.07f,.82f,.76f), 46, Cream, TextAnchor.MiddleCenter);
            Label(header.transform, "Score caption", "SCORE", new Vector4(.85f,.72f,.98f,.96f), 14, new Color(1,.72f,.78f), TextAnchor.MiddleRight);
            score = Label(header.transform, "Current score", "0", new Vector4(.85f,.23f,.98f,.78f), 37, Cream, TextAnchor.MiddleRight);
            best = Label(header.transform, "Personal best", "", new Vector4(.85f,.02f,.98f,.27f), 13, Cream, TextAnchor.MiddleRight);

            //--------------------------------------------------
            // CONTROLS: STILL INSIDE BUILD
            //--------------------------------------------------
            // create bottom controls and dash bar
            var footer = Panel(root, "Controls strip", new Vector4(0,0,1,.064f), Plum, false);
            Label(footer.transform, "Movement help", "Move [WASD or Arrow Keys]", new Vector4(.02f,.1f,.29f,.9f), 18, Cream, TextAnchor.MiddleLeft);
            var track = Panel(footer.transform, "Dash cooldown track", new Vector4(.34f,.25f,.48f,.75f), new Color(1,1,1,.15f));
            dashFill = Panel(track.transform, "Dash charge", new Vector4(0,0,1,1), new Color(.95f,.61f,.70f)).GetComponent<Image>();
            dashLabel = Label(footer.transform, "Dash status", "Dash [Space]", new Vector4(.50f,.1f,.71f,.9f), 18, Cream, TextAnchor.MiddleLeft);
            // create mute and pause buttons
            var mute = Button(footer.transform, "Sound toggle", "Mute [M]", new Vector4(.76f,.1f,.87f,.9f), () => game.ToggleMute(), out muteLabel);
            mute.GetComponent<Image>().color = new Color(1,1,1,.10f);
            pauseButton = Button(footer.transform, "Pause", "Pause [ESC]", new Vector4(.88f,.1f,.98f,.9f), () => game.TogglePause(), out _).gameObject;
            pauseButton.GetComponent<Image>().color = new Color(1,1,1,.10f);

            //--------------------------------------------------
            // COOKIE MESSAGE AND MENUS: STILL INSIDE BUILD
            //--------------------------------------------------
            // create cookie points message
            var toastPanel = Panel(root, "Cookie reward toast", new Vector4(.23f,.795f,.77f,.85f), Plum);
            toastBackground = toastPanel.GetComponent<Image>();
            toast = Label(toastPanel.transform, "Reward text", "", new Vector4(.03f,.03f,.97f,.97f), 23, Cream, TextAnchor.MiddleCenter);
            // create menu background and block clicks behind it
            overlay = Panel(root, "Start pause and results overlay", new Vector4(0,0,1,1), new Color(.12f,.035f,.08f,.67f), false).gameObject;
            overlay.GetComponent<Image>().raycastTarget = true;
            // create centered menu card and text
            var panel = Panel(overlay.transform, "Bakery card", new Vector4(.5f,.5f,.5f,.5f), Cream);
            var rect = panel.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(790,610); rect.anchoredPosition = Vector2.zero;
            overlayTitle = Label(panel.transform, "Title", "COOKIE CATASTROPHE", new Vector4(.06f,.82f,.94f,.96f), 41, Plum, TextAnchor.MiddleCenter);
            overlaySubtitle = Label(panel.transform, "Subtitle", "", new Vector4(.06f,.73f,.94f,.82f), 22, Rose, TextAnchor.MiddleCenter);
            // add fox image and instructions
            hero = Picture(panel.transform, "Fox or cookie portrait", game.fox.walkFrames[1], new Vector4(.07f,.45f,.25f,.72f));
            overlayRules = Label(panel.transform, "Rules or score breakdown", "", new Vector4(.29f,.44f,.94f,.72f), 25, Plum, TextAnchor.MiddleLeft);
            overlayBody = Label(panel.transform, "Instructions or result", "", new Vector4(.08f,.27f,.92f,.44f), 21, Plum, TextAnchor.MiddleCenter);
            // create start button (also used for continue and retry)
            Button(panel.transform, "Start resume or retry", "LET'S BAKE [ENTER]", new Vector4(.16f,.11f,.84f,.23f), () => { if (game.State == RoundState.Paused) game.TogglePause(); else game.StartRound(); }, out startLabel);
            overlayFooter = Label(panel.transform, "Keyboard help", "", new Vector4(.05f,.025f,.95f,.09f), 16, Plum, TextAnchor.MiddleCenter);
            RefreshOverlay();
        }
        //--------------------------------------------------
        // UPDATING THE UI
        //--------------------------------------------------
        // update ui each frame
        void Update()
        {
            // update stopwatch and cookie progress after ui is created
            if (!game || !progress) return;
            stopwatch.text = "TIME  " + BakeryGame.FormatTime(game.ElapsedSeconds);
            fastest.text = "FASTEST  " + (game.FastestSeconds > 0 ? BakeryGame.FormatTime(game.FastestSeconds) : "--:--.--");
            progress.text = game.CookiesMade + " / " + game.CookieGoal;
            progress.color = game.CookiesMade >= game.CookieGoal ? new Color(.55f,.85f,.72f) : Cream;
            // update score and ingredient cards
            score.text = game.Score.ToString();
            best.text = "BEST  " + game.Best;
            SetIngredient(0, Ingredient.Sock, game.HasSock);
            SetIngredient(1, Ingredient.Soap, game.HasSoap);
            SetIngredient(2, game.RequestedFlavor, game.PickedFlavor.HasValue);
            // update dash bar and ready message
            dashFill.rectTransform.anchorMax = new Vector2(Mathf.Max(.01f, game.fox.DashCharge), 1);
            dashLabel.text = game.fox.DashCharge >= .99f ? "Dash [SPACE]" : "Dash recharging...";
            dashFill.color = game.fox.DashCharge >= .99f ? new Color(.55f,.85f,.72f) : new Color(.95f,.61f,.70f);
            // update sound button and pause button visibility
            muteLabel.text = game.Muted ? "SOUND ON [M]" : "MUTE [M]";
            pauseButton.SetActive(game.State == RoundState.Playing || game.State == RoundState.Paused);
            // update cookie message and fade it out
            toast.text = game.Toast;
            toast.color = new Color(1,.96f,.87f, game.ToastAlpha);
            toastBackground.color = new Color(Plum.r,Plum.g,Plum.b, game.ToastAlpha * .92f);
            // update menu when game state changes
            if (lastState != game.State) RefreshOverlay();
        }
        //--------------------------------------------------
        // INGREDIENT CARD DISPLAY
        //--------------------------------------------------
        // update ingredient icon, name, and collected color
        void SetIngredient(int index, Ingredient ingredient, bool collected)
        {
            ingredientIcons[index].sprite = game.ingredientSprites[(int)ingredient];
            string name = ingredient.ToString().ToUpperInvariant();
            ingredientLabels[index].text = name + (collected ? "\nCOLLECTED" : "\nFIND IT");
            ingredientCards[index].color = collected ? new Color(.18f,.52f,.44f,.9f) : new Color(1,1,1,.1f);
        }
        //--------------------------------------------------
        // START, PAUSE, AND RESULTS SCREENS
        //--------------------------------------------------
        // show menu for current game state
        void RefreshOverlay()
        {
            lastState = game.State;
            overlay.SetActive(game.State != RoundState.Playing);
            // start screen text
            if (game.State == RoundState.Ready)
            {
                overlayTitle.text = "COOKIE CATASTROPHE";
                overlaySubtitle.text = "Make " + game.CookieGoal + " cookies. Beat your best time!";
                hero.sprite = game.fox.walkFrames[1];
                overlayRules.text = "Collect ingredients listed at top!\nYour cookie that should not taste good but will bake anyways!";
                overlayBody.text = "Every cookie earns 100 points. Not passing incorrect ingredients consecutively earns you bonus points!";
                overlayFooter.text = "Try to make 5 cookies as fast as possible!";
                startLabel.text = "START  [ENTER]";
            }
            // pause screen text
            else if (game.State == RoundState.Paused)
            {
                overlayTitle.text = "PAUSE";
                overlaySubtitle.text = "Paused at " + BakeryGame.FormatTime(game.ElapsedSeconds);
                hero.sprite = game.fox.walkFrames[1];
                overlayRules.text = game.CookiesMade + " / " + game.CookieGoal + " cookies baked\n" + game.Score + " points";
                overlayBody.text = "Collect ingredients listed at top!\nYour cookie that should not taste good will bake anyways!";
                overlayFooter.text = "ESC resumes the round   |   M toggles sound";
                startLabel.text = "CONTINUE  [ESC]";
            }
            // results screen text
            else if (game.State == RoundState.Results)
            {
                overlayTitle.text = "FAILED SUCCESSFULLY!";
                overlaySubtitle.text = "TIME  " + BakeryGame.FormatTime(game.ElapsedSeconds) + "     |     FASTEST  " + BakeryGame.FormatTime(game.FastestSeconds);
                hero.sprite = game.cookieSprites[game.PickedFlavor == Ingredient.Pickle ? 1 : 0];
                overlayRules.text = game.CookiesMade + " / " + game.CookieGoal + " cookies delivered\n" + game.CleanOrders + " orders without wrong ingredients\nBest streak: " + game.BestStreak;
                overlayBody.text = (game.IsNewTimeRecord ? "NEW FASTEST BATCH!  " : "") + game.Score + " points  |  Best score " + game.Best;
                overlayFooter.text = "ENTER or R to retry instantly   |   M toggles sound";
                startLabel.text = "PLAY AGAIN  [ENTER]";
            }
        }
        //--------------------------------------------------
        // UI HELPERS: PANELS, IMAGES, TEXT, AND BUTTONS
        //--------------------------------------------------
        // create background panel (optionally rounded)
        RectTransform Panel(Transform parent, string name, Vector4 anchors, Color color, bool round = true)
        {
            var rect = Rect(parent, name, anchors);
            var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false;
            if (round) { image.sprite = Rounded(); image.type = Image.Type.Sliced; }
            return rect;
        }
        // create picture and keep its proportions
        Image Picture(Transform parent, string name, Sprite sprite, Vector4 anchors)
        {
            var rect = Rect(parent,name,anchors); var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; image.preserveAspect = true; image.raycastTarget = false; return image;
        }
        // create text label
        Text Label(Transform parent, string name, string value, Vector4 anchors, int size, Color color, TextAnchor alignment)
        {
            var rect = Rect(parent,name,anchors); var label = rect.gameObject.AddComponent<Text>(); label.font = font; label.text = value; label.fontSize = size; label.color = color; label.alignment = alignment; label.raycastTarget = false;
            // adjust text size to fit label
            label.resizeTextForBestFit = true; label.resizeTextMinSize = Mathf.Max(11,size-6); label.resizeTextMaxSize = size;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
            return label;
        }
        // create button and connect click action
        RectTransform Button(Transform parent, string name, string value, Vector4 anchors, UnityEngine.Events.UnityAction action, out Text label)
        {
            var rect = Panel(parent,name,anchors,Rose); var image = rect.GetComponent<Image>(); image.raycastTarget = true;
            var button = rect.gameObject.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            // set button colors and add label
            var colors = button.colors; colors.highlightedColor = new Color(1,.88f,.9f); colors.pressedColor = new Color(.82f,.70f,.75f); button.colors = colors;
            label = Label(rect,name + " label",value,new Vector4(.03f,.04f,.97f,.96f),24,Cream,TextAnchor.MiddleCenter);
            return rect;
        }
        // set ui position using anchors
        static RectTransform Rect(Transform parent, string name, Vector4 anchors)
        {
            var go = new GameObject(name,typeof(RectTransform)); go.layer = 5; var rect = go.GetComponent<RectTransform>(); rect.SetParent(parent,false);
            rect.anchorMin = new Vector2(anchors.x,anchors.y); rect.anchorMax = new Vector2(anchors.z,anchors.w); rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
        //--------------------------------------------------
        // ROUNDED PANEL BACKGROUND
        //--------------------------------------------------
        // create rounded background sprite
        static Sprite Rounded()
        {
            // reuse sprite or create new texture
            if (rounded) return rounded;
            const int size = 64, radius = 14;
            var texture = new Texture2D(size,size,TextureFormat.RGBA32,false); texture.filterMode = FilterMode.Bilinear;
            var pixels = new Color[size*size];
            // set corner transparency for each pixel
            for (int y=0;y<size;y++) for (int x=0;x<size;x++)
            {
                float dx = Mathf.Max(radius-x,0,x-(size-1-radius)), dy = Mathf.Max(radius-y,0,y-(size-1-radius));
                pixels[y*size+x] = new Color(1,1,1,Mathf.Clamp01(radius-Mathf.Sqrt(dx*dx+dy*dy)));
            }
            // create sprite and set borders for rounded corners
            texture.SetPixels(pixels); texture.Apply();
            rounded = Sprite.Create(texture,new UnityEngine.Rect(0,0,size,size),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(radius,radius,radius,radius));
            return rounded;
        }
    }
}
