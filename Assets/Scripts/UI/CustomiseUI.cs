// ============================================================
// Title:       CustomiseUI
// Version:     1.0
// Written by:  Ashar
// Description: The Customise menu (on its Frame): pick the hair,
//              glasses, coat and backpack. Each choice is a
//              LookOption tile placed by hand. Picking one saves it
//              and changes the player straight away.
//              The professor in the window stands on the
//              CustomiseStage, off to the side of the Hub, filmed by
//              its own camera. The stage is only on while the menu is
//              open. Its Animator (Animations/Customise) moves the
//              camera: the face for hair and glasses, the back for
//              backpacks, the front for coats.
// ============================================================

using UnityEngine;

public class CustomiseUI : MonoBehaviour
{
    public GameObject stage;
    public Animator stageAnimator;
    public PlayerLook professor;     //the one on the stage
    public TurnOnDrag turner;

    static readonly int View = Animator.StringToHash("View");

    //fresh tiles every time the menu opens
    void OnEnable()
    {
        PlayerLook.Changed += Refresh;
        stage.SetActive(true);
        turner.Straighten(true);
        Refresh();
    }

    void OnDisable()
    {
        PlayerLook.Changed -= Refresh;
        if (stage != null)
            stage.SetActive(false);
    }

    void Refresh()
    {
        foreach (LookOption option in GetComponentsInChildren<LookOption>(true))
            option.Refresh(professor);
    }

    public void Pick(LookPart part, string id)
    {
        PlayerLook.Wear(part, id);
        Debug.Log("Now wearing " + part + " " + id);

        //0 front, 1 face, 2 back
        stageAnimator.SetInteger(View, part == LookPart.Backpack ? 2 : part == LookPart.Coat ? 0 : 1);
        turner.Straighten(false);
    }
}
