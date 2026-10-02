using UnityEngine;

public class DoorTrigger : MonoBehaviour
{
    public DoorScript.Door door;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            door.playerNearby = true;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            door.playerNearby = false;
        }
    }
}