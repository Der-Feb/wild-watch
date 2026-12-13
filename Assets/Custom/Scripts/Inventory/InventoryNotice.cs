using TMPro;
using UnityEngine;

// Put this on an ALWAYS-ACTIVE object on the UI canvas (outside the HUD group, last in the hierarchy).
// The label is a CHILD that stays inactive until a notice arrives, then switches itself off again.
// The script must not sit on the label: an inactive object never runs Start, so it would never listen.
public class InventoryNotice : MonoBehaviour
{
    public TMP_Text label;               // the child text; leave it inactive in the scene
    public InventoryManager inventory;   // optional: found automatically if left empty
    public float holdSeconds = 5f;

    [Tooltip("Prints what this script is doing to the Console. Untick once it works.")]
    public bool debugLog = true;

    float hideAt;

    void Start()
    {
        if (label != null)
            label.gameObject.SetActive(false);
        else
            Debug.LogWarning("InventoryNotice: Label is not assigned.", this);

        if (inventory == null)
            inventory = FindFirstObjectByType<InventoryManager>();

        if (inventory != null)
        {
            inventory.OnNotice += Show;
            if (debugLog) Debug.Log("InventoryNotice: listening for notices.", this);
        }
        else
        {
            Debug.LogWarning("InventoryNotice: no InventoryManager found.", this);
        }
    }

    void OnDestroy()
    {
        if (inventory != null)
            inventory.OnNotice -= Show;
    }

    void Update()
    {
        // Unscaled time: the notice must also expire while the game is paused.
        if (label != null && label.gameObject.activeSelf && Time.unscaledTime >= hideAt)
            label.gameObject.SetActive(false);
    }

    void Show(string message)
    {
        if (label == null) return;

        // The same message again (the player is pressing E repeatedly): the label just stays up and
        // the timer moves back, so it does not restart or flicker. A different message replaces the text.
        if (label.text != message) label.text = message;
        if (!label.gameObject.activeSelf) label.gameObject.SetActive(true);

        hideAt = Time.unscaledTime + holdSeconds;

        if (debugLog)
            Debug.Log($"InventoryNotice: showing \"{message}\" " +
                      $"(label active in hierarchy: {label.gameObject.activeInHierarchy}, text alpha: {label.color.a})", this);
    }
}