using UnityEngine;
using UnityEngine.InputSystem;

// ai use: written with claude (anthropic) to move the game onto the input system package. owner: cthullu96
// defend control added by Davud Jabiyev. ai use: claude opus 5.6 (claude code) used for planning, small code examples and debugging, owner Davud Jabiyev
//
// every control in the game lives here, made with the input system package
// so the keys only need changing in one place and a gamepad works too
// scripts just ask an action here if its held or was pressed this frame
public static class GameInput
{
    // player
    public static readonly InputAction Move;
    public static readonly InputAction Sprint;
    public static readonly InputAction Jump;
    public static readonly InputAction Attack;
    public static readonly InputAction Defend;         // added by Davud: hold C to block

    // camera
    public static readonly InputAction RotateCamera;   // hold to spin the camera
    public static readonly InputAction Look;           // mouse movement while spinning
    public static readonly InputAction Zoom;           // scroll wheel
    public static readonly InputAction RotateCameraKeys; // added by Ali: left/right arrows spin the camera
    public static readonly InputAction ZoomKeys;         // added by Ali: up/down arrows zoom in/out

    // weapons
    public static readonly InputAction Weapon1;
    public static readonly InputAction Weapon2;
    public static readonly InputAction Reload;

    // abilities, picked in the hub's inventory
    public static readonly InputAction AbilityQ;
    public static readonly InputAction AbilityE;

    // food and drink slots, keys 4 to 9 then 0
    public static readonly InputAction[] UseSlot;

    // menus and other keys
    public static readonly InputAction Interact;
    public static readonly InputAction Inventory;
    public static readonly InputAction Achievements;
    public static readonly InputAction HideUI;
    public static readonly InputAction Menu;
    public static readonly InputAction Flashlight;   // added by Ashar: F toggles the flashlight
    public static readonly InputAction AdminPanel;   // added by Ashar: P toggles the testing admin panel

    static GameInput()
    {
        // wasd or the left stick
        // the arrow keys work the camera instead: left/right spin (RotateCameraKeys), up/down zoom (ZoomKeys)
        Move = new InputAction("Move", InputActionType.Value);
        Move.AddCompositeBinding("2DVector")
            .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
            .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        Move.AddBinding("<Gamepad>/leftStick");

        Sprint = Button("Sprint", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
        Jump = Button("Jump", "<Keyboard>/space", "<Gamepad>/buttonSouth");
        Attack = Button("Attack", "<Mouse>/leftButton", "<Keyboard>/x", "<Gamepad>/rightTrigger");
        Defend = Button("Defend", "<Keyboard>/c", "<Gamepad>/leftTrigger");

        RotateCamera = Button("RotateCamera", "<Mouse>/rightButton");
        Look = new InputAction("Look", InputActionType.Value, "<Mouse>/delta");
        Zoom = new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll");

        // added by Ali: left/right arrows spin the camera, -1 left, 1 right
        RotateCameraKeys = new InputAction("RotateCameraKeys", InputActionType.Value);
        RotateCameraKeys.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");

        // added by Ali: up arrow zooms in, down arrow zooms out, 1 in, -1 out (same sign as scrolling up)
        ZoomKeys = new InputAction("ZoomKeys", InputActionType.Value);
        ZoomKeys.AddCompositeBinding("1DAxis")
            .With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");

        Weapon1 = Button("Weapon1", "<Keyboard>/1");
        Weapon2 = Button("Weapon2", "<Keyboard>/2");
        Reload = Button("Reload", "<Keyboard>/r", "<Gamepad>/buttonEast");

        AbilityQ = Button("AbilityQ", "<Keyboard>/q", "<Gamepad>/leftShoulder");
        AbilityE = Button("AbilityE", "<Keyboard>/e", "<Gamepad>/rightShoulder");

        string[] slotKeys = { "4", "5", "6", "7", "8", "9", "0" };
        UseSlot = new InputAction[slotKeys.Length];
        for (int i = 0; i < slotKeys.Length; i++)
            UseSlot[i] = Button("UseSlot" + slotKeys[i], "<Keyboard>/" + slotKeys[i]);

        Interact = Button("Interact", "<Keyboard>/e", "<Gamepad>/buttonWest");
        Inventory = Button("Inventory", "<Keyboard>/i", "<Gamepad>/buttonNorth");
        Achievements = Button("Achievements", "<Keyboard>/j");
        HideUI = Button("HideUI", "<Keyboard>/h");
        Menu = Button("Menu", "<Keyboard>/escape", "<Gamepad>/start");
        Flashlight = Button("Flashlight", "<Keyboard>/f", "<Gamepad>/dpad/up");
        AdminPanel = Button("AdminPanel", "<Keyboard>/p");

        // actions do nothing until theyre switched on
        Move.Enable();
        Look.Enable();
        Zoom.Enable();
        RotateCameraKeys.Enable();
        ZoomKeys.Enable();
        foreach (InputAction a in new[] { Sprint, Jump, Attack, RotateCamera, Weapon1, Weapon2, Reload, AbilityQ, AbilityE, Defend,
                                          Interact, Inventory, Achievements, HideUI, Menu, Flashlight, AdminPanel })
            a.Enable();
        foreach (InputAction a in UseSlot)
            a.Enable();
    }

    // where the mouse is on screen, used for aiming
    public static Vector2 PointerPosition
    {
        get { return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero; }
    }

    // a button with one or more keys
    static InputAction Button(string name, params string[] bindings)
    {
        InputAction action = new InputAction(name, InputActionType.Button);
        foreach (string b in bindings)
            action.AddBinding(b);
        return action;
    }
}
