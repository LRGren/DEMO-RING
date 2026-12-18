using UnityEngine;

public class PlayerUIInventoryManagerInputManager : MonoBehaviour
{
    PlayerControls playerControls;

    PlayerUIInventoryMenuManager playerUIInventoryMenuManager;

    [SerializeField] bool back = false;

    void Awake()
    {
        playerUIInventoryMenuManager = GetComponent<PlayerUIInventoryMenuManager>();
    }

    void OnEnable()
    {
        if (playerControls == null)
        {
            playerControls = new PlayerControls();

            playerControls.UI.B.started += i => back = true;
        }

        playerControls.Enable();
    }

    void OnDisable()
    {
        playerControls.Disable();
    }

    void Update()
    {
        HandlePlayerUIInventoryInputs();
    }

    private void HandlePlayerUIInventoryInputs()
    {
        if (back)
        {
            back = false;

            if (PlayerUIManager.instance.playerUIInventoryMenuManager.menu.activeSelf)
            {
                playerUIInventoryMenuManager.CloseInventoryMenu();
                PlayerUIManager.instance.playerUICharacterMenuManager.ReturnToCharacterMenu();
            }
        }
    }
}
