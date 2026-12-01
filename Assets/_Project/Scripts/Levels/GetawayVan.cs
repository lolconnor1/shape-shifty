using UnityEngine;

namespace ShapeShifty.Levels
{
    // The burglar's van, for the opening and ending cutscenes. Whatever moves it, the wheels
    // turn to match. DoorOpen (0 shut, 1 open) swings the driver's door; DoorStep is where
    // someone getting out stands, and RoofSeat is where a passenger on the roof sits.
    public class GetawayVan : MonoBehaviour
    {
        [Tooltip("Each wheel's pivot: spun about its X axis as the van rolls.")]
        [SerializeField] Transform[] wheels;
        [SerializeField] float wheelRadius = 0.42f;
        [Tooltip("Hinged at its front edge.")]
        [SerializeField] Transform driverDoor;
        [SerializeField] float doorOpenAngle = 70f;
        [SerializeField] Transform doorStep;
        [SerializeField] Transform roofSeat;

        public Transform DoorStep => doorStep;
        public Transform RoofSeat => roofSeat;
        public float DoorOpen { get; set; }

        Vector3 lastPosition;
        Quaternion doorRest;

        void Awake()
        {
            lastPosition = transform.position;
            if (driverDoor != null) doorRest = driverDoor.localRotation;
        }

        void LateUpdate()
        {
            Vector3 moved = transform.position - lastPosition;
            lastPosition = transform.position;
            float roll = Vector3.Dot(moved, transform.forward) / wheelRadius * Mathf.Rad2Deg;
            foreach (var wheel in wheels) if (wheel != null) wheel.Rotate(roll, 0f, 0f, Space.Self);
            if (driverDoor != null)
                driverDoor.localRotation = doorRest * Quaternion.Euler(0f, doorOpenAngle * Mathf.SmoothStep(0f, 1f, DoorOpen), 0f);
        }
    }
}
