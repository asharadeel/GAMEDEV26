using UnityEngine;
using UnityEngine.UI;

// goes on the key pedestal of a locked level portal in the hub (part of the Models/LevelPortal prefab)
// level 2 takes the gold key, level 3 the purple key (own profile flags, separate from the boss's portal piece/shard)
// once the player has the key, walking up (or clicking the portal) asks them to place it
// placing it puts the key in the pedestal and opens the portal
// theres no level 2 or 3 yet so the open portal doesnt take you anywhere
// updated by Ashar: works for level 2 and 3, shows the placed key, wires its own place button,
// plays the portal's Locked/Open animation and the key's Insert animation (Assets/Animations)
public class PortalSlot : MonoBehaviour
{
    public int level = 2;                // 2 = gold key, 3 = purple key
    public GameObject placedKey;         // the key model in the pedestal, shown once placed
    public Renderer slot;                // optional: changes to openMaterial once placed
    public Renderer circle;              // optional: the portal itself
    public Material openMaterial;
    public RadiusUI approach;            // the circle in front of the portal
    public GameObject placePrompt;       // frame of the "place the key?" pop up
    public Button placeButton;           // its place button (wired up here, no need to set it in the inspector)
    public HubPortal hubPortal;
    public Animator portalAnimator;      // the LevelPortal's animator (Locked bool: dim slow spiral)

    static readonly int LockedParam = Animator.StringToHash("Locked");
    static readonly int InsertParam = Animator.StringToHash("Insert");

    bool HasKey
    {
        get { return level == 3 ? ProfileManager.Profile.HasPurpleKey : ProfileManager.Profile.HasGoldKey; }
    }

    bool IsOpen
    {
        get { return level == 3 ? ProfileManager.Profile.Portal3Open : ProfileManager.Profile.Portal2Open; }
    }

    void Start()
    {
        if (placeButton != null)
            placeButton.onClick.AddListener(Place);
        if (placedKey != null)
            placedKey.SetActive(false);
        if (portalAnimator == null)
            portalAnimator = GetComponentInParent<Animator>();

        if (IsOpen)
            Open();
        else
        {
            SetLocked(true);
            if (HasKey && approach != null && placePrompt != null)
                approach.ui = placePrompt;   // ask to place the key instead of the normal locked pop up
        }
    }

    // the place button on the pop up calls this
    public void Place()
    {
        PlayerProfile p = ProfileManager.Profile;
        if (level == 3)
        {
            p.HasPurpleKey = false;
            p.Portal3Open = true;
        }
        else
        {
            p.HasGoldKey = false;
            p.Portal2Open = true;
        }
        ProfileManager.Save();

        if (placePrompt != null)
            placePrompt.SetActive(false);

        Open();
        Animator keyAnimator = placedKey != null ? placedKey.GetComponent<Animator>() : null;
        if (keyAnimator != null)
            keyAnimator.SetTrigger(InsertParam);   // the key drops into the pedestal
        FloatingText.Show(transform.position + Vector3.up * 6f, "Portal " + level + " opened!");
    }

    void SetLocked(bool locked)
    {
        if (portalAnimator != null)
            portalAnimator.SetBool(LockedParam, locked);
    }

    void Open()
    {
        SetLocked(false);
        if (placedKey != null)
            placedKey.SetActive(true);
        if (slot != null && openMaterial != null)
            slot.sharedMaterial = openMaterial;
        if (circle != null && openMaterial != null)
            circle.sharedMaterial = openMaterial;

        // open but nothing to go to yet, so no pop ups and no locked message
        if (approach != null)
        {
            approach.ui = null;
            approach.description = "Open. Nothing through here yet";
        }
        if (hubPortal != null)
            hubPortal.lockedMessage = null;
    }

    // right click the component for these while testing (the admin panel has them too)
    [ContextMenu("Give Key (testing)")]
    void GiveKey()
    {
        if (level == 3)
        {
            ProfileManager.Profile.HasPurpleKey = true;
            ProfileManager.Profile.Portal3Open = false;
        }
        else
        {
            ProfileManager.Profile.HasGoldKey = true;
            ProfileManager.Profile.Portal2Open = false;
        }
        ProfileManager.Save();
    }
}
