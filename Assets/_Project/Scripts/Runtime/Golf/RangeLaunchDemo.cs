
//only for demo purposes

using UnityEngine;
using UnityEngine.InputSystem;

public class RangeLaunchDemo : MonoBehaviour
{
    [SerializeField] private GolfBallPhysics ball;

    private void Update()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame &&
            ball != null)
        {
            Vector3 velocity = new Vector3(0f, 12f, 35f);
            Vector3 spin = Vector3.right * -320f;

            ball.Launch(velocity, spin);
        }
    }
}