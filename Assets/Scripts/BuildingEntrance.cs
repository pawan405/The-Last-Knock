using System.Collections;
using UnityEngine;

/// <summary>
/// Place this on an empty GameObject at the door entrance.
/// It creates two trigger zones - outside and inside the door.
/// Player touching either zone gets smoothly moved to the other side.
/// </summary>
public class BuildingEntrance : MonoBehaviour
{
    [Header("Teleport Points")]
    public Transform outsidePoint;
    public Transform insidePoint;

    [Header("Settings")]
    public float teleportDelay = 0.15f;
    public string playerTag = "Player";

    private bool isTeleporting = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isTeleporting) return;
        if (!other.CompareTag(playerTag) && other.GetComponent<AdvancedPlayerController>() == null) return;

        CharacterController cc = other.GetComponent<CharacterController>();
        if (cc == null) return;

        // Determine which side player is on and teleport to other side
        float distToOutside = Vector3.Distance(other.transform.position, outsidePoint.position);
        float distToInside = Vector3.Distance(other.transform.position, insidePoint.position);

        Transform destination = distToOutside < distToInside ? insidePoint : outsidePoint;

        StartCoroutine(TeleportPlayer(cc, destination));
    }

    /// <summary>Smoothly teleports the player by briefly disabling CharacterController.</summary>
    private IEnumerator TeleportPlayer(CharacterController cc, Transform destination)
    {
        isTeleporting = true;

        yield return new WaitForSeconds(teleportDelay);

        cc.enabled = false;
        cc.transform.position = destination.position;
        cc.enabled = true;

        yield return new WaitForSeconds(0.3f);
        isTeleporting = false;
    }

    private void OnDrawGizmos()
    {
        if (outsidePoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawSphere(outsidePoint.position, 0.3f);
        }

        if (insidePoint != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(insidePoint.position, 0.3f);
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position, new Vector3(3f, 3f, 1.5f));
    }
}
