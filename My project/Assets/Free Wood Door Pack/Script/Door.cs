using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

namespace DoorScript
{
	[RequireComponent(typeof(AudioSource))]

	public class Door : MonoBehaviour {
		public bool open;
		public float smooth = 1.0f;
		float DoorOpenAngle = -90.0f;
		float DoorCloseAngle = 0.0f;
		public bool playerNearby = false;
		public AudioSource asource;
		public AudioClip openDoor,closeDoor;

		private NavMeshObstacle navObstacle;

		// Use this for initialization
		void Start () {
			asource = GetComponent<AudioSource> ();
			navObstacle = GetComponent<NavMeshObstacle>();
			if (navObstacle == null)
			{
				navObstacle = GetComponentInParent<NavMeshObstacle>();
			}

			if (navObstacle != null)
			{
				// Ensure carving is enabled so NavMesh is recalculated around door
				navObstacle.carving = true;
				navObstacle.enabled = !open;
				Debug.Log($"[Door Debug] Initialized '{gameObject.name}' with NavMeshObstacle enabled: {navObstacle.enabled}");
			}
			else
			{
				Debug.LogWarning($"[Door Debug] Door '{gameObject.name}' has no NavMeshObstacle component attached!");
			}
		}

		// Update is called once per frame
		void Update()
		{
			if (playerNearby && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
			{
				OpenDoor();
			}

			if (open)
			{
				var target = Quaternion.Euler(0, DoorOpenAngle, 0);

				transform.localRotation = Quaternion.Slerp(
					transform.localRotation,
					target,
					Time.deltaTime * 5 * smooth
				);
			}
			else
			{
				var target1 = Quaternion.Euler(0, DoorCloseAngle, 0);

				transform.localRotation = Quaternion.Slerp(
					transform.localRotation,
					target1,
					Time.deltaTime * 5 * smooth
				);
			}
		}

		public void OpenDoor(){
			open = !open;

			if (navObstacle != null)
			{
				navObstacle.enabled = !open;
				Debug.Log($"[Door Debug] Door '{gameObject.name}' toggled open to {open}. NavMeshObstacle enabled: {navObstacle.enabled}");
			}

			if (asource != null)
			{
				asource.clip = open ? openDoor : closeDoor;
				asource.Play();
			}
		}

		public void ForceOpenDoor()
		{
			if (!open)
			{
				OpenDoor();
			}
		}
	}
}