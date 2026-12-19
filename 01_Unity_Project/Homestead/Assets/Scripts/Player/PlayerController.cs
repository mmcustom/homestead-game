using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum MovementState { Idle, Walking, Sprinting, Crouching, Jumping }

[Serializable]
public struct PlayerSaveData
{
    public Vector3 position;
    public float yaw;
    public float pitch;
    public float stamina;
    public bool crouched;
}

// First_Person_Controller.md: walk, sprint (stamina + fatigue cost, less stealthy), crouch (slower, less visible),
// jump (a small grounded hop), context-sensitive interaction, encumbrance slowdown, first-person camera only, and
// discovery by proximity (DiscoverySite triggers) and line of sight. Swimming isn't in Alpha 0.1 scope.
//
// Jump (confirmed 2026-09-25): a functional hop for clearing logs, rocks, low fences and creek edges — never a
// platforming jump. About half a metre, a short snappy arc under the controller's strong gravity, and the take-off
// momentum is kept with only slight steering in the air. Costs stamina like a burst of sprinting; not while crouched,
// lower when heavily loaded, and impossible at the carry limit.
[RequireComponent(typeof(CharacterController))]
public class PlayerController : MonoBehaviour, ISaveable
{
    [Header("References")]
    [Tooltip("The first-person camera, a child of this object.")]
    [SerializeField] Transform cameraTransform;
    [Tooltip("Optional. Defaults to the project-wide input actions.")]
    [SerializeField] InputActionAsset inputActions;

    // All values below are tuning defaults — the design docs describe the states, not the numbers.
    [Header("Movement (m/s)")]
    [SerializeField, Min(0f)] float walkSpeed = 2.5f;
    [SerializeField, Min(0f)] float sprintSpeed = 5f;
    [SerializeField, Min(0f)] float crouchSpeed = 1.3f;
    [Tooltip("How quickly speed changes, in m/s². Lower feels heavier.")]
    [SerializeField, Min(0.1f)] float acceleration = 12f;
    [SerializeField, Min(0f)] float gravity = 20f;
    [Tooltip("Speed multiplier at full encumbrance (InventoryManager.Encumbrance = 1). Sprinting is also impossible then.")]
    [SerializeField, Range(0.1f, 1f)] float fullyEncumberedSpeedMultiplier = 0.5f;

    [Header("Crouch")]
    [SerializeField, Min(0.5f)] float standingHeight = 1.8f;
    [SerializeField, Min(0.5f)] float crouchingHeight = 1.1f;
    [SerializeField, Min(0.1f)] float standingEyeHeight = 1.65f;
    [SerializeField, Min(0.1f)] float crouchingEyeHeight = 1f;
    [SerializeField, Min(0.1f)] float crouchTransitionSpeed = 6f;

    [Header("Stamina")]
    [SerializeField, Min(1f)] float maxStamina = 100f;
    [SerializeField, Min(0f)] float sprintStaminaPerSecond = 15f;
    [SerializeField, Min(0f)] float staminaRecoveryPerSecond = 25f;
    [Tooltip("Seconds after sprinting before stamina starts recovering.")]
    [SerializeField, Min(0f)] float staminaRecoveryDelay = 1f;
    [Tooltip("Stamina needed to start a sprint, so an empty bar can't be tapped back into a sprint.")]
    [SerializeField, Min(0f)] float minStaminaToSprint = 15f;

    [Header("Jump")]
    [Tooltip("Height of the hop in metres — enough for logs, rocks and creek banks.")]
    [SerializeField, Min(0f)] float jumpHeight = 0.5f;
    [Tooltip("Share of normal steering while in the air; the take-off momentum does most of the work.")]
    [SerializeField, Range(0f, 1f)] float airControl = 0.2f;
    [SerializeField, Min(0f)] float jumpStaminaCost = 10f;
    [Tooltip("Jump height at the encumbered limit, as a share of normal (no jump at all at the carry limit).")]
    [SerializeField, Range(0f, 1f)] float encumberedJumpScale = 0.6f;
    [Tooltip("Grace for a jump pressed just after stepping off an edge or just before landing (seconds).")]
    [SerializeField, Min(0f)] float jumpGrace = 0.1f;

    [Header("Look")]
    [Tooltip("Degrees per pixel of mouse movement.")]
    [SerializeField, Min(0f)] float mouseSensitivity = 0.1f;
    [Tooltip("Degrees per second at full gamepad stick.")]
    [SerializeField, Min(0f)] float stickSensitivity = 120f;
    [SerializeField, Range(0f, 90f)] float maxPitch = 85f;

    [Header("Stealth (wildlife detection multipliers)")]
    [SerializeField, Min(0f)] float idleDetection = 0.7f;
    [SerializeField, Min(0f)] float walkDetection = 1f;
    [SerializeField, Min(0f)] float sprintDetection = 2f;
    [SerializeField, Min(0f)] float crouchDetection = 0.4f;
    [Tooltip("A jump and its landing are louder than walking.")]
    [SerializeField, Min(0f)] float jumpDetection = 1.5f;

    [Header("Interaction and Discovery")]
    [SerializeField, Min(0f)] float interactRange = 2.5f;
    [SerializeField] LayerMask interactionMask = ~0;
    [Tooltip("How far away a DiscoverySite can be spotted by looking at it (First_Person_Controller.md: line of sight).")]
    [SerializeField, Min(0f)] float sightRange = 40f;
    [SerializeField, Min(0.02f)] float sightCheckInterval = 0.25f;

    readonly RaycastHit[] sightHits = new RaycastHit[16];

    CharacterController controller;
    InputAction moveAction, lookAction, sprintAction, crouchAction, jumpAction, interactAction, interactAltAction, pauseAction;
    Vector3 horizontalVelocity;
    float verticalVelocity;
    float yaw, pitch;
    float stamina;
    float lastSprintTime = float.NegativeInfinity;
    float sprintExertion;
    float nextSightCheck;
    bool crouched;
    bool jumping;
    float lastGroundedTime = float.NegativeInfinity;
    float jumpPressedTime = float.NegativeInfinity;
    bool subscribed;
    IInteractable focus;

    public event Action<IInteractable> FocusChanged;

    public MovementState State { get; private set; }
    public float Stamina => stamina;
    public float MaxStamina => maxStamina;

    // Core_Survival_System.md: low Hydration and Hunger reduce stamina — both the ceiling and how fast it refills.
    static float SurvivalStamina => SurvivalManager.Instance != null ? SurvivalManager.Instance.StaminaMultiplier : 1f;
    public float EffectiveMaxStamina => maxStamina * SurvivalStamina;
    public bool IsCrouching => crouched;
    public bool IsSprinting => State == MovementState.Sprinting;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public float HorizontalSpeed => horizontalVelocity.magnitude;
    public Transform CameraTransform => cameraTransform;

    // Scales mouse and stick look — lowered while a scope is zoomed in, so aiming stays steady.
    public float LookScale { get; set; } = 1f;
    // Equipped tools (rod, bow, rifle, traps) only work during gameplay, not in menus or while paused.
    public bool CanUseTools => CanAct && !PlacementMode.Active && !CreekCrossing.InputLocked && !CartHandler.Pushing; // no tools with both hands on a cart

    public float SprintStaminaPerSecond => sprintStaminaPerSecond;

    // Stamina lost to something other than a sprint or a tool (the creek's current). Never below 0; recovery waits as after a sprint.
    public void LoseStamina(float amount)
    {
        if (amount <= 0f)
            return;
        stamina = CrossingMath.StaminaAfterLoss(stamina, amount);
        lastSprintTime = Time.time;
    }

    // A night's sleep: stamina back to as full as Hydration, Hunger and the rest allow.
    public void Rest() => stamina = EffectiveMaxStamina;

    // Work that costs stamina (an axe blow). False, spending nothing, when there isn't enough. Recovery waits after it
    // as it does after sprinting.
    public bool TrySpendStamina(float amount)
    {
        if (stamina < amount)
            return false;
        stamina -= amount;
        lastSprintTime = Time.time;
        sprintExertion += amount / Mathf.Max(0.01f, sprintStaminaPerSecond);
        if (SurvivalManager.Instance != null)
            SurvivalManager.Instance.NoteWork(); // working with a tool makes body heat (Core Temperature Model)
        return true;
    }

    // For Wildlife/Hunting: how noticeable the player currently is (First_Person_Controller.md, Design Rule 2).
    // Worn Moccasins (tanning slice T5a) make walking and sprinting steps quieter.
    public float DetectionMultiplier
    {
        get
        {
            float feet = ClothingRules.DetectionFactor(InventoryManager.Instance != null && InventoryManager.Instance.MoccasinsWorn);
            switch (State)
            {
                case MovementState.Jumping: return jumpDetection;
                case MovementState.Crouching: return crouchDetection;
                case MovementState.Sprinting: return sprintDetection * feet;
                case MovementState.Walking: return walkDetection * feet;
                default: return crouched ? crouchDetection : idleDetection;
            }
        }
    }

    // What the player is looking at and can interact with, or null. Its InteractionPrompt is the on-screen prompt.
    public IInteractable Focus => focus;

    // Without a GameManager (e.g. pressing Play directly in World), the controller runs so movement can be tested.
    static bool CanAct => (GameManager.Instance == null || GameManager.Instance.State == GameState.Playing) && !PhoneView.IsOpen && !ThermostatPanel.IsOpen; // the phone up (P): no walking, looking or tools

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        stamina = maxStamina;
        if (GetComponent<CartHandler>() == null)
            gameObject.AddComponent<CartHandler>(); // the Hand Cart (Phase 2); no prefab change
        if (GetComponent<PlayerHands>() == null)
            gameObject.AddComponent<PlayerHands>(); // the first-person hands (Hands and tools M0a); no prefab change
        if (GetComponent<MeleeAttack>() == null)
            gameObject.AddComponent<MeleeAttack>(); // fists with empty hands (Hands and tools M0e-1); no prefab change

        // Water surfaces carry a collider only so they can be looked at (WaterSource's Drink); the player wades through.
        int waterLayer = LayerMask.NameToLayer("Water");
        if (waterLayer >= 0)
            controller.excludeLayers |= 1 << waterLayer;
        yaw = transform.eulerAngles.y;
        ApplyHeight(standingHeight, standingEyeHeight);

        InputActionAsset actions = inputActions != null ? inputActions : InputSystem.actions;
        if (actions == null)
        {
            Debug.LogError("[PlayerController] No input actions assigned and no project-wide actions set.", this);
            return;
        }

        moveAction = actions.FindAction("Player/Move", true);
        lookAction = actions.FindAction("Player/Look", true);
        sprintAction = actions.FindAction("Player/Sprint", true);
        jumpAction = actions.FindAction("Player/Jump", false);
        crouchAction = actions.FindAction("Player/Crouch", true);
        interactAction = actions.FindAction("Player/Interact", true);
        interactAltAction = actions.FindAction("Player/InteractAlt", false);
        pauseAction = actions.FindAction("UI/Cancel", true);
    }

    // Registered in OnEnable, not Start: GameManager.ContinueGame loads the save as soon as the World scene
    // finishes loading, before Start has run on scene objects.
    void OnEnable()
    {
        moveAction?.actionMap.Enable();
        pauseAction?.actionMap.Enable();

        if (SaveManager.Instance != null)
            SaveManager.Instance.Register(this);

        if (GameManager.Instance != null && !subscribed)
        {
            GameManager.Instance.StateChanged += OnGameStateChanged;
            subscribed = true;
        }

        UpdateCursor();
    }

    void OnDisable()
    {
        if (SaveManager.Instance != null)
            SaveManager.Instance.Unregister(this);

        if (subscribed && GameManager.Instance != null)
            GameManager.Instance.StateChanged -= OnGameStateChanged;
        subscribed = false;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void Update()
    {
        // Esc while typing a journal note belongs to the text field, and Esc in the slot panel to the panel, not the pause menu.
        // Esc while placing a structure cancels the placement (PlacementMode), it doesn't pause.
        if (pauseAction != null && pauseAction.WasPressedThisFrame() && GameManager.Instance != null && !GameScreens.IsTyping && !GameScreens.EscapeEndedTyping && !SlotPanel.IsOpen &&
            !PlacementMode.Active && !PhoneView.TookEscape && !ThermostatPanel.TookEscape)
            GameManager.Instance.TogglePause();

        if (!CanAct || moveAction == null)
        {
            State = MovementState.Idle;
            return;
        }

        float dt = Time.deltaTime;
        Look(dt);

        // Knocked down by a flash flood (CreekCrossing): no crouching or interacting until the player can move again.
        bool knockedDown = CreekCrossing.InputLocked;
        if (crouchAction.WasPressedThisFrame() && !knockedDown && !CartHandler.Pushing)
            SetCrouched(!crouched);

        if (!Perched)
            Move(dt);
        else
            State = MovementState.Idle;   // standing still on the step, or sitting
        if (Seated)
            RecoverSeated(dt);
        if (Perched && jumpAction != null && jumpAction.WasPressedThisFrame())
            GetDown();
        UpdateHeight(dt);
        UpdateFocus();

        // While choosing where to build (PlacementMode) nothing is interacted with, so a click or key can't do two things.
        bool pushing = CartHandler.Pushing; // the Hand Cart: no prompts, no R; E parks it
        bool placing = PlacementMode.Active || knockedDown || pushing;
        if (pushing && !knockedDown && interactAction.WasPressedThisFrame())
            CartHandler.Instance.Park();
        if (!placing && focus is Campfire fire && Keyboard.current != null)
        {
            if (Keyboard.current.fKey.wasPressedThisFrame)
                fire.CycleFuel();
            if (Keyboard.current.gKey.wasPressedThisFrame) // G: collect the Ash the fire has made (free in the input map)
                fire.CollectAsh();
        }

        // On a ladder or a seat the aim looks past it, so E with nothing in sight gets down (as Space does).
        if (Perched && !placing && focus == null && interactAction.WasPressedThisFrame())
            GetDown();
        if (!placing && focus != null && interactAction.WasPressedThisFrame())
        {
            // Laying cable from the Power Shed (E1): E on a building wires it instead.
            WoodPileState wireTo = focus is PlacedStructure ps ? ps.State : focus is WoodPile wp ? wp.State : null;
            // ... and laying pipe from a Drilled Well (E2), E on a fitting or sink plumbs it.
            if ((PowerManager.WiringFrom == null && PowerManager.PipingFrom == null) || PowerManager.Instance == null || !PowerManager.Instance.TryConnect(wireTo))
                focus.Interact(this);
            ToolEvents.RaiseReach(); // new hands H1: the hand reaches for it
        }
        else if (!placing && focus is ISecondaryInteractable secondary && interactAltAction != null &&
                 interactAltAction.WasPressedThisFrame() && !string.IsNullOrEmpty(secondary.SecondaryPrompt))
        {
            secondary.SecondaryInteract(this);
            ToolEvents.RaiseReach();
        }

        if (Time.time >= nextSightCheck)
        {
            nextSightCheck = Time.time + sightCheckInterval;
            CheckSight();
        }
    }

    // Seconds spent sprinting since the last call. Core_Survival_System.md's Fatigue (not yet implemented)
    // should consume this to apply sprinting's fatigue cost.
    public float ConsumeSprintExertion()
    {
        float exertion = sprintExertion;
        sprintExertion = 0f;
        return exertion;
    }

    // --- Step ladders (docs/superpowers/specs/2026-12-12-step-ladders-design.md) ---

    // The ladder the player stands on, or null. On a ladder there is no walking: Space, or E with nothing in sight, climbs down.
    public LadderView CurrentLadder { get; private set; }
    public bool OnLadder => CurrentLadder != null;
    Vector3 groundSpot;   // where the player stood before climbing: where a save puts them, and where they climb down to if there is room

    // E on a ladder: stands the player on its stand tread, two feet below the top, facing it.
    public void ClimbOnto(LadderView ladder)
    {
        if (ladder == null || ladder.Occupied)
            return;
        if (!OnLadder)
            groundSpot = transform.position;
        Vector3 keep = groundSpot;
        Teleport(ladder.StandPoint, ladder.FacingYaw);   // clears any ladder the player was on
        groundSpot = keep;
        CurrentLadder = ladder;
        ladder.Occupied = true;
        ToolStatus.Flash("On the ladder. Space climbs down.", 4f);
    }

    // Back to where the player stood before climbing, if there is still room to stand there; otherwise onto the ground in front of the treads.
    public void ClimbDown()
    {
        LadderView ladder = CurrentLadder;
        if (ladder == null)
            return;
        Vector3 to = groundSpot;
        float r = controller.radius;
        bool blocked = false;
        foreach (Collider c in Physics.OverlapCapsule(to + Vector3.up * (r + 0.05f), to + Vector3.up * (standingHeight - r), r, ~0, QueryTriggerInteraction.Ignore))
            if (!c.transform.IsChildOf(transform) && !c.transform.IsChildOf(ladder.transform))
            {
                blocked = true;
                break;
            }
        if (blocked)
        {
            to = ladder.FrontSpot;
            float top = float.MinValue;   // the highest surface under the spot, from 1.2 m above the ladder's feet down
            foreach (RaycastHit hit in Physics.RaycastAll(to + Vector3.up * 1.2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(ladder.transform))
                    top = Mathf.Max(top, hit.point.y);
            if (top > float.MinValue)
                to.y = top;
        }
        Teleport(to + Vector3.up * 0.02f, yaw);   // clears the ladder
    }

    void LeaveLadder()
    {
        if (CurrentLadder == null)
            return;
        CurrentLadder.Occupied = false;
        CurrentLadder = null;
    }

    // The aim looks past the ladder the player stands on, or the seat they sit on (its one box would otherwise be all they could see).
    bool OnOwnLadder(Collider c) =>
        (CurrentLadder != null && c.transform.IsChildOf(CurrentLadder.transform)) || (CurrentSeat != null && c.transform.IsChildOf(CurrentSeat.transform));

    // --- Seats (docs/superpowers/specs/2026-12-18-furniture-design.md) ---

    // The Rough Stool or Chair the player sits on, or null. A ladder or a seat is a perch: no walking, and Space or E on nothing gets down.
    public FurnitureView CurrentSeat { get; private set; }
    public bool Seated => CurrentSeat != null;
    public bool Perched => OnLadder || Seated;

    // E on a seat: sits the player on it, facing its front, eyes at the seat's height.
    public void SitOn(FurnitureView seat)
    {
        if (seat == null || seat.Occupied)
            return;
        if (!Perched)
            groundSpot = transform.position;
        Vector3 keep = groundSpot;
        Teleport(seat.SitPoint, seat.FacingYaw);   // clears any ladder or seat the player was on
        groundSpot = keep;
        if (crouched)
            SetCrouched(false);
        CurrentSeat = seat;
        seat.Occupied = true;
        ToolStatus.Flash($"Sitting on the {seat.SeatName}. Space stands up.", 4f);
    }

    // Off whatever the player is perched on: down the ladder, or up off the seat.
    public void GetDown()
    {
        if (OnLadder)
            ClimbDown();
        else if (Seated)
            StandUp();
    }

    // Back to where the player stood before sitting, if there is still room; otherwise onto the floor in front of the seat.
    public void StandUp()
    {
        FurnitureView seat = CurrentSeat;
        if (seat == null)
            return;
        Vector3 to = groundSpot;
        float r = controller.radius;
        bool blocked = false;
        foreach (Collider c in Physics.OverlapCapsule(to + Vector3.up * (r + 0.05f), to + Vector3.up * (standingHeight - r), r, ~0, QueryTriggerInteraction.Ignore))
            if (!c.transform.IsChildOf(transform) && !c.transform.IsChildOf(seat.transform))
            {
                blocked = true;
                break;
            }
        if (blocked)
        {
            to = seat.FrontSpot;
            float top = float.MinValue;   // the highest surface under the spot, from 1.2 m above the seat's feet down
            foreach (RaycastHit hit in Physics.RaycastAll(to + Vector3.up * 1.2f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.collider.transform.IsChildOf(transform) && !hit.collider.transform.IsChildOf(seat.transform))
                    top = Mathf.Max(top, hit.point.y);
            if (top > float.MinValue)
                to.y = top;
        }
        Teleport(to + Vector3.up * 0.02f, yaw);   // clears the seat
    }

    void LeaveSeat()
    {
        if (CurrentSeat == null)
            return;
        CurrentSeat.Occupied = false;
        CurrentSeat = null;
    }

    // Seated, stamina comes back FurnitureRules.SeatedStaminaFactor times as fast as standing (after the usual pause).
    void RecoverSeated(float dt)
    {
        if (Time.time - lastSprintTime >= staminaRecoveryDelay)
            stamina = Mathf.Min(EffectiveMaxStamina, stamina + staminaRecoveryPerSecond * SurvivalStamina * FurnitureRules.SeatedStaminaFactor * dt);
    }

    // Moves the player without the CharacterController fighting the teleport.
    public void Teleport(Vector3 position, float newYaw) => Teleport(position, newYaw, pitch);

    // The same, looking up or down by newPitch degrees (the Maple debug teleport faces the trunk).
    public void Teleport(Vector3 position, float newYaw, float newPitch)
    {
        CartHandler.LetGo(); // a held Hand Cart is left where it stands (a load, a collapse's move and the debug teleport all come through here)
        LeaveLadder();       // and a ladder is left too: anything that moves the player takes them off it
        LeaveSeat();         // or up off a seat (2026-12-18)
        controller.enabled = false;
        transform.position = position;
        controller.enabled = true;

        yaw = newYaw;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        horizontalVelocity = Vector3.zero;
        verticalVelocity = 0f;
        pitch = Mathf.Clamp(newPitch, -maxPitch, maxPitch);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        CreekCrossing.ResetCrossing(); // a load or a collapse's move: no lockout or immunity carries over
    }

    void Look(float dt)
    {
        Vector2 look = lookAction.ReadValue<Vector2>();
        bool fromPointer = lookAction.activeControl != null && lookAction.activeControl.device is Pointer;
        Vector2 delta = (fromPointer ? look * mouseSensitivity : look * (stickSensitivity * dt)) * LookScale;

        yaw += delta.x;
        pitch = Mathf.Clamp(pitch - delta.y, -maxPitch, maxPitch);

        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    void Move(float dt)
    {
        // The creek (CreekCrossing): slower and tiring at High water; in a flash flood also pushed, and knocked down (input locked).
        CreekEffect creek = CreekCrossing.Evaluate(this, dt);
        Vector2 input = creek.locked ? Vector2.zero : Vector2.ClampMagnitude(moveAction.ReadValue<Vector2>(), 1f);
        bool moving = input.sqrMagnitude > 0.01f;

        float encumbrance = InventoryManager.Instance != null ? InventoryManager.Instance.Encumbrance : 0f;
        bool grounded = controller.isGrounded;
        if (grounded && verticalVelocity <= 0f)
            jumping = false; // landed
        // The controller's grounded flag flickers off for a frame or two on uneven terrain; a short probe underneath
        // backs it up so a jump pressed at that moment isn't lost.
        if (grounded || (!jumping && verticalVelocity <= 0f && GroundJustBelow()))
            lastGroundedTime = Time.time;

        bool wantsSprint = sprintAction.IsPressed() && moving && input.y > 0.1f && !crouched && encumbrance < 1f && !CartHandler.Pushing;
        bool sprinting = !jumping && wantsSprint && stamina > 0f &&
                         (State == MovementState.Sprinting || stamina >= minStaminaToSprint);

        UpdateStamina(sprinting, dt);
        if (!creek.locked && !CartHandler.Pushing)
            TryJump(encumbrance);

        State = jumping ? MovementState.Jumping
              : !moving ? MovementState.Idle
              : crouched ? MovementState.Crouching
              : sprinting ? MovementState.Sprinting
              : MovementState.Walking;

        float speed = crouched ? crouchSpeed : sprinting ? sprintSpeed : walkSpeed;
        speed *= Mathf.Lerp(1f, fullyEncumberedSpeedMultiplier, encumbrance);
        if (CartHandler.Pushing)
            speed *= CartRules.PushSpeedFactor(CartHandler.LoadFraction); // 1 empty, 0.75 full, on top of the pack's own slowing
        if (SurvivalManager.Instance != null)
            speed *= SurvivalManager.Instance.MovementMultiplier; // severe cold (Warmth)
        speed *= creek.speedFactor;

        // In the air the take-off momentum carries on; steering is only slight.
        Vector3 desired = (transform.right * input.x + transform.forward * input.y) * speed;
        float control = jumping || !grounded ? airControl : 1f;
        if (!jumping || moving)
            horizontalVelocity = Vector3.MoveTowards(horizontalVelocity, desired, acceleration * control * dt);

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f; // keep a slight downward push so the controller stays grounded on slopes
        verticalVelocity -= gravity * dt;

        // The creek's push goes through the controller like any move, so terrain and colliders stop it.
        Vector3 step = (horizontalVelocity + creek.push + Vector3.up * verticalVelocity) * dt;
        if (CartHandler.Pushing)
        {
            // The Hand Cart (Phase 2): only the part of the step that would push the cart into something is taken out, so backing up and turning
            // always work. Velocity follows what was allowed, so the player does not keep pressing into the obstacle.
            Vector3 allowed = CartHandler.Instance.Constrain(step, dt);
            if (allowed.x != step.x || allowed.z != step.z)
                horizontalVelocity = new Vector3(allowed.x, 0f, allowed.z) / Mathf.Max(dt, 0.0001f);
            step = allowed;
        }
        controller.Move(step);
    }

    bool GroundJustBelow()
    {
        float radius = controller.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (radius + 0.05f);
        int mask = ~(1 << LayerMask.NameToLayer("Water"));
        return Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, 0.25f, mask, QueryTriggerInteraction.Ignore) &&
               !hit.collider.transform.IsChildOf(transform);
    }

    // A small hop. Pressing just before landing, or just after walking off an edge, still counts (jumpGrace).
    void TryJump(float encumbrance)
    {
        if (jumpAction != null && jumpAction.WasPressedThisFrame())
            jumpPressedTime = Time.time;

        bool buffered = Time.time - jumpPressedTime <= jumpGrace;
        bool canLeaveGround = !jumping && Time.time - lastGroundedTime <= jumpGrace;
        if (!buffered || !canLeaveGround || crouched || encumbrance >= 1f || stamina < jumpStaminaCost)
            return;

        float height = jumpHeight * Mathf.Lerp(1f, encumberedJumpScale, encumbrance);
        verticalVelocity = Mathf.Sqrt(2f * gravity * height);
        jumping = true;
        jumpPressedTime = float.NegativeInfinity;

        stamina = Mathf.Max(0f, stamina - jumpStaminaCost);
        lastSprintTime = Time.time; // recovery waits after a jump as it does after sprinting
        sprintExertion += jumpStaminaCost / Mathf.Max(0.01f, sprintStaminaPerSecond); // the same effort as that much sprinting
    }

    void UpdateStamina(bool sprinting, float dt)
    {
        if (sprinting)
        {
            // Worn Moccasins (tanning slice T5a) make sprinting cost less stamina.
            float feet = ClothingRules.SprintFactor(InventoryManager.Instance != null && InventoryManager.Instance.MoccasinsWorn);
            stamina = Mathf.Max(0f, stamina - sprintStaminaPerSecond * feet * dt);
            sprintExertion += dt;
            lastSprintTime = Time.time;
        }
        else if (Time.time - lastSprintTime >= staminaRecoveryDelay)
        {
            stamina = Mathf.Min(EffectiveMaxStamina, stamina + staminaRecoveryPerSecond * SurvivalStamina * dt);
        }

        // Falling into a worse tier lowers the ceiling right away.
        stamina = Mathf.Min(stamina, EffectiveMaxStamina);
    }

    void SetCrouched(bool value)
    {
        if (!value && !HasHeadroom())
            return;

        crouched = value;
    }

    // Standing up needs clear space above the crouched capsule.
    bool HasHeadroom()
    {
        float radius = controller.radius * 0.95f;
        Vector3 origin = transform.position + Vector3.up * (controller.height - radius);
        float distance = standingHeight - controller.height;
        return distance <= 0f ||
               !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, interactionMask, QueryTriggerInteraction.Ignore);
    }

    void UpdateHeight(float dt)
    {
        float targetHeight = crouched ? crouchingHeight : standingHeight;
        float targetEye = Seated ? CurrentSeat.EyeHeight : crouched ? crouchingEyeHeight : standingEyeHeight;
        float step = crouchTransitionSpeed * dt;

        float height = Mathf.MoveTowards(controller.height, targetHeight, step);
        float eye = cameraTransform != null
            ? Mathf.MoveTowards(cameraTransform.localPosition.y, targetEye, step)
            : targetEye;

        ApplyHeight(height, eye);
    }

    // The transform pivot is at the feet, so the capsule's center sits at half its height.
    void ApplyHeight(float height, float eyeHeight)
    {
        controller.height = height;
        controller.center = Vector3.up * (height * 0.5f);

        if (cameraTransform != null)
            cameraTransform.localPosition = new Vector3(0f, eyeHeight, 0f);
    }

    void UpdateFocus()
    {
        // Both hands on the Hand Cart: nothing is looked at or interacted with until it is parked (E).
        if (CartHandler.Pushing)
        {
            if (focus != null)
            {
                focus = null;
                FocusChanged?.Invoke(null);
            }
            return;
        }

        IInteractable found = null;
        if (cameraTransform != null)
        {
            // Looking steeply down, the ray can report the player's own capsule first, so skip it.
            int count = Physics.RaycastNonAlloc(cameraTransform.position, cameraTransform.forward, sightHits,
                                                interactRange, interactionMask, QueryTriggerInteraction.Ignore);
            Array.Sort(sightHits, 0, count, RaycastHitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                if (sightHits[i].collider.transform.IsChildOf(transform) || OnOwnLadder(sightHits[i].collider))
                    continue;

                IInteractable candidate = sightHits[i].collider.GetComponentInParent<IInteractable>();
                if (candidate != null && candidate.CanInteract(this))
                    found = candidate;
                break; // only the nearest solid thing counts
            }
        }

        if (found == focus)
            return;

        focus = found;
        FocusChanged?.Invoke(focus);
    }

    // Raycast along the camera's aim, ignoring the player's own colliders and triggers — for aimed tools (rod, bow,
    // rifle, trap placement). direction defaults to straight ahead; tools with spread pass their own.
    public bool AimRaycast(float range, out RaycastHit hit, Vector3? direction = null)
    {
        hit = default;
        if (cameraTransform == null)
            return false;

        int count = Physics.RaycastNonAlloc(cameraTransform.position, direction ?? cameraTransform.forward, sightHits, range,
                                            ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(sightHits, 0, count, RaycastHitDistanceComparer.Instance);
        for (int i = 0; i < count; i++)
        {
            if (sightHits[i].collider.transform.IsChildOf(transform) || OnOwnLadder(sightHits[i].collider))
                continue;
            hit = sightHits[i];
            return true;
        }
        return false;
    }

    // Discovers a DiscoverySite the player looks at from a distance, as long as nothing solid is in the way.
    void CheckSight()
    {
        if (cameraTransform == null || DiscoveryManager.Instance == null)
            return;

        int count = Physics.RaycastNonAlloc(cameraTransform.position, cameraTransform.forward, sightHits,
                                            sightRange, ~0, QueryTriggerInteraction.Collide);
        Array.Sort(sightHits, 0, count, RaycastHitDistanceComparer.Instance);

        for (int i = 0; i < count; i++)
        {
            Collider hitCollider = sightHits[i].collider;
            if (hitCollider.transform.IsChildOf(transform))
                continue;

            DiscoverySite site = hitCollider.GetComponentInParent<DiscoverySite>();
            if (site != null && site.DiscoverBySight)
            {
                site.Discover();
                return;
            }

            if (!hitCollider.isTrigger)
                return; // line of sight blocked
        }
    }

    void OnGameStateChanged(GameState state) => UpdateCursor();

    void UpdateCursor()
    {
        bool locked = CanAct;
        Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
        Cursor.visible = !locked;
    }

    public PlayerSaveData CaptureState() => new PlayerSaveData
    {
        position = Perched ? groundSpot : transform.position,   // saved on a ladder or a seat, loaded standing where you got on
        yaw = yaw,
        pitch = pitch,
        stamina = stamina,
        crouched = crouched,
    };

    public void RestoreState(PlayerSaveData data)
    {
        // Disabled first so the ground probe can't hit the player's own collider.
        controller.enabled = false;
        Teleport(AboveGround(data.position), data.yaw);
        pitch = Mathf.Clamp(data.pitch, -maxPitch, maxPitch);
        stamina = Mathf.Clamp(data.stamina, 0f, maxStamina);
        crouched = data.crouched;

        ApplyHeight(crouched ? crouchingHeight : standingHeight, crouched ? crouchingEyeHeight : standingEyeHeight);
        if (cameraTransform != null)
            cameraTransform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    // A save made before the terrain was built or reshaped can hold a position that's now underground, so a saved spot
    // is lifted to the ground above it — but only if the player's body doesn't fit there. A spot where it does fit is
    // restored exactly: inside a Small Cabin, under a Tarp Shelter, in a cabin doorway (Mike, 2026-10-09: loading a save
    // made inside the cabin put the player on the roof, because the straight-down probe stopped at the roof's collider).
    // When it does have to lift, structures (Shelter colliders: roof, walls, tarp sheet) are skipped, so the probe lands
    // on the ground, not on top of a building.
    Vector3 AboveGround(Vector3 position)
    {
        const float ProbeHeight = 500f;
        Physics.SyncTransforms(); // structures rebuilt this frame must be where their transforms say
        float r = controller.radius * 0.9f;
        Vector3 bottom = position + Vector3.up * (r + 0.1f);
        Vector3 top = position + Vector3.up * Mathf.Max(r + 0.1f, controller.height - r);
        if (!Physics.CheckCapsule(bottom, top, r, ~0, QueryTriggerInteraction.Ignore))
            return position;

        RaycastHit[] hits = Physics.RaycastAll(position + Vector3.up * ProbeHeight, Vector3.down, ProbeHeight * 2f,
                                               ~0, QueryTriggerInteraction.Ignore);
        Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.GetComponentInParent<Shelter>() != null)
                continue;
            return hit.point.y > position.y ? hit.point : position;
        }
        return position;
    }

    // Save_Data_Model.md's Player Block: position (SurvivalManager writes the survival stats to the same file).
    string ISaveable.SaveFile => "player";
    string ISaveable.SaveKey => "controller";
    object ISaveable.CaptureState() => CaptureState();
    void ISaveable.RestoreState(string json) => RestoreState(JsonUtility.FromJson<PlayerSaveData>(json));

    sealed class RaycastHitDistanceComparer : System.Collections.Generic.IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();
        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
