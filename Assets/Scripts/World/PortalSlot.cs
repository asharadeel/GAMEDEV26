using UnityEngine;
using UnityEngine.UI;

// goes on the shard pedestal of a locked level portal in the hub (part of the Models/LevelPortal prefab)
// each locked level has its own massive shard: level 2 the gold one, level 3 the purple one
// (own profile flags, separate from the boss's portal piece)
// once the player has the shard, coming back to the hub places it by itself:
// the shard drops onto the pedestal and the portal opens (no pop up to press)
// updated by Ashar: works for level 2 and 3, shows the placed shard, wires its own place button,
// plays the portal's Locked/Open animation and the shard's Insert animation (Assets/Animations/Shards),
// level shards instead of keys, Opens Scene: the level an opened portal loads (Level 2 = Scene 2 Desert),
// the shard places itself when you arrive in the hub holding it
public class PortalSlot : MonoBehaviour
{
    public int level = 2;                // 2 = gold shard, 3 = purple shard
    public GameObject placedShard;       // the level shard on the pedestal, shown once placed
    public Renderer slot;                // optional: changes to openMaterial once placed
    public Renderer circle;              // optional: the portal itself
    public Material openMaterial;
    public RadiusUI approach;            // the circle in front of the portal
    public GameObject placePrompt;       // frame of the "place the shard?" pop up
    public Button placeButton;           // its place button (wired up here, no need to set it in the inspector)
    public HubPortal hubPortal;
    public string opensScene = "";       // scene the open portal loads (must be in build settings), empty = nothing behind it yet
    public Animator portalAnimator;      // the LevelPortal's animator (Locked bool: dim slow spiral)
    public float placeDelay = 1f;        // seconds after arriving in the hub before the shard places itself

    static readonly int LockedParam = Animator.StringToHash("Locked");
    static readonly int InsertParam = Animator.StringToHash("Insert");

    bool HasShard
    {
        get { return level == 3 ? ProfileManager.Profile.HasLevel3Shard : ProfileManager.Profile.HasLevel2Shard; }
    }

    bool IsOpen
    {
        get { return level == 3 ? ProfileManager.Profile.Portal3Open : ProfileManager.Profile.Portal2Open; }
    }

    void Start()
    {
        if (placeButton != null)
            placeButton.onClick.AddListener(Place);
        if (placedShard != null)
            placedShard.SetActive(false);
        if (portalAnimator == null)
            portalAnimator = GetComponentInParent<Animator>();

        if (IsOpen)
            Open();
        else
        {
            SetLocked(true);
            if (HasShard)
                Invoke(nameof(Place), placeDelay);   // back from the level with the shard: it goes in by itself
        }
    }

    // the place button on the pop up calls this
    public void Place()
    {
        PlayerProfile p = ProfileManager.Profile;
        if (level == 3)
        {
            p.HasLevel3Shard = false;
            p.Portal3Open = true;
        }
        else
        {
            p.HasLevel2Shard = false;
            p.Portal2Open = true;
        }
        ProfileManager.Save();

        if (placePrompt != null)
            placePrompt.SetActive(false);

        Open();
        Animator shardAnimator = placedShard != null ? placedShard.GetComponent<Animator>() : null;
        if (shardAnimator != null)
            shardAnimator.SetTrigger(InsertParam);   // the shard drops onto the pedestal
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
        if (placedShard != null)
            placedShard.SetActive(true);
        if (slot != null && openMaterial != null)
            slot.sharedMaterial = openMaterial;
        if (circle != null && openMaterial != null)
            circle.sharedMaterial = openMaterial;

        bool leadsSomewhere = !string.IsNullOrEmpty(opensScene) && hubPortal != null;
        if (leadsSomewhere)
        {
            // walking in loads the level
            hubPortal.sceneName = opensScene;
            hubPortal.locked = false;
        }

        // no pop ups and no locked message on an open portal
        if (approach != null)
        {
            approach.ui = null;
            approach.description = leadsSomewhere ? "Open. Walk in to start Level " + level : "Open. Nothing through here yet";
        }
        if (hubPortal != null)
            hubPortal.lockedMessage = null;
    }

    // right click the component for these while testing (the admin panel has them too)
    [ContextMenu("Give Shard (testing)")]
    void GiveShard()
    {
        if (level == 3)
        {
            ProfileManager.Profile.HasLevel3Shard = true;
            ProfileManager.Profile.Portal3Open = false;
        }
        else
        {
            ProfileManager.Profile.HasLevel2Shard = true;
            ProfileManager.Profile.Portal2Open = false;
        }
        ProfileManager.Save();
    }
}
