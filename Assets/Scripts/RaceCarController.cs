using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(BoxCollider), typeof(AudioSource))]
public sealed class RaceCarController : MonoBehaviour
{
    [Range(1, 2)] public int player;
    public float acceleration = 22, maxSpeed = 19, turnSpeed = 115, jumpSpeed = 3.9f;
    public Camera followCamera;
    public AudioClip collisionSound;
    public float PreviousZ { get; private set; }
    public int Passed { get; private set; }
    public int Lap { get; private set; } = 1;
    public bool Charged { get; private set; }
    public bool Shield { get; private set; }
    public bool Recovering => returnAt > 0;
    public bool WrongWay => body.velocity.z < -1.5f;
    public float Kph => new Vector2(body.velocity.x, body.velocity.z).magnitude * 3.6f;
    public float Nitro => Mathf.Max(0, nitroUntil - Time.time);
    public bool Slowed => Time.time < slowUntil;
    public bool Boosted => Time.time < fastUntil;
    public string Notice => Time.time < noticeUntil ? notice : "";
    public bool IsBraking { get; private set; }
    public bool IsGrounded { get; private set; }

    const float Grip = 22f;

    Rigidbody body;
    BoxCollider hull;
    Vector3 start, respawn;
    float fastUntil, nitroUntil, slowUntil, returnAt, nextHit, brakeAt, noticeUntil;
    float yaw, steer, throttle, jumpUntil, noJumpUntil, shake;
    bool handbrake, snap = true, waitingForClearance;
    string notice;
    CarEffects fx;

    RaceMenu Race => RaceMenu.Current;
    RaceCarController Opponent => Race.Cars[2 - player];

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        hull = GetComponent<BoxCollider>();

        // Both imported models have a 1.30 m track width and a 2.55 m body length.
        // One shared footprint keeps contact, gate and pad detection fair.
        hull.center = new Vector3(0, 0.4f, 0);
        hull.size = new Vector3(1.24f, 0.8f, 2.4f);
        hull.sharedMaterial = new PhysicMaterial("Arcade grip")
        {
            staticFriction = 0, dynamicFriction = 0, bounciness = 0,
            frictionCombine = PhysicMaterialCombine.Minimum
        };

        // Let the hull pivot on a lip and tumble when there is no road beneath it.
        body.constraints = RigidbodyConstraints.None;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        start = respawn = transform.position;
        PreviousZ = start.z;
        fx = new CarEffects(this);
    }

    void Update()
    {
        fx.Sound(RaceMenu.Driving && !Recovering, Kph, Nitro > 0);
        if (!RaceMenu.Driving || Recovering) return;

        bool first = player == 1;
        throttle = Axis(first ? KeyCode.W : KeyCode.UpArrow, first ? KeyCode.S : KeyCode.DownArrow);
        steer = Axis(first ? KeyCode.D : KeyCode.RightArrow, first ? KeyCode.A : KeyCode.LeftArrow);
        handbrake = Input.GetKey(first ? KeyCode.Space : KeyCode.RightAlt);

        if (Input.GetKeyDown(first ? KeyCode.R : KeyCode.Backspace))
        {
            Recover();
            return;
        }

        if (Input.GetKeyDown(first ? KeyCode.E : KeyCode.Return)) jumpUntil = Time.time + 0.14f;

        if (Input.GetKeyDown(first ? KeyCode.LeftShift : KeyCode.RightShift) && Charged && Nitro <= 0)
        {
            Charged = false;
            nitroUntil = Time.time + 3;
            slowUntil = 0;
            Message("NITRO", 0.7f);
            RaceSound.Play("Nitro", 0.8f, player);
        }
    }

    static float Axis(KeyCode plus, KeyCode minus) =>
        (Input.GetKey(plus) ? 1 : 0) - (Input.GetKey(minus) ? 1 : 0);

    void FixedUpdate()
    {
        if (!RaceMenu.Driving) return;

        PreviousZ = body.position.z;
        if (Recovering)
        {
            if (Time.time >= returnAt) Warp(respawn);
            return;
        }

        if (body.position.y < -3 || body.position.z < start.z - 6 || body.position.z > Race.FinishZ + 2)
        {
            Recover();
            return;
        }

        if (waitingForClearance &&
            (Mathf.Abs(body.position.z - Opponent.body.position.z) > 3.4f ||
             Mathf.Abs(body.position.x - Opponent.body.position.x) > 2.8f))
        {
            Physics.IgnoreCollision(hull, Opponent.hull, false);
            waitingForClearance = false;
        }

        Vector3 v = body.velocity;
        Quaternion rotation = body.rotation;
        Vector3 up = rotation * Vector3.up;
        Vector3 forward = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up);
        if (forward.sqrMagnitude > 0.01f)
            yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        else
            forward = Quaternion.AngleAxis(yaw, Vector3.up) * Vector3.forward;

        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);
        float speed = Vector3.Dot(v, forward);
        float dt = Time.fixedDeltaTime;

        // Two corners plus the centre allow driving with a small overhang.
        // Levelling needs support on both sides and at both ends.
        int corners = Mathf.Abs(v.y) < 0.6f && body.position.y > -0.15f
            ? SupportedCorners(forward, right)
            : 0;
        IsGrounded = corners >= 2 && up.y >= 0.7f;
        IsBraking = IsGrounded && (handbrake || (throttle < 0 && speed > 2));

        if (corners >= 3)
        {
            if (up.y > 0.5f)
            {
                // Dampen impact spin and ease pitch/roll back towards level.
                // Steering supplies yaw separately. Never target a compass heading.
                Vector3 levelRate = Vector3.Cross(up, Vector3.up) * 6f;
                body.angularVelocity = Vector3.Lerp(
                    body.angularVelocity, levelRate, 1f - Mathf.Exp(-20f * dt));
            }

            if (!IsGrounded)
            {
                // The hull material is frictionless. Scrub a supported body skid
                // without applying drive, lifting the car or pulling it sideways.
                body.velocity = Vector3.MoveTowards(v, Vector3.up * v.y, Grip * dt);
            }
        }

        if (IsGrounded)
        {
            if (IsBraking && speed > 7 && Time.time >= brakeAt)
            {
                RaceSound.Play("Brake", 0.48f, player);
                brakeAt = Time.time + 0.55f;
            }

            float limit = Slowed ? 10 : Nitro > 0 ? 28 : Boosted ? 25 : maxSpeed;
            float target = handbrake ? 0 : throttle > 0 ? limit : throttle < 0 ? -7 : 0;
            float rate = IsBraking ? 35 : throttle == 0 ? 5 : Nitro > 0 ? 32 : acceleration;
            speed = Mathf.MoveTowards(speed, target, rate * dt);
            float side = Vector3.Dot(v, right);
            side = Mathf.MoveTowards(side, 0, (handbrake ? 3 : Grip) * dt);

            Vector3 horizontal = forward * speed + right * side;
            if (Mathf.Abs(speed) > 0.5f && Mathf.Abs(steer) > 0.01f)
            {
                float degrees = steer * Mathf.Sign(speed) * turnSpeed * 0.5f
                    * Mathf.Clamp01(Mathf.Abs(speed) / 7) * dt;
                Quaternion turn = Quaternion.AngleAxis(degrees, Vector3.up);
                body.MoveRotation(turn * rotation);

                // Normal grip carries velocity through the same turn as the nose.
                // The handbrake deliberately lets the car rotate into a slide.
                if (!handbrake) horizontal = turn * horizontal;
            }

            v.x = horizontal.x;
            v.z = horizontal.z;
            if (jumpUntil > Time.time && Time.time > noJumpUntil)
            {
                v.y = jumpSpeed;
                jumpUntil = 0;
                noJumpUntil = Time.time + 0.5f;
                IsGrounded = false;
                RaceSound.Play("Air", 0.5f, player);
            }

            body.velocity = v;
        }

        fx.Trails(Nitro > 0 || Boosted, IsBraking && Mathf.Abs(speed) > 3, Shield);
    }

    int SupportedCorners(Vector3 forward, Vector3 right)
    {
        // Sample the flat road at the lowest hull height, even as the hull rolls.
        // Once the centre of mass clears the lip, a corner alone cannot give grip.
        Vector3 centre = body.worldCenterOfMass;
        centre.y = hull.bounds.min.y;
        if (!RoadBelow(centre)) return 0;

        Vector3 axle = forward * 0.95f;
        Vector3 offset = right * 0.5f;
        int count = 0;
        if (RoadBelow(centre + axle + offset)) count++;
        if (RoadBelow(centre + axle - offset)) count++;
        if (RoadBelow(centre - axle + offset)) count++;
        if (RoadBelow(centre - axle - offset)) count++;
        return count;
    }

    static bool RoadBelow(Vector3 point)
    {
        return Physics.Raycast(point + Vector3.up * 0.10f, Vector3.down, out RaycastHit hit,
                   0.14f, 1 << 8, QueryTriggerInteraction.Ignore)
            && hit.normal.y > 0.8f;
    }

    public bool Apply(TrackTile.Kind kind)
    {
        // Pads use course Z for gap clearance and speed limits, independent of steering.
        var v = body.velocity;
        switch (kind)
        {
            case TrackTile.Kind.Jump:
                if (v.y > 1 || Time.time < noJumpUntil) return false;
                // A minimum impulse lets even a slow approach clear the longest gap.
                v.z = Mathf.Max(v.z, 16);
                v.y = jumpSpeed;
                body.velocity = v;
                noJumpUntil = Time.time + 0.4f;
                jumpUntil = 0;
                Message("JUMP", 0.55f);
                break;

            case TrackTile.Kind.Speed:
                fastUntil = Time.time + 1.5f;
                slowUntil = 0;
                v.z = Mathf.Max(25, v.z);
                body.velocity = v;
                Message("SPEED PAD", 0.75f);
                break;

            case TrackTile.Kind.Nitro:
                if (Charged) return false;
                Charged = true;
                Message(player == 1 ? "NITRO  /  LEFT SHIFT" : "NITRO  /  RIGHT SHIFT", 1.3f);
                break;

            case TrackTile.Kind.Shield:
                if (Shield) return false;
                Shield = true;
                Message("SHIELD READY", 1);
                break;

            case TrackTile.Kind.Slow:
                if (Absorb()) return true;
                slowUntil = Time.time + 1.7f;
                fastUntil = nitroUntil = 0;
                v.z = Mathf.Min(v.z, 9);
                body.velocity = v;
                Message("SLOW ZONE", 1.15f);
                break;
        }

        fx.Burst(kind == TrackTile.Kind.Slow ? Color.red : Color.cyan, 18);
        return true;
    }

    bool Absorb()
    {
        if (!Shield) return false;
        Shield = false;
        Message("SHIELD BLOCK", 1);
        fx.Burst(new Color(0.75f, 0.38f, 1), 26);
        return true;
    }

    public void Message(string text, float seconds)
    {
        notice = text;
        noticeUntil = Time.time + seconds;
    }

    public void SaveGate(RaceGate gate)
    {
        Passed = gate.gateIndex;
        respawn = new Vector3(player == 1 ? -1.55f : 5.05f, 0.1f, gate.transform.position.z + 0.6f);
        Message("CHECKPOINT   " + Passed + " / 4", 0.9f);
    }

    public void NextLap()
    {
        Lap++;
        Passed = 0;
        respawn = start;
        Warp(start);
        Message("FINAL LAP", 1.35f);
    }

    void Recover()
    {
        returnAt = Time.time + 1;
        IsGrounded = IsBraking = false;
        body.velocity = body.angularVelocity = Vector3.zero;
        body.useGravity = false;
        body.detectCollisions = false;
        RaceSound.Play("Fall", 0.48f, player);
    }

    void Warp(Vector3 point)
    {
        returnAt = fastUntil = slowUntil = nitroUntil = jumpUntil = noJumpUntil = 0;
        Charged = Shield = IsBraking = IsGrounded = false;
        body.position = point;
        body.rotation = Quaternion.identity;
        PreviousZ = point.z;
        yaw = 0;
        body.velocity = body.angularVelocity = Vector3.zero;
        body.useGravity = body.detectCollisions = true;

        // The checkpoint has separate slots. If a rival parks in one, ignore that pair
        // until their footprints have separated, leaving all road collisions enabled.
        Physics.IgnoreCollision(hull, Opponent.hull, true);
        waitingForClearance = true;
        snap = true;
        fx.Burst(Color.white, 32);
        Message("BACK ON TRACK", 0.75f);
    }

    void OnCollisionEnter(Collision hit)
    {
        if (!RaceMenu.Driving || Time.time < nextHit || hit.contactCount == 0) return;
        ContactPoint contact = hit.GetContact(0);
        float force = Mathf.Abs(Vector3.Dot(hit.relativeVelocity, contact.normal));
        if (force < 2.4f || (contact.normal.y > 0.8f && force < 5)) return;
        nextHit = Time.time + 0.32f;
        if (Absorb()) return;
        shake = Race.Motion ? 0.1f : 0;
        fx.Burst(new Color(1, 0.51f, 0.08f), 20);
        RaceSound.Play("Impact", Mathf.Clamp(force / 14, 0.28f, 0.85f), player, collisionSound);
    }

    void LateUpdate()
    {
        if (!followCamera) return;
        var page = Race.Page;
        bool menu = page == RaceMenu.ScreenState.Home || page == RaceMenu.ScreenState.Select ||
                    page == RaceMenu.ScreenState.Guide || page == RaceMenu.ScreenState.Settings;
        followCamera.enabled = !menu || player == 1;
        if (menu)
        {
            if (player != 1) return;
            followCamera.rect = new Rect(0, 0, 1, 1);
            float phase = Race.Motion ? Mathf.Sin(Time.unscaledTime * 0.32f) : 0;
            followCamera.fieldOfView = 43;
            followCamera.transform.position = start + new Vector3(-3.3f + phase * 0.5f, 1.55f, -4.8f);
            followCamera.transform.LookAt(start + new Vector3(-0.45f, 0.75f, 1.5f));
            snap = true;
            return;
        }

        followCamera.rect = Race.VerticalSplit
            ? new Rect((player - 1) * 0.5f, 0, 0.5f, 1)
            : new Rect(0, player == 1 ? 0.5f : 0, 1, 0.5f);
        if (page == RaceMenu.ScreenState.Paused || page == RaceMenu.ScreenState.Results) return;

        float fov = Race.VerticalSplit ? 68 : 49;
        if (Race.Motion) fov += Mathf.Min(Kph / 17, 5) + (Nitro > 0 ? 6 : 0);
        float lerp = snap ? 1 : 1 - Mathf.Exp(-11 * Time.deltaTime);
        followCamera.fieldOfView = Mathf.Lerp(followCamera.fieldOfView, fov, lerp);
        Vector3 pivot = snap ? body.position : transform.position;
        pivot.y = Mathf.Max(0, pivot.y) * 0.45f;
        Vector3 desired = pivot + new Vector3(-yaw * 0.025f, 2.75f, -5.15f);
        Vector3 pos = Vector3.Lerp(followCamera.transform.position, desired, lerp);
        pos.z = desired.z;
        shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 0.6f);
        followCamera.transform.position = pos + Vector3.right * shake * Mathf.Sin(Time.time * 87);
        followCamera.transform.LookAt(pivot + new Vector3(yaw * 0.025f, 0.46f, 4.5f));
        snap = false;
    }
}
