// imports (lists, keyboard input, sprite sorting)
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    // game states (start, playing, paused, results)
    public enum RoundState { Ready, Playing, Paused, Results }
    // sound effect names
    public enum BakerySound { Pickup, Dash, PerfectCookie, WrongIngredient, Finish, Click }

    public sealed class BakeryGame : MonoBehaviour
    {
        //--------------------------------------------------
        // INITIALIZING THE GAME: VARIABLES
        //--------------------------------------------------
        // fox and sprite references
        public FoxMotor fox;
        public Sprite[] ingredientSprites;
        public Sprite[] cookieSprites;
        public Sprite haloSprite;
        public Sprite dustSprite;
        // number of cookies needed to finish
        [Min(1)] public int cookieGoal = 5;
        public int CookieGoal => Mathf.Max(1, cookieGoal);
        // saved score and time keys (separate for each cookie goal)
        public const string BestKey = "FoxAndFlour.CookieGoal.BestScore.v2";
        string BestForGoal => BestKey + "." + CookieGoal;
        string FastestForGoal => "FoxAndFlour.CookieGoal.FastestSeconds.v1." + CookieGoal;
        // stopwatch variables
        double elapsedBeforeSegment, stopwatchStartedAt;
        bool stopwatchRunning;
        // stopwatch total (time played before pause plus current play time)
        public double ElapsedSeconds => elapsedBeforeSegment + (stopwatchRunning ? Time.unscaledTimeAsDouble - stopwatchStartedAt : 0);
        // fastest time and new record status
        public float FastestSeconds { get; private set; }
        public bool IsNewTimeRecord { get; private set; }
        //--------------------------------------------------
        // STOPWATCH: FORMAT AND STOP
        //--------------------------------------------------
        // format time as minutes, seconds, and hundredths
        public static string FormatTime(double seconds)
        {
            long hundredths = (long)System.Math.Floor(System.Math.Max(0, seconds) * 100);
            return (hundredths / 6000).ToString("00") + ":" + ((hundredths / 100) % 60).ToString("00") + "." + (hundredths % 100).ToString("00");
        }
        // stop stopwatch and save current time
        void StopStopwatch()
        {
            elapsedBeforeSegment = ElapsedSeconds;
            stopwatchRunning = false;
        }
        //--------------------------------------------------
        // GAME PROGRESS AND INGREDIENTS
        //--------------------------------------------------
        // score, cookies, and streak counters
        public RoundState State { get; private set; } = RoundState.Ready;
        public bool IsPlaying => State == RoundState.Playing;
        public int Score { get; private set; }
        public int Best { get; private set; }
        public int CleanOrders { get; private set; }
        public int BestStreak { get; private set; }
        bool cleanRecipe;
        public int Streak { get; private set; }
        // ingredients collected for current cookie
        public bool HasSock { get; private set; }
        public bool HasSoap { get; private set; }
        public Ingredient? PickedFlavor { get; private set; }
        public Ingredient RequestedFlavor { get; private set; } = Ingredient.Bolt;
        // sound setting and cookie message
        public bool Muted { get; private set; }
        public string Toast { get; private set; } = "";
        public float ToastAlpha => Mathf.Clamp01(toastLeft * 2);
        public int CookiesMade { get; private set; }
        // current pickups and open spawn positions
        readonly List<IngredientPickup> pickups = new List<IngredientPickup>();
        readonly List<Vector2> validSpawns = new List<Vector2>();
        // sound, ui, and delay variables
        AudioSource audioSource;
        AudioClip[] sounds;
        BakeryHUD hud;
        float nextRecipeIn, toastLeft, duplicateHintCooldown;
        Transform pickupRoot, effectRoot;
        // possible ingredient positions around bakery
        static readonly Vector2[] SpawnPoints = {
            new Vector2(1.2f,1.1f), new Vector2(2.1f,2.35f), new Vector2(6.3f,1.3f), new Vector2(9.6f,1.3f), new Vector2(14.3f,2.5f),
            new Vector2(2.8f,3.3f), new Vector2(5.8f,3.5f), new Vector2(8,3.15f), new Vector2(10.2f,3.5f), new Vector2(13.7f,3.4f),
            new Vector2(2.85f,5.5f), new Vector2(13.65f,5.5f), new Vector2(2.85f,7.25f), new Vector2(5.4f,7.25f), new Vector2(10.8f,7.25f), new Vector2(13.4f,7.25f)
        };
        //--------------------------------------------------
        // INITIALIZING THE GAME: SOUND AND UI
        //--------------------------------------------------
        // set up game when scene loads
        void Awake()
        {
            // load saved records and sound setting
            Best = PlayerPrefs.GetInt(BestForGoal, 0);
            FastestSeconds = PlayerPrefs.GetFloat(FastestForGoal, 0);
            Muted = PlayerPrefs.GetInt("FoxAndFlour.Muted.v1", 0) == 1;
            // set up sound player (same volume throughout bakery)
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0;
            audioSource.volume = .30f;
            // create sound effects with different pitches
            sounds = new[] { Tone("Pickup", .10f, 660, 990), Tone("Dash", .12f, 420, 160), Tone("Perfect cookie", .32f, 523, 784, true), Tone("Wrong ingredient", .12f, 220, 160), Tone("Round finished", .50f, 784, 392, true), Tone("Click", .07f, 440, 550) };
            // group pickups and effects, create ui, and connect fox
            pickupRoot = new GameObject("Live ingredient pickups").transform;
            effectRoot = new GameObject("Sock and pickup effects").transform;
            hud = gameObject.AddComponent<BakeryHUD>();
            hud.Build(this);
            fox.game = this;
        }
        //--------------------------------------------------
        // CHECKING SPAWN POSITIONS
        //--------------------------------------------------
        // check ingredient spawn positions at start
        void Start()
        {
            // update collider positions before checking
            Physics2D.SyncTransforms();
            // check each position for furniture or walls
            foreach (var point in SpawnPoints)
            {
                bool blocked = false;
                foreach (var hit in Physics2D.OverlapCircleAll(point, .42f))
                    if (!hit.isTrigger && !hit.GetComponent<FoxMotor>()) { blocked = true; break; }
                if (!blocked) validSpawns.Add(point);
            }
            // check that at least four spawn positions are available
            if (validSpawns.Count < 4) Debug.LogError("The bakery needs at least four reachable ingredient positions.");
        }
        //--------------------------------------------------
        // UPDATING THE GAME
        //--------------------------------------------------
        // update game each frame
        void Update()
        {
            // check mute, pause, start, and retry keys
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.mKey.wasPressedThisFrame) ToggleMute();
                if (keyboard.escapeKey.wasPressedThisFrame && (State == RoundState.Playing || State == RoundState.Paused)) TogglePause();
                if ((keyboard.enterKey.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame) && (State == RoundState.Ready || State == RoundState.Results)) StartRound();
            }
            // pause game delays when not playing
            if (!IsPlaying) return;
            toastLeft = Mathf.Max(0, toastLeft - Time.deltaTime);
            duplicateHintCooldown = Mathf.Max(0, duplicateHintCooldown - Time.deltaTime);
            // wait before next cookie or results screen
            if (nextRecipeIn > 0)
            {
                nextRecipeIn -= Time.deltaTime;
                if (nextRecipeIn <= 0)
                {
                    if (CookiesMade >= CookieGoal) EndRound();
                    else BeginRecipe();
                }
            }
        }
        //--------------------------------------------------
        // STARTING AND RESTARTING BATCH
        //--------------------------------------------------
        // start or restart batch
        public void StartRound()
        {
            Best = PlayerPrefs.GetInt(BestForGoal, 0);
            FastestSeconds = PlayerPrefs.GetFloat(FastestForGoal, 0);
            // remove old pickups and effects
            ClearPickups();
            foreach (Transform effect in effectRoot) Destroy(effect.gameObject);
            // reset score, streak, and stopwatch
            Score = CookiesMade = CleanOrders = Streak = BestStreak = 0;
            duplicateHintCooldown = 0;
            elapsedBeforeSegment = 0;
            stopwatchStartedAt = Time.unscaledTimeAsDouble;
            stopwatchRunning = true;
            IsNewTimeRecord = false;
            // reset fox position and load first ingredients
            toastLeft = nextRecipeIn = 0;
            State = RoundState.Playing;
            fox.ResetForRound(new Vector2(8, 1.15f));
            BeginRecipe();
            PlaySound(BakerySound.Click);
        }
        //--------------------------------------------------
        // PAUSE AND SOUND SETTINGS
        //--------------------------------------------------
        // pause or continue game (also pauses stopwatch)
        public void TogglePause()
        {
            if (State == RoundState.Playing)
            {
                StopStopwatch();
                State = RoundState.Paused;
            }
            else if (State == RoundState.Paused)
            {
                State = RoundState.Playing;
                stopwatchStartedAt = Time.unscaledTimeAsDouble;
                stopwatchRunning = CookiesMade < CookieGoal;
            }
            PlaySound(BakerySound.Click);
        }
        // toggle sound and save setting
        public void ToggleMute()
        {
            Muted = !Muted;
            PlayerPrefs.SetInt("FoxAndFlour.Muted.v1", Muted ? 1 : 0);
            PlayerPrefs.Save();
            PlaySound(BakerySound.Click);
        }
        //--------------------------------------------------
        // INGREDIENTS AND COLLECTION
        //--------------------------------------------------
        // reset ingredients and choose bolt or pickle
        void BeginRecipe()
        {
            cleanRecipe = true;
            HasSock = HasSoap = false;
            PickedFlavor = null;
            RequestedFlavor = Random.value < .5f ? Ingredient.Bolt : Ingredient.Pickle;
            SpawnBatch();
        }
        // check if ingredient is wrong for current cookie
        public bool IsWrongIngredient(Ingredient ingredient) =>
            (ingredient == Ingredient.Bolt || ingredient == Ingredient.Pickle) && ingredient != RequestedFlavor;
        // try to collect ingredient
        public bool TryCollect(Ingredient ingredient)
        {
            // ignore pickups while paused, between cookies, or after finishing
            if (!IsPlaying || nextRecipeIn > 0 || CookiesMade >= CookieGoal) return false;
            // wrong ingredient resets streak and current cookie bonus
            if (IsWrongIngredient(ingredient))
            {
                cleanRecipe = false;
                Streak = 0;
                // show warning and play sound (with short delay between warnings)
                if (duplicateHintCooldown <= 0)
                {
                    ShowToast("Wrong ingredient - streak reset", 1.2f);
                    PlaySound(BakerySound.WrongIngredient);
                    duplicateHintCooldown = 1.2f;
                }
                return false;
            }
            // ignore ingredients already collected
            if ((ingredient == Ingredient.Sock && HasSock) || (ingredient == Ingredient.Soap && HasSoap) || ((ingredient == Ingredient.Bolt || ingredient == Ingredient.Pickle) && PickedFlavor.HasValue)) return false;
            // mark ingredient as collected and check if cookie is ready
            if (ingredient == Ingredient.Sock) HasSock = true;
            else if (ingredient == Ingredient.Soap) HasSoap = true;
            else
            {
                PickedFlavor = ingredient;
            }
            PlaySound(BakerySound.Pickup);
            if (HasSock && HasSoap && PickedFlavor.HasValue) CompleteCookie();
            return true;
        }
        //--------------------------------------------------
        // MAKING COOKIES AND ADDING POINTS
        //--------------------------------------------------
        // make cookie after collecting all three ingredients
        void CompleteCookie()
        {
            // stop stopwatch on last cookie and update cookie count
            if (CookiesMade + 1 >= CookieGoal) StopStopwatch();
            CookiesMade++;
            // update correct order count and longest streak
            if (cleanRecipe)
            {
                CleanOrders++;
                Streak++;
                BestStreak = Mathf.Max(BestStreak, Streak);
            }
            else Streak = 0;
            // 100 points per cookie, then +10, +20, or +30 for consecutive correct orders
            int points = 100 + Mathf.Clamp(Streak - 1, 0, 3) * 10;
            Score += points;
            // show cookie points and play sound effect
            ShowToast("cookie made +" + points, 2.3f);
            PlaySound(BakerySound.PerfectCookie);
            SpawnDust(fox.transform.position + Vector3.up * .3f, 10);
            // show floating cookie above fox
            var reward = new GameObject("Fresh cookie reward", typeof(SpriteRenderer), typeof(FlourPuff));
            reward.transform.SetParent(effectRoot, false);
            reward.transform.position = fox.transform.position + Vector3.up * .85f;
            // choose cookie sprite and draw above fox
            var rewardRenderer = reward.GetComponent<SpriteRenderer>();
            rewardRenderer.sprite = cookieSprites[PickedFlavor.Value == Ingredient.Pickle ? 1 : 0];
            rewardRenderer.sortingOrder = 1200;
            // set cookie size, upward movement, and fade time
            reward.transform.localScale = Vector3.one * (.6f / Mathf.Max(rewardRenderer.sprite.bounds.size.x, rewardRenderer.sprite.bounds.size.y));
            reward.GetComponent<FlourPuff>().velocity = Vector2.up * .5f;
            reward.GetComponent<FlourPuff>().lifetime = .8f;
            // short delay before next ingredients or results screen
            nextRecipeIn = CookiesMade >= CookieGoal ? 1.8f : .65f;
            ClearPickups();
        }
        //--------------------------------------------------
        // FINISHING THE GAME
        //--------------------------------------------------
        // finish batch and show results
        void EndRound()
        {
            StopStopwatch();
            State = RoundState.Results;
            // save fastest time if this batch was quicker
            if (CookiesMade >= CookieGoal && (FastestSeconds <= 0 || ElapsedSeconds < FastestSeconds))
            {
                FastestSeconds = (float)ElapsedSeconds;
                IsNewTimeRecord = true;
                PlayerPrefs.SetFloat(FastestForGoal, FastestSeconds);
                PlayerPrefs.Save();
            }
            ClearPickups();
            // save best score and play finishing sound
            if (Score > Best) { Best = Score; PlayerPrefs.SetInt(BestForGoal, Best); PlayerPrefs.Save(); }
            PlaySound(BakerySound.Finish);
        }
        // set message and how long it stays onscreen
        void ShowToast(string message, float seconds) { Toast = message; toastLeft = seconds; }
        //--------------------------------------------------
        // SPAWNING INGREDIENTS
        //--------------------------------------------------
        // spawn ingredients for next cookie
        void SpawnBatch()
        {
            ClearPickups();
            if (validSpawns.Count < 4) return;
            // copy available positions and track chosen positions
            var choices = new List<Vector2>(validSpawns);
            var selected = new List<Vector2>();
            // choose four positions away from fox and other ingredients
            for (int i = 0; i < 4; i++)
            {
                Vector2 point = choices[0];
                for (int attempt = 0; attempt < choices.Count * 2; attempt++)
                {
                    point = choices[Random.Range(0, choices.Count)];
                    bool close = Vector2.Distance(point, fox.transform.position) < 1.15f;
                    foreach (var previous in selected) if (Vector2.Distance(point, previous) < 1.75f) close = true;
                    if (!close) break;
                }
                // save chosen position and spawn ingredient
                selected.Add(point); choices.Remove(point);
                SpawnPickup((Ingredient)i, point);
            }
        }
        //--------------------------------------------------
        // CREATING INGREDIENT PICKUPS
        //--------------------------------------------------
        // create an ingredient pickup
        void SpawnPickup(Ingredient ingredient, Vector2 point)
        {
            // set pickup position and connect it to game
            var go = new GameObject(ingredient + " pickup", typeof(SortingGroup), typeof(CircleCollider2D), typeof(IngredientPickup));
            go.transform.SetParent(pickupRoot, false);
            go.transform.position = point;
            var pickup = go.GetComponent<IngredientPickup>();
            pickup.ingredient = ingredient; pickup.game = this;
            // set drawing order and trigger collider
            pickup.depth = go.GetComponent<SortingGroup>();
            pickup.depth.sortingOrder = 1000 - Mathf.RoundToInt(point.y * 50) + 2;
            var collider = go.GetComponent<CircleCollider2D>(); collider.radius = .32f; collider.isTrigger = true;
            // create glow underneath ingredient
            var halo = new GameObject("Collectible glow", typeof(SpriteRenderer));
            halo.transform.SetParent(go.transform, false);
            halo.transform.localPosition = new Vector3(0, .08f, 0);
            var haloRenderer = halo.GetComponent<SpriteRenderer>(); haloRenderer.sprite = haloSprite; haloRenderer.sortingOrder = 0;
            haloRenderer.color = ingredient == Ingredient.Pickle ? new Color(1, .52f, .68f, .55f) : new Color(1, .88f, .45f, .6f);
            halo.transform.localScale = new Vector3(.8f / haloSprite.bounds.size.x, .48f / haloSprite.bounds.size.y, 1);
            // add ingredient sprite and set its size
            var icon = new GameObject("Ingredient icon", typeof(SpriteRenderer)); icon.transform.SetParent(go.transform, false); icon.transform.localPosition = new Vector3(0, .29f, 0);
            var renderer = icon.GetComponent<SpriteRenderer>(); renderer.sprite = ingredientSprites[(int)ingredient]; renderer.sortingOrder = 1;
            float size = .57f / Mathf.Max(renderer.sprite.bounds.size.x, renderer.sprite.bounds.size.y);
            icon.transform.localScale = Vector3.one * size;
            // save icon reference and add pickup to list
            pickup.icon = icon.transform;
            pickups.Add(pickup);
        }
        //--------------------------------------------------
        // REMOVING PICKUPS
        //--------------------------------------------------
        // remove collected ingredient from pickup list
        public void RemovePickup(IngredientPickup pickup) { pickups.Remove(pickup); }
        // clear all remaining pickups
        void ClearPickups()
        {
            foreach (var pickup in pickups) if (pickup) { pickup.gameObject.SetActive(false); Destroy(pickup.gameObject); }
            pickups.Clear();
        }
        //--------------------------------------------------
        // DUST EFFECTS
        //--------------------------------------------------
        // create dust effects
        public void SpawnDust(Vector3 position, int count)
        {
            if (!dustSprite) return;
            for (int i = 0; i < count; i++)
            {
                // set puff size and random movement
                var go = new GameObject("Sock puff", typeof(SpriteRenderer), typeof(FlourPuff)); go.transform.SetParent(effectRoot, false); go.transform.position = position;
                float size = Random.Range(.09f, .19f); go.transform.localScale = Vector3.one * (size / dustSprite.bounds.size.x);
                var renderer = go.GetComponent<SpriteRenderer>(); renderer.sprite = dustSprite; renderer.sortingOrder = 1100;
                go.GetComponent<FlourPuff>().velocity = Random.insideUnitCircle * .7f;
            }
        }
        //--------------------------------------------------
        // SOUND EFFECTS
        //--------------------------------------------------
        // play sound if sound is on
        public void PlaySound(BakerySound sound) { if (!Muted && sounds != null) audioSource.PlayOneShot(sounds[(int)sound]); }
        // generate sound effect from a wave
        static AudioClip Tone(string name, float duration, float from, float to, bool chord = false)
        {
            // set sample rate and sound length
            const int rate = 22050;
            var data = new float[Mathf.CeilToInt(duration * rate)];
            float phase = 0;
            // loop through sound samples
            for (int i = 0; i < data.Length; i++)
            {
                float t = i / (float)data.Length;
                // change pitch and create sine wave
                phase += Mathf.Lerp(from, to, t) * Mathf.PI * 2 / rate;
                float wave = Mathf.Sin(phase);
                // mix extra notes and fade sound out
                if (chord) wave = (wave + .5f * Mathf.Sin(phase * 1.25f) + .35f * Mathf.Sin(phase * 1.5f)) / 1.85f;
                data[i] = wave * Mathf.Sin(Mathf.PI * Mathf.Min(t * 12, 1) * .5f) * Mathf.Pow(1 - t, 2) * .7f;
            }
            // create audio clip from samples
            var clip = AudioClip.Create(name, data.Length, 1, rate, false); clip.SetData(data, 0); return clip;
        }
        // remove generated sounds when game object is destroyed
        void OnDestroy() { if (sounds != null) foreach (var clip in sounds) if (clip) Destroy(clip); }
    }
}
