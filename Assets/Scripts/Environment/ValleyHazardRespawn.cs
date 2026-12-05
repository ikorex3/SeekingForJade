using SeekingForJade.Jade;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Trigger volume placed beneath deep river channels and mountain chasms
    /// to safely return falling players or loose boulders back to the nearest bank/ledge.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ValleyHazardRespawn : MonoBehaviour
    {
        [SerializeField] private Transform safeReturnPoint;
        [SerializeField] private string returnToastMessage = "Current too strong — returned safely to the bank!";

        private float lastToastTime = -10f;

        private void Reset()
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (safeReturnPoint == null || other == null) return;

            if (other.TryGetComponent<CharacterController>(out var cc))
            {
                NetworkObject netObj = other.GetComponent<NetworkObject>();
                bool isLocal = netObj == null || !netObj.IsSpawned || netObj.IsOwner;
                if (!isLocal) return;

                cc.enabled = false;
                other.transform.position = safeReturnPoint.position;
                cc.enabled = true;

                if (Time.unscaledTime - lastToastTime >= 2.0f)
                {
                    lastToastTime = Time.unscaledTime;
                    GameHUD.EnsureExists().ShowToast(returnToastMessage, false, 3.0f);
                }
                return;
            }

            if (other.TryGetComponent<BazaarHandcart>(out var handcart))
            {
                NetworkManager nm = NetworkManager.Singleton;
                bool isServerOrOffline = nm == null || !nm.IsListening || nm.IsServer;
                if (!isServerOrOffline) return;

                handcart.ServerRecallToHome();
                GameHUD.EnsureExists().ShowToast("Handcart washed back to the courtyard!", false, 2.8f);
                return;
            }

            if (other.TryGetComponent<ProceduralRock>(out var rock) && !rock.IsMarketDisplay)
            {
                NetworkManager nm = NetworkManager.Singleton;
                bool isServerOrOffline = nm == null || !nm.IsListening || nm.IsServer;
                if (!isServerOrOffline) return;

                if (rock.TryGetComponent<Rigidbody>(out var rb) && !rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rock.transform.position = safeReturnPoint.position + Vector3.up * 1.15f;
            }
        }
    }
}
