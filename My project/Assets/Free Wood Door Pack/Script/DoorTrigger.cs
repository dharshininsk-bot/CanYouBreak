using UnityEngine;

public class DoorTrigger : MonoBehaviour
{
    public DoorScript.Door door;

    private void Start()
    {
        if (door == null)
        {
            door = GetComponentInParent<DoorScript.Door>();
            if (door == null)
            {
                door = GetComponent<DoorScript.Door>();
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // Player logic unchanged
        if (other.CompareTag("Player"))
        {
            if (door != null) door.playerNearby = true;
        }

        // Open door when monster enters interaction trigger zone
        if (other.CompareTag("Monster"))
        {
            Debug.Log($"[DoorTrigger] Monster entered interaction zone of '{gameObject.name}'. Opening door!");
            if (door != null && !door.open)
            {
                door.OpenDoor();
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        // Player logic unchanged
        if (other.CompareTag("Player"))
        {
            if (door != null) door.playerNearby = false;
        }
    }
}