using UnityEngine;
using UnityEngine.UI;

namespace NewHelicopter
{
    // USING
    // Input.GetAxis
    //
    public class HelicopterController : MonoBehaviour
    {
        // Engine power is shown and tuned on a short 0 to 30 scale. The thrust, rotor
        // speed and sound still reach the same top values as the old 0 to 100 scale.
        private const float MaxEngineForce = 30f;
        private const float MinEngineForce = 0f;
        private const float MaxThrustForce = 100f;
        private const float EngineThrustScale = MaxThrustForce / MaxEngineForce;
        private const float MaxMainRotorSpeed = 8000f;
        private const float MaxSubRotorSpeed = 4000f;

        private string horizontalAxis = "Horizontal";
        private string verticalAxis = "Vertical";
        private string jumpButton = "Jump";

        [Header("Inputs")]
        public bool isVirtualJoystick = false;

        [Header("Power")]
        [Tooltip("Part of the full 0 to 30 power range added per second by the up and down keys. 0.8 fills the range in about 1.3 seconds.")]
        public float enginePowerRate = 0.8f;

        [Header("Auto Cruise")]
        [Tooltip("Press the auto cruise key to hold full forward flight and full engine power together.")]
        public bool autoCruiseEnabled = true;
        public KeyCode autoCruiseKey = KeyCode.F;
        [Tooltip("Part of the full power range added per second while auto cruise spools up. 0.5 fills the range in 2 seconds.")]
        public float autoCruisePowerRate = 0.5f;

        [Header("Hover")]
        [Tooltip("Press to hold the current height. Press again, or use a flight key, to release.")]
        public KeyCode hoverKey = KeyCode.Z;
        [Tooltip("Engine correction per meter away from the held height.")]
        public float hoverAltitudeGain = 0.35f;
        [Tooltip("Engine correction per meter per second of climb or sink.")]
        public float hoverDamping = 0.9f;

        [Header("Loiter")]
        [Tooltip("Press to circle the current spot at the same height. Press again, or use a flight key, to release.")]
        public KeyCode loiterKey = KeyCode.X;
        [Tooltip("Radius of the circle in meters.")]
        public float loiterRadius = 18f;
        [Tooltip("Forward speed round the circle in meters per second.")]
        public float loiterSpeed = 8f;
        [Tooltip("Push per meter per second of speed error while circling.")]
        public float loiterSpeedGain = 2f;
        [Tooltip("How fast the circle speed builds up, in meters per second each second. Keeps the start smooth.")]
        public float loiterAcceleration = 2f;
        public float loiterBlendTime = 1.5f;
        [Tooltip("Bank angle in degrees while circling. A negative value banks the other way.")]
        public float loiterBank = 15f;
        [Tooltip("Circles to the right when on, to the left when off.")]
        public bool loiterClockwise = true;

        [Header("Auto Land")]
        [Tooltip("One press starts a slow vertical descent to the ground below the helicopter.")]
        public KeyCode autoLandKey = KeyCode.L;
        [Tooltip("Descent speed in meters per second just before touchdown.")]
        public float autoLandTouchdownSpeed = 2.5f;
        [Tooltip("Fastest descent speed in meters per second, reached well above the ground.")]
        public float autoLandFastSpeed = 14f;
        [Tooltip("Height in meters above the ground where the fast descent starts to slow down.")]
        public float autoLandSlowDownHeight = 30f;
        [Tooltip("Height above the ground where auto land stops the engine.")]
        public float autoLandTouchdownHeight = 0.6f;
        [Tooltip("Engine correction per meter per second of speed error during auto land.")]
        public float autoLandSpeedGain = 1.5f;

        [Header("Restart")]
        [Tooltip("Height above the starting pad the helicopter is placed when the flight is restarted.")]
        public float restartHeight = 0.6f;

        [Header("View")]
        // to helicopter model
        public AudioSource HelicopterSound;
        public Rigidbody HelicopterModel;
        public HeliRotorController MainRotorController;
        public HeliRotorController SubRotorController;
        public DustAirController DustAirController;

        [Header("Fly Settings")]
        public LayerMask GroundMaskLayer = 1;
        public float TurnForce = 3f;
        public float ForwardForce = 10f;
        public float ForwardTiltForce = 20f;
        public float TurnTiltForce = 30f;
        public float EffectiveHeight = 100f;

        public float turnTiltForcePercent = 1.5f;
        public float turnForcePercent = 1.3f;

        private float _engineForce;
        public float EngineForce
        {
            get { return _engineForce; }
            set
            {
                value = Mathf.Clamp(value, MinEngineForce, MaxEngineForce);

                float power = value / MaxEngineForce;

                if (MainRotorController != null)
                    MainRotorController.RotarSpeed = power * MaxMainRotorSpeed;
                if (SubRotorController != null)
                    SubRotorController.RotarSpeed = power * MaxSubRotorSpeed;
                if (HelicopterSound != null)
                    HelicopterSound.pitch = Mathf.Clamp(power * 2.5f, 0f, 1.2f);
                if (UIGameController.runtime != null && UIGameController.runtime.EngineForceView != null)
                    UIGameController.runtime.EngineForceView.text = string.Format("Engine value [ {0} ] ", (int)value);

                _engineForce = value;
            }
        }

        private float distanceToGround ;
        public float DistanceToGround
        {
            get {return distanceToGround; }
        }

        private Vector3 pointToGround;
        public Vector3 PointToGround
        {
            get { return pointToGround; }
        }


        private bool autoCruise;
        private Vector2 hMove = Vector2.zero;
        private float hRoll = 0f;
        private Vector2 hTilt = Vector2.zero;
        private float hTurn = 0f;
        public bool IsOnGround = true;

        private bool hoverActive;
        private bool loiterActive;
        private bool autoLandActive;
        private float hoverTargetHeight;
        private Vector3 loiterCentre;
        private float loiterHeight;
        private float loiterSpeedNow;
        private float loiterBlend;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private bool hasStartPose;

        void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            hasStartPose = true;
        }

        public void RestartFlight()
        {
            Vector3 position = hasStartPose
                ? startPosition + Vector3.up * restartHeight
                : transform.position + Vector3.up * (restartHeight + 5f);
            Quaternion rotation = hasStartPose ? startRotation : Quaternion.identity;

            EngineForce = MinEngineForce;
            autoCruise = false;
            hoverActive = false;
            loiterActive = false;
            autoLandActive = false;
            loiterSpeedNow = 0f;
            hMove = Vector2.zero;
            hRoll = 0f;
            hTurn = 0f;
            hTilt = Vector2.zero;
            distanceToGround = 0f;
            pointToGround = position;
            IsOnGround = true;

            Rigidbody body = GetComponent<Rigidbody>();
            if (body == null)
                body = HelicopterModel;

            if (body != null)
            {
                body.velocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = position;
                body.rotation = rotation;
            }

            transform.position = position;
            transform.rotation = rotation;
        }

        void Update()
        {
            UpdateFlightKeys();

            if (autoCruiseEnabled)
                UpdateAutoCruise();
        }

        void FixedUpdate()
        {
            ProcessingInputs();

            if (autoLandActive)
                AutoLandProcess();
            else if (loiterActive)
                LoiterProcess();
            else if (hoverActive)
                HoverProcess();

            LiftProcess();
            MoveProcess();
            TiltProcess();

            Visualize();
        }

        private void UpdateFlightKeys()
        {
            if (Input.GetKeyDown(hoverKey))
            {
                if (hoverActive)
                    hoverActive = false;
                else
                    StartHover();
            }

            if (Input.GetKeyDown(loiterKey))
            {
                if (loiterActive)
                    loiterActive = false;
                else
                    StartLoiter();
            }

            if (Input.GetKeyDown(autoLandKey))
            {
                if (autoLandActive)
                    autoLandActive = false;
                else
                    StartAutoLand();
            }
        }

        public void StartHover()
        {
            hoverActive = true;
            loiterActive = false;
            autoLandActive = false;
            autoCruise = false;
            hoverTargetHeight = transform.position.y;
        }

        public void StartLoiter()
        {
            loiterActive = true;
            hoverActive = false;
            autoLandActive = false;
            autoCruise = false;

            // Put the centre to one side, so the helicopter starts on the circle and
            // already points along it. There is no turn or speed jump at the start.
            Vector3 forward = HelicopterModel.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.01f)
                forward = Vector3.forward;
            forward.Normalize();

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            loiterCentre = HelicopterModel.position +
                (loiterClockwise ? right : -right) * loiterRadius;
            loiterHeight = HelicopterModel.position.y;
            loiterBlend = 0f;

            Vector3 velocity = HelicopterModel.velocity;
            velocity.y = 0f;
            loiterSpeedNow = Mathf.Clamp(Vector3.Dot(velocity, forward), 0f, loiterSpeed);
        }

        public void StartAutoLand()
        {
            autoLandActive = true;
            hoverActive = false;
            loiterActive = false;
            autoCruise = false;
        }

        private void CancelAssists()
        {
            hoverActive = false;
            loiterActive = false;
            autoLandActive = false;
            loiterSpeedNow = 0f;
        }

        private void MoveProcess()
        {
            var turn = TurnForce * Mathf.Lerp(hMove.x, hMove.x * (turnTiltForcePercent - Mathf.Abs(hMove.y)), Mathf.Max(0f, hMove.y));
            hTurn = Mathf.Lerp(hTurn, turn, Time.fixedDeltaTime * TurnForce);
            HelicopterModel.AddRelativeTorque(0f, hTurn * HelicopterModel.mass, 0f);
            HelicopterModel.AddRelativeForce(Vector3.forward * Mathf.Max(0f, hMove.y * ForwardForce * HelicopterModel.mass));
        }

        // Lift goes down as height goes up, so the helicopter cannot climb for ever.
        private float LiftFactor()
        {
            return 1f - Mathf.Clamp(HelicopterModel.transform.position.y / EffectiveHeight, 0, 1);
        }

        private void LiftProcess()
        {
            // to ground distance
            RaycastHit hit;
            var direction = transform.TransformDirection(Vector3.down);
            var ray = new Ray(transform.position, direction);
            if (Physics.Raycast(ray, out hit, 300, GroundMaskLayer))
            {
                distanceToGround = hit.distance;
                pointToGround = hit.point;

                //isOnGround = hit.distance < 2f;
            }

            var upForce = Mathf.Max(0f, LiftFactor());
            var thrust = EngineForce * EngineThrustScale * upForce;
            HelicopterModel.AddRelativeForce(Vector3.up * thrust * HelicopterModel.mass);
        }

        private void TiltProcess()
        {
            hTilt.x = Mathf.Lerp(hTilt.x, hRoll * TurnTiltForce, Time.deltaTime);
            hTilt.y = Mathf.Lerp(hTilt.y, hMove.y * ForwardTiltForce, Time.deltaTime);
            HelicopterModel.transform.localRotation = Quaternion.Euler(hTilt.y, HelicopterModel.transform.localEulerAngles.y, -hTilt.x);
        }

        // Engine value that just holds the helicopter against gravity at this height.
        private float HoldEngine()
        {
            float lift = Mathf.Max(0.05f, LiftFactor() * EngineThrustScale);
            return Physics.gravity.magnitude / lift;
        }

        private void HoverProcess()
        {
            float heightError = hoverTargetHeight - HelicopterModel.position.y;
            float verticalSpeed = HelicopterModel.velocity.y;
            float correction = heightError * hoverAltitudeGain - verticalSpeed * hoverDamping;

            EngineForce = Mathf.Clamp(HoldEngine() + correction, MinEngineForce, MaxEngineForce);
        }

        // Circle the held spot at a fixed height, with the nose into the turn and a
        // steady bank, so the helicopter flies a smooth circle.
        private void LoiterProcess()
        {
            // Hold the height.
            float heightError = loiterHeight - HelicopterModel.position.y;
            float verticalSpeed = HelicopterModel.velocity.y;
            float correction = heightError * hoverAltitudeGain - verticalSpeed * hoverDamping;

            EngineForce = Mathf.Clamp(HoldEngine() + correction, MinEngineForce, MaxEngineForce);

            // Circle the centre.
            Vector3 position = HelicopterModel.position;
            Vector3 radial = new Vector3(position.x - loiterCentre.x, 0f, position.z - loiterCentre.z);
            float distance = radial.magnitude;
            if (distance < 0.01f)
            {
                radial = HelicopterModel.transform.forward;
                radial.y = 0f;
                if (radial.sqrMagnitude < 0.01f)
                    radial = Vector3.forward;
                distance = 0.01f;
            }
            Vector3 outward = radial / distance;
            float radiusDirection = loiterClockwise ? 1f : -1f;
            Vector3 tangent = Vector3.Cross(Vector3.up, outward) * radiusDirection;

            // Let the speed build up slowly, so pressing X does not kick the helicopter.
            loiterSpeedNow = Mathf.MoveTowards(
                loiterSpeedNow, loiterSpeed, loiterAcceleration * Time.fixedDeltaTime);

            // Speed along the circle, plus a small push back to the right radius.
            float radiusError = loiterRadius - distance;
            Vector3 desiredVelocity = tangent * loiterSpeedNow +
                outward * Mathf.Clamp(radiusError * 1.5f, -loiterSpeedNow, loiterSpeedNow);

            Vector3 velocity = HelicopterModel.velocity;
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            loiterBlend = Mathf.MoveTowards(loiterBlend, 1f,
                Time.fixedDeltaTime / Mathf.Max(0.01f, loiterBlendTime));

            Vector3 push = (desiredVelocity - horizontalVelocity) * loiterSpeedGain * loiterBlend;
            HelicopterModel.AddForce(push * HelicopterModel.mass, ForceMode.Force);

            // Point the nose along the circle.
            Vector3 noseTarget = desiredVelocity.sqrMagnitude > 0.01f ? desiredVelocity : tangent;
            float targetYaw = Mathf.Atan2(noseTarget.x, noseTarget.z) * Mathf.Rad2Deg;
            float headingError = Mathf.DeltaAngle(
                HelicopterModel.transform.eulerAngles.y, targetYaw);
            float yawSpeed = HelicopterModel.angularVelocity.y;
            float yawForce = (headingError * 2f - yawSpeed * 3f) * loiterBlend;
            HelicopterModel.AddTorque(Vector3.up * yawForce * HelicopterModel.mass, ForceMode.Force);

            // Lean into the turn. The tilt code turns hRoll into the body roll, so a full
            // command is one TurnTiltForce. The command builds up over a few frames.
            float speedFraction = loiterSpeed > 0.01f ? loiterSpeedNow / loiterSpeed : 1f;
            float bankCommand = Mathf.Clamp(
                loiterBank * speedFraction / Mathf.Max(1f, TurnTiltForce), -1f, 1f) * loiterBlend;
            hMove = Vector2.zero;
            hTurn = 0f;
            hRoll = loiterClockwise ? bankCommand : -bankCommand;
        }

        private void AutoLandProcess()
        {
            // Stop the side drift and keep the body level.
            Vector3 velocity = HelicopterModel.velocity;
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);
            HelicopterModel.AddForce(-horizontalVelocity * 2f * HelicopterModel.mass, ForceMode.Force);

            hMove = Vector2.zero;
            hRoll = 0f;
            hTurn = 0f;

            if (distanceToGround <= autoLandTouchdownHeight)
            {
                EngineForce = MinEngineForce;
                autoLandActive = false;
                IsOnGround = true;
                return;
            }

            // Descend fast when high up and slow down near the ground, so a landing from
            // any height is quick but the touchdown stays gentle.
            float slowDown = Mathf.Clamp01((distanceToGround - 5f) / Mathf.Max(1f, autoLandSlowDownHeight));
            float descentSpeed = Mathf.Lerp(autoLandTouchdownSpeed, autoLandFastSpeed, slowDown);

            float verticalSpeed = HelicopterModel.velocity.y;
            float speedError = -descentSpeed - verticalSpeed;
            float correction = speedError * autoLandSpeedGain;

            EngineForce = Mathf.Clamp(HoldEngine() + correction, MinEngineForce, MaxEngineForce);
        }

        private void ProcessingMobileInputs()
        {
            if (!IsOnGround)
            {
                hMove.x = Input.GetAxis( horizontalAxis);
                hMove.y = Input.GetAxis( verticalAxis);
            }
            else
            {
                hMove.x = 0;
                hMove.y = 0;
            }

            if (Input.GetAxis(jumpButton) > 0)
            {
                EngineForce += MaxEngineForce * enginePowerRate * Time.fixedDeltaTime;
            }
            else
            if (Input.GetAxis(jumpButton) < 0)
            {
                EngineForce -= MaxEngineForce * enginePowerRate * Time.fixedDeltaTime;
            }
        }


        private void ProcessingInputs()
        {
            // The on screen joystick writes the same two axes on every platform, so add
            // it to the keys instead of using it on mobile only.
            float joystickVertical = isVirtualJoystick ? GetInput(verticalAxis) : 0f;
            float joystickHorizontal = isVirtualJoystick ? GetInput(horizontalAxis) : 0f;

            if (!IsOnGround)
            {
                hMove.y = Mathf.Clamp(
                    GetKeyboardAxis(KeyCode.S, KeyCode.W) + joystickVertical, -1f, 1f);
                hRoll = Mathf.Clamp(
                    GetKeyboardAxis(KeyCode.A, KeyCode.D) + joystickHorizontal, -1f, 1f);

                // Sideways, the joystick turns with the nose like A and D do.
                hMove.x = Mathf.Clamp(
                    GetKeyboardAxis(KeyCode.LeftArrow, KeyCode.RightArrow) +
                    GetKeyboardAxis(KeyCode.Q, KeyCode.E) + joystickHorizontal, -1f, 1f);
            }
            else
            {
                hMove.x = 0f;
                hMove.y = 0f;
                hRoll = 0f;
            }

            // Any normal flight key takes manual control back from an assist.
            float engineInput = GetEngineInput();
            if (Mathf.Abs(engineInput) > 0.01f ||
                Mathf.Abs(hMove.x) > 0.01f ||
                Mathf.Abs(hMove.y) > 0.01f ||
                Mathf.Abs(hRoll) > 0.01f)
            {
                CancelAssists();
            }

            if (autoCruiseEnabled)
            {
                if (autoCruise)
                {
                    EngineForce = Mathf.MoveTowards(
                        EngineForce,
                        MaxEngineForce,
                        autoCruisePowerRate * MaxEngineForce * Time.fixedDeltaTime);

                    if (!IsOnGround)
                        hMove.y = 1f;

                    return;
                }
            }

            if (engineInput > 0f)
                EngineForce += MaxEngineForce * enginePowerRate * Time.fixedDeltaTime;
            else
            if (engineInput < 0f)
                EngineForce -= MaxEngineForce * enginePowerRate * Time.fixedDeltaTime;
        }

        public void RefreshRotors()
        {
            EngineForce = EngineForce;
        }

        public void SetAutoCruiseEnabled(bool enabled)
        {
            autoCruiseEnabled = enabled;
            if (!enabled)
                autoCruise = false;
        }

        private void UpdateAutoCruise()
        {
            bool manualPitch = Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.S);
            bool manualEngine = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.DownArrow) ||
                                Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftShift);

            if (Input.GetKeyDown(autoCruiseKey))
            {
                autoCruise = !autoCruise;
                if (autoCruise)
                    CancelAssists();
            }

            if (manualPitch || manualEngine)
                autoCruise = false;
        }

        private float GetEngineInput()
        {
            float engine = GetKeyboardAxis(KeyCode.DownArrow, KeyCode.UpArrow);
            engine += GetKeyboardAxis(KeyCode.Space, KeyCode.LeftShift);

            if (isVirtualJoystick)
                engine += GetInput(jumpButton);

            return Mathf.Clamp(engine, -1f, 1f);
        }

        private static float GetKeyboardAxis(KeyCode negative, KeyCode positive)
        {
            float value = 0f;
            if (Input.GetKey(negative))
                value -= 1f;
            if (Input.GetKey(positive))
                value += 1f;
            return value;
        }

        private float GetInput(string input)
        {
            if(isVirtualJoystick)
                return SimpleInput.GetAxis(input);
            else
                return Input.GetAxis(input);
        }
        

        private void OnCollisionEnter()
        {
            IsOnGround = true;
        }

        private void OnCollisionExit()
        {
            IsOnGround = false;
        }

//TODO temp move to events
        private void Visualize()
        {
            if (DustAirController != null)
            {
                DustAirController.ProgressEngineValue(EngineForce);
                DustAirController.VisualizeDustGround(DistanceToGround, PointToGround);
            }

            if (UIViewController.runtime.HeigthUpView != null)
                UIViewController.runtime.HeigthUpView.text = string.Format("To Ground [ {0} ] m",
                    (int)DistanceToGround);

            if (UIViewController.runtime.EngineForceView != null)
                UIViewController.runtime.EngineForceView.text = string.Format("Engine [ {0} / {1} ] ", (int)EngineForce, (int)MaxEngineForce);

            // if (UIViewController.runtime.UpDragView != null)
            //     UIGameController.runtime.UpDragView.text = string.Format("Up Force [ {0} ] f",
            //         (int)CurrentHeightForce);

            if (UIViewController.runtime.HeigthView != null)
                UIViewController.runtime.HeigthView.text = string.Format("Heigth  [ {0} ] m", (int)transform.position.y);
        }

    }
}
