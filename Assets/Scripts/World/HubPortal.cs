using UnityEngine;
using UnityEngine.SceneManagement;

// put this on a portal with a trigger collider
// walk into it and it loads the level
// if its locked it shows a message instead
// updated by Ashar: Level, a finished level's portal turns white (Completed bool on the portal's animator)
public class HubPortal : MonoBehaviour
{
    public string sceneName = "Scene 1 Plains";  // scene to load, must be in build settings
    public bool locked = false;
    public int level = 1;             // which level this portal is for (white once that level is finished)

    public GameObject lockedMessage;  // text that says the portal is locked
    public float showMessageFor = 2f; // seconds

    private float hideTime;
    private Animator animator;
    private bool hasCompleted;

    static readonly int CompletedParam = Animator.StringToHash("Completed");

    void Start()
    {
        animator = GetComponent<Animator>();
        if (animator != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.nameHash == CompletedParam)
                    hasCompleted = true;
    }

    void Update()
    {
        // white while its level is finished (checked every frame so the admin panel shows straight away)
        if (hasCompleted && ProfileManager.Profile != null)
            animator.SetBool(CompletedParam, ProfileManager.Profile.IsLevelComplete(level));

        // hide the locked message after a bit
        if (lockedMessage != null && lockedMessage.activeSelf && Time.time > hideTime)
            lockedMessage.SetActive(false);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        if (locked)
        {
            if (lockedMessage != null)
            {
                lockedMessage.SetActive(true);
                hideTime = Time.time + showMessageFor;
            }
            return;
        }

        SceneManager.LoadScene(sceneName);
    }
}
