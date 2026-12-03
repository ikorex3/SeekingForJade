using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

public class NetworkUI : MonoBehaviour
{
    private void OnGUI()
    {
        if (GameMenuController.Instance != null)
        {
            return;
        }

        // Ignore Space / Enter keyboard navigation in IMGUI while gameplay cursor is locked
        Event evt = Event.current;
        if (Cursor.lockState == CursorLockMode.Locked &&
            evt != null &&
            (evt.type == EventType.KeyDown || evt.type == EventType.KeyUp) &&
            (evt.keyCode == KeyCode.Space || evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter))
        {
            return;
        }

        GUILayout.BeginArea(new Rect(20, 20, 240, 160));

        NetworkManager manager = NetworkManager.Singleton;
        if (manager == null)
        {
            GUILayout.EndArea();
            return;
        }

        if (!manager.IsClient && !manager.IsServer)
        {
            if (GUILayout.Button("Host", GUILayout.Height(30)))
            {
                GUIUtility.keyboardControl = 0;
                manager.StartHost();
            }

            if (GUILayout.Button("Client", GUILayout.Height(30)))
            {
                GUIUtility.keyboardControl = 0;
                manager.StartClient();
            }
        }
        else
        {
            string status;
            if (manager.IsHost)
            {
                int count = manager.ConnectedClientsIds.Count;
                status = $"Host Mode ({count} {(count == 1 ? "player" : "players")})";
            }
            else if (manager.IsServer)
            {
                int count = manager.ConnectedClientsIds.Count;
                status = $"Server Mode ({count} {(count == 1 ? "player" : "players")})";
            }
            else
            {
                status = "Client Connected";
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                GUILayout.Label($"{status}\n[Esc] Unlock Cursor for Menu");
            }
            else
            {
                GUILayout.Label(status);

                if (GUILayout.Button("Disconnect", GUILayout.Height(30)))
                {
                    GUIUtility.keyboardControl = 0;
                    manager.Shutdown();
                    SeekingForJade.Environment.LobbyCameraController.RefreshActiveState();
                    GameHUD.Instance?.SetPrompt("");
                    GameHUD.Instance?.HideMiniGame();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        GUILayout.EndArea();
    }
}
