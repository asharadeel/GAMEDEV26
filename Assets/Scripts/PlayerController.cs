// ============================================================
// Title:       PlayerController
// Version:     2.0
// Written by:  Ashar
// Updated by:  cthullu96 (v1.7: input system package)
//              ai use: input system change written with claude (anthropic), owner cthullu96
//              Ashar (v1.8: perspective camera option + FOV, used by the admin panel)
//              cthullu96 (v1.9: camera follows with a small delay and stays level when you jump)
//              Ali (v2.0: left/right arrows spin the camera, up/down arrows zoom, like roblox.
//              v2.1: can walk while a circle's menu is open, to walk off and close it)
// Description: WASD movement, jump, sprint and the follow camera.
//              Hold right click + drag (or hold the left/right arrows)
//              to spin the camera 360, scroll (or up/down arrows) to zoom.
//              WASD moves relative to the camera.
//              The ball takes the profile's colour.
// ============================================================

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(PlayerStats))]
public class PlayerController : MonoBehaviour
{
    [System.Serializable]
    public class CameraSettings
    {
        public Camera camera;

        //angle
        public float pitch = 35f;    //90 = straight top-down, 35 + yaw 45 = isometric
        public float yaw = 45f;
        public float roll = 0f;
        public float distance = 50f;
        public float orthographicSize = 10f; //bigger = see more
        public bool orthographic = true;     //false = perspective (admin panel testing)
        public float fieldOfView = 60f;      //perspective only

        [Header("Follow")]
        public float followDelay = 0.15f;    //seconds to catch up, 0 = snaps to the player
        public bool ignoreJumps = true;      //camera doesn't rise when you jump
        public float snapDistance = 15f;     //further than this (teleport, respawn) and it snaps

        [Header("Controls")]
        public float rotateSpeed = 4f;
        public float keyRotateSpeed = 120f;  //degrees per second while holding left/right arrow
        public float zoomStep = 1f;
        public float keyZoomSpeed = 8f;      //scroll notches per second while holding up/down arrow
        public float minZoom = 8f;
        public float maxZoom = 24f;
        public float startZoom = 13f;
        public float minFov = 20f;   //perspective zoom limits
        public float maxFov = 100f;
    }

    //true while a menu (OverlayUI) is open
    public static bool uiEnabled;

    [Header("Movement")]
    public float sprintMultiplier = 1.6f;
    public float jumpForce = 5f;

    public CameraSettings cameraSettings = new CameraSettings();

    //components
    private Rigidbody rb;
    private Collider col;
    private PlayerStats stats;
    private Vector3 input;
    private bool sprintHeld;

    //camera follow
    private Vector3 focus;          //the point the camera looks at
    private Vector3 focusVelocity;
    private bool hasFocus;

    //STARTING PROCEDURES
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        col = GetComponent<Collider>();
        stats = GetComponent<PlayerStats>();
        rb.freezeRotation = true; //stop the ball spinning from collisions

        //ball colour (left as is when testing a scene directly)
        Renderer ball = GetComponent<Renderer>();
        if (ProfileManager.HasProfile && ball != null)
            ball.material.color = ProfileManager.Profile.BallColour;

        CameraSettings c = cameraSettings;
        c.orthographicSize = Mathf.Clamp(c.startZoom, c.minZoom, c.maxZoom);
    }

    //LISTENERS
    void Update()
    {
        if (uiEnabled && OverlayUI.BlocksMovement)
        {
            input = Vector3.zero;
            sprintHeld = false;
            return;
        }

        Vector2 move = GameInput.Move.ReadValue<Vector2>();
        float x = move.x;
        float z = move.y;

        //match the camera so W always moves up the screen
        input = Quaternion.Euler(0f, cameraSettings.yaw, 0f) * new Vector3(x, 0f, z).normalized;
        sprintHeld = GameInput.Sprint.IsPressed();

        //a circle's menu is open (walk away menu): walking only, so the player can walk off and close it.
        //no jumping (space presses the menu's buttons) or camera (scrolling the menu would zoom)
        if (uiEnabled)
            return;

        if (GameInput.Jump.WasPressedThisFrame() && IsGrounded())
            rb.AddForce(Vector3.up * jumpForce, ForceMode.VelocityChange);

        CameraInput();
    }

    //CAMERA
    void CameraInput()
    {
        CameraSettings c = cameraSettings;

        //0.1 matches the old mouse x axis speed
        if (GameInput.RotateCamera.IsPressed())
            c.yaw = Mathf.Repeat(c.yaw + GameInput.Look.ReadValue<Vector2>().x * 0.1f * c.rotateSpeed, 360f);

        //left/right arrows spin the same way, right arrow = same as dragging right
        float keys = GameInput.RotateCameraKeys.ReadValue<float>();
        if (keys != 0f)
            c.yaw = Mathf.Repeat(c.yaw + keys * c.keyRotateSpeed * Time.unscaledDeltaTime, 360f);

        //one step per notch, raw scroll is much bigger than 1 on some mice
        float scroll = GameInput.Zoom.ReadValue<Vector2>().y;
        if (scroll != 0f)
            ZoomBy(Mathf.Sign(scroll));

        //holding up/down arrow zooms smoothly, keyZoomSpeed scroll notches a second
        float zoomKeys = GameInput.ZoomKeys.ReadValue<float>();
        if (zoomKeys != 0f)
            ZoomBy(zoomKeys * c.keyZoomSpeed * Time.unscaledDeltaTime);
    }

    //zooms in (positive) or out (negative) by a number of scroll notches,
    //kept between the min/max zoom (or min/max FOV in perspective)
    void ZoomBy(float steps)
    {
        CameraSettings c = cameraSettings;
        if (c.orthographic)
            c.orthographicSize = Mathf.Clamp(c.orthographicSize - steps * c.zoomStep, c.minZoom, c.maxZoom);
        else
            c.fieldOfView = Mathf.Clamp(c.fieldOfView - steps * c.zoomStep * 5f, c.minFov, c.maxFov);
    }

    //MOVEMENT
    void FixedUpdate()
    {
        float speed = stats.Profile.Speed;

        //sprint only while moving with stamina left
        stats.IsSprinting = sprintHeld && input != Vector3.zero && stats.Profile.Stamina > 0f;
        if (stats.IsSprinting)
            speed *= sprintMultiplier;

        rb.velocity = new Vector3(input.x * speed, rb.velocity.y, input.z * speed); //keep y for gravity
    }

    bool IsGrounded()
    {
        float distance = col.bounds.extents.y + 0.1f;
        return Physics.Raycast(transform.position, Vector3.down, distance, ~0, QueryTriggerInteraction.Ignore);
    }

    //CAMERA FOLLOW
    void LateUpdate()
    {
        UpdateFocus();
        ApplyCamera();
    }

    //moves the look point towards the player
    void UpdateFocus()
    {
        CameraSettings c = cameraSettings;
        Vector3 target = transform.position;

        //in the air: only follow the player down (falling off a ledge), not up
        if (c.ignoreJumps && hasFocus && col != null && !IsGrounded())
            target.y = Mathf.Min(focus.y, target.y);

        if (!hasFocus || c.followDelay <= 0f || Vector3.Distance(focus, target) > c.snapDistance)
        {
            focus = target;
            focusVelocity = Vector3.zero;
            hasFocus = true;
            return;
        }

        focus = Vector3.SmoothDamp(focus, target, ref focusVelocity, c.followDelay);
    }

    //updates the camera in the editor without pressing Play
    void OnValidate()
    {
        ApplyCamera();
    }

    void ApplyCamera()
    {
        Camera cam = cameraSettings.camera;
        if (cam == null)
            return;

        //outside play mode there's no look point yet, so use the player
        Vector3 lookAt = Application.isPlaying && hasFocus ? focus : transform.position;

        Quaternion rotation = Quaternion.Euler(cameraSettings.pitch, cameraSettings.yaw, cameraSettings.roll);
        cam.transform.rotation = rotation;
        cam.transform.position = lookAt - rotation * Vector3.forward * cameraSettings.distance;

        cam.orthographic = cameraSettings.orthographic;
        cam.orthographicSize = cameraSettings.orthographicSize;
        cam.fieldOfView = cameraSettings.fieldOfView;
    }
}
