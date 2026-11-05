// imports (keyboard input and sprite sorting)
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace FoxAndFlour
{
    // require physics body for movement and collisions
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class FoxMotor : MonoBehaviour
    {
        //--------------------------------------------------
        // FOX VARIABLES
        //--------------------------------------------------
        // fox sprite, animation frames, and game references
        public SpriteRenderer visual;
        public SortingGroup depth;
        public Sprite[] walkFrames;
        // movement speed and dash settings
        public float walkSpeed = 4.5f;
        public float dashSpeed = 10.5f;
        public float dashDuration = .16f;
        public float dashCooldown = 1.25f;
        public BakeryGame game;
        // movement directions and timers
        Rigidbody2D body;
        Vector2 input, facing = Vector2.down, dashDirection;
        float dashLeft, cooldownLeft, animationClock, dustClock;
        int direction;
        // dash status and cooldown meter
        public bool IsDashing => dashLeft > 0;
        public float DashCharge => 1 - Mathf.Clamp01(cooldownLeft / dashCooldown);

        // get fox physics body
        void Awake() { body = GetComponent<Rigidbody2D>(); }
        //--------------------------------------------------
        // MOVEMENT AND DASH: UPDATE
        //--------------------------------------------------
        // update movement input and animation
        void Update()
        {
            // only allow movement while playing
            var keyboard = Keyboard.current;
            input = Vector2.zero;
            if (game && game.IsPlaying && keyboard != null)
            {
                // read WASD or arrow keys
                input.x = (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed ? 1 : 0);
                input.y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                // keep diagonal speed the same and update dash cooldown
                input = Vector2.ClampMagnitude(input, 1);
                cooldownLeft = Mathf.Max(0, cooldownLeft - Time.deltaTime);
                // remember where fox is facing
                if (input.sqrMagnitude > .01f) facing = input.normalized;
                // start dash if space is pressed and cooldown is finished
                if (keyboard.spaceKey.wasPressedThisFrame && cooldownLeft <= 0 && input.sqrMagnitude > .01f)
                {
                    // set dash direction and play sound and dust effect
                    dashDirection = input.normalized;
                    dashLeft = dashDuration;
                    cooldownLeft = dashCooldown;
                    game.PlaySound(BakerySound.Dash);
                    game.SpawnDust(transform.position + Vector3.up * .12f, 7);
                }
                // update dash timer and dust trail
                dashLeft = Mathf.Max(0, dashLeft - Time.deltaTime);
                if (IsDashing)
                {
                    dustClock -= Time.deltaTime;
                    if (dustClock <= 0) { game.SpawnDust(transform.position + Vector3.up * .12f, 2); dustClock = .035f; }
                }
            }
            // stop dash when not playing
            else { dashLeft = 0; }
            //--------------------------------------------------
            // FOX ANIMATION: STILL INSIDE UPDATE
            //--------------------------------------------------
            // choose animation direction (down, left, right, up)
            if (Mathf.Abs(facing.x) > Mathf.Abs(facing.y)) direction = facing.x < 0 ? 1 : 2;
            else direction = facing.y > 0 ? 3 : 0;
            // update walking animation, or hold standing frame
            bool moving = input.sqrMagnitude > .01f && game && game.IsPlaying;
            if (moving) animationClock += Time.deltaTime * (IsDashing ? 16 : 9);
            else animationClock = 1; // The contact pose is the idle pose in each row.
            // cycle through four frames for current direction
            if (visual && walkFrames != null && walkFrames.Length >= 16)
                visual.sprite = walkFrames[direction * 4 + ((int)animationClock % 4)];
            // update drawing order based on fox position
            if (depth) depth.sortingOrder = 1000 - Mathf.RoundToInt(transform.position.y * 50);
        }
        //--------------------------------------------------
        // PHYSICS MOVEMENT
        //--------------------------------------------------
        // move physics body (walk or dash) and handle wall collisions
        void FixedUpdate()
        {
            body.linearVelocity = game && game.IsPlaying ? (IsDashing ? dashDirection * dashSpeed : input * walkSpeed) : Vector2.zero;
        }
        //--------------------------------------------------
        // RESETTING FOX
        //--------------------------------------------------
        // reset fox position, facing direction, and dash timers
        public void ResetForRound(Vector2 position)
        {
            if (!body) body = GetComponent<Rigidbody2D>();
            body.position = position;
            body.linearVelocity = Vector2.zero;
            facing = Vector2.down;
            dashLeft = cooldownLeft = animationClock = 0;
        }
    }
}
