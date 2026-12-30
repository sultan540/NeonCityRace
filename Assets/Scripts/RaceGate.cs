using UnityEngine;

// The four numbered gates and finish are serialized in each track.
// Accept crossings at the car centre, not at the bumper of a differently shaped FBX.
[RequireComponent(typeof(BoxCollider))]
public sealed class RaceGate : MonoBehaviour
{
    [Range(1,5)] public int gateIndex;
    public bool IsFinish => gateIndex == 5;

    void OnTriggerEnter(Collider other) => Check(other);
    void OnTriggerStay(Collider other) => Check(other);

    void Check(Collider other)
    {
        var rb = other.attachedRigidbody;
        if (!rb || !RaceMenu.Driving || !rb.TryGetComponent<RaceCarController>(out var car)) return;
        float line = transform.position.z;
        if (rb.velocity.z <= 0 || car.PreviousZ >= line || rb.position.z < line || rb.position.y < -0.2f) return;
        float fraction = Mathf.InverseLerp(car.PreviousZ, rb.position.z, line);
        RaceMenu.Current.Cross(car, this, fraction);
    }
}
