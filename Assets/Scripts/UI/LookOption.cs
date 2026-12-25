// ============================================================
// Title:       LookOption
// Version:     1.0
// Written by:  Ashar
// Description: One tile in the Customise menu (the LookOption
//              prefab): a hair colour, pair of glasses, coat colour
//              or backpack. Set Part and the Id of its row on the
//              Player_Model's PlayerLook. The name and colour come
//              from that row. Pressing it wears it, the gold ring
//              is on the one being worn.
// ============================================================

using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class LookOption : MonoBehaviour
{
    public LookPart part;
    public string id;

    [Header("Tile parts")]
    public RawImage picture;     //white picture for hair and coats, it takes the colour
    public Text label;
    public GameObject picked;

    //listeners
    void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Pick);
    }

    public void Refresh(PlayerLook look)
    {
        label.text = look.NameOf(part, id);
        picture.enabled = picture.texture != null;
        if (part == LookPart.Hair || part == LookPart.Coat)
            picture.color = look.ColourOf(part, id);
        picked.SetActive(ProfileManager.Profile.GetLook(part) == id);
    }

    void Pick()
    {
        GetComponentInParent<CustomiseUI>().Pick(part, id);
    }
}
