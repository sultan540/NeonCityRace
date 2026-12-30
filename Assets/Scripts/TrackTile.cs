using UnityEngine;

// A tile is shared. Its cooldown, charge and active effects belong to each car.
[RequireComponent(typeof(BoxCollider))]
public sealed class TrackTile : MonoBehaviour
{
    public enum Kind { Speed, Jump, Nitro, Slow, Shield }
    public Kind kind;
    public AudioClip activationSound;
    public ParticleSystem effect;
    readonly float[] readyAt = new float[3];

    void OnTriggerEnter(Collider other) => Touch(other);
    void OnTriggerStay(Collider other) => Touch(other);

    void Touch(Collider other)
    {
        var rb = other.attachedRigidbody;
        if (!RaceMenu.Driving || !rb || rb.velocity.z < 0.2f ||
            !rb.TryGetComponent<RaceCarController>(out var car) || car.Recovering) return;
        if (Time.time < readyAt[car.player] || rb.position.y < -0.12f || rb.position.y > 0.42f) return;
        if (!car.Apply(kind)) return;
        readyAt[car.player] = Time.time + 1.25f;
        if (effect) { effect.Clear(); effect.Play(); }
        RaceSound.Play(kind == Kind.Slow ? "Brake" : "Pickup", 0.52f, car.player,
                       kind == Kind.Slow ? null : activationSound);
    }
}
