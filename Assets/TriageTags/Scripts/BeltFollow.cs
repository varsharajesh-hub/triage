using UnityEngine;

// Keeps the bag at the trainee's right hip.
// Height follows the HEAD, but direction follows the BODY (the XR Origin), so turning
// your head to look at the bag doesn't make the bag run away.
public class BeltFollow : MonoBehaviour
{
    public Transform head;   // XR Origin > Camera Offset > Main Camera
    public Transform body;   // XR Origin (XR Rig)

    public float down = 0.6f;      // metres below the eyes (roughly hip height)
    public float right = 0.25f;    // metres to the right
    public float forward = 0.15f;  // metres in front, so it isn't inside your leg

    // LateUpdate runs after everything else has moved this frame (including the headset),
    // so the bag never lags one frame behind.
    void LateUpdate()
    {
        // The body's flat forward direction (ignore any tilt).
        Vector3 bodyForward = body.forward;
        bodyForward.y = 0;
        bodyForward.Normalize();
        Vector3 bodyRight = Vector3.Cross(Vector3.up, bodyForward);

        transform.position = head.position
                           + Vector3.down * down
                           + bodyRight * right
                           + bodyForward * forward;
        transform.rotation = Quaternion.LookRotation(bodyForward);
    }
}