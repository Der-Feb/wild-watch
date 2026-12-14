using System.Collections.Generic;
using TMPro;
using UnityEngine;

// The ONE station prefab for every item. Nothing in it is specific to an item:
// the item, its name, icon, display model and model scale all come from the ItemData.
// Put it on an empty object with a Collider set to "Is Trigger".
// Children: an empty "Visual" pivot (the big model is built inside it) and an empty "LabelAnchor" above it.
// The count label itself is created on the shared UI canvas (see WorldLabelLayer).
// This does NOT use the raycast detector: it works by walking into the trigger.
public class ItemStation : MonoBehaviour
{
    // Every active station registers itself, so InventoryManager can find the nearest station
    // for an item (to merge a dropped unit) and avoid placing a new one on top of another.
    static readonly List<ItemStation> all = new List<ItemStation>();
    public static IReadOnlyList<ItemStation> All => all;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => all.Clear();

    [Header("Stock")]
    public ItemData item;
    public int stock = 5;

    [Header("Player")]
    public InventoryManager inventory;   // optional: found automatically if left empty
    public string playerTag = "Player";  // the root object of the player must have this tag

    [Header("Display")]
    public Transform visual;         // pivot for the big model; left EMPTY, it is built from item.worldPrefab
    public float spinSpeed = 60f;    // degrees per second
    public float bobHeight = 0.25f;
    public float bobSpeed = 2f;

    [Header("Label (screen space)")]
    public Transform labelAnchor;        // empty object above the model; the label follows it
    public float labelMaxDistance = 25f; // hide the label beyond this distance
    public bool autoFitLabel;            // the spawner turns this on: the anchor is placed just above the model
    public float labelGap = 0.3f;        // space between the top of the model and the label

    [Header("Input")]
    public KeyCode takeKey = KeyCode.E;

    [Header("Pick range")]
    [Tooltip("How close the player must be to take items, in metres. Sets the radius of this object's trigger Sphere Collider. 0 = leave the collider exactly as it is.")]
    public float pickRadius = 0f;

    [Header("Dropped stations")]
    public bool destroyWhenEmpty;        // Setup() turns this on; leave OFF for hand-placed stations

    int collidersInside;             // the player may have several colliders
    bool PlayerInside => collidersInside > 0;

    Vector3 visualStartLocalPos;
    Camera cam;
    TMP_Text label;

    // Called right after Instantiate (before Start) by InventoryManager.DropOne.
    public void Setup(ItemData newItem, int newStock)
    {
        item = newItem;
        stock = Mathf.Max(0, newStock);
        destroyWhenEmpty = true;

        ApplyPickRadius(true);
        BuildModel();
        FitLabelToModel();
        Refresh();
    }

    // Builds the big display model from the item's worldPrefab, at the item's own scale.
    void BuildModel()
    {
        if (visual == null || item == null) return;

        if (item.worldPrefab == null)
        {
            Debug.LogWarning($"{name}: {item.itemName} has no World Prefab, so this station has no model.", this);
            return;
        }

        foreach (Transform child in visual)
        {
            child.gameObject.SetActive(false);   // gone at once for bounds checks; Destroy takes effect at frame end
            Destroy(child.gameObject);
        }

        GameObject model = Instantiate(item.worldPrefab, visual);   // keeps the prefab's own scale
        model.transform.localPosition = item.worldOffset;
        model.transform.localRotation = Quaternion.Euler(item.worldRotation);
        model.transform.localScale *= item.worldScale;

        // The display model must not be pickable or solid.
        // Interactable is the base class of the pickup script, so this works whatever it is called.
        foreach (var c in model.GetComponentsInChildren<Collider>()) Destroy(c);
        foreach (var p in model.GetComponentsInChildren<Interactable>()) Destroy(p);
    }

    // Makes the trigger's reach equal pickRadius in metres, whatever the object's scale.
    // Editing Pick Radius in the Inspector (also in Play mode) updates the collider at once.
    void ApplyPickRadius(bool createCollider)
    {
        if (pickRadius <= 0f) return;

        SphereCollider sphere = GetComponent<SphereCollider>();
        if (sphere == null)
        {
            if (!createCollider) return;

            if (GetComponent<Collider>() != null)
            {
                Debug.LogWarning($"{name}: Pick Radius needs a Sphere Collider, but this object has another kind of collider.", this);
                return;
            }

            sphere = gameObject.AddComponent<SphereCollider>();
            sphere.isTrigger = true;
            sphere.center = Vector3.up * 0.5f;
        }

        Vector3 s = transform.lossyScale;
        float scale = Mathf.Max(s.x, s.z);
        if (scale > 0f) sphere.radius = pickRadius / scale;
    }

    void OnValidate()
    {
        ApplyPickRadius(false);
    }

    // Right-click the "Item Station (Script)" header > "Rebuild Model": re-applies the item's World Prefab,
    // Offset, Rotation and Scale to a dropped station after you change them in Play mode.
    // Stations with a hand-built model are left alone.
    [ContextMenu("Rebuild Model")]
    void RebuildModel()
    {
        if (!destroyWhenEmpty)
        {
            Debug.LogWarning($"{name}: Rebuild Model only works on dropped stations; this one has a hand-built model.", this);
            return;
        }

        BuildModel();
        FitLabelToModel();
        Refresh();
    }

    // Puts the label anchor just above the top of the model, so the label stays close to it
    // whatever the model's size or World Scale. Only used when autoFitLabel is on.
    void FitLabelToModel()
    {
        if (!autoFitLabel || labelAnchor == null || visual == null) return;

        Renderer[] renderers = visual.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        // The model bobs up by bobHeight, so leave room for that plus the gap.
        Vector3 p = labelAnchor.position;
        p.y = bounds.max.y + bobHeight + labelGap;
        labelAnchor.position = p;
    }

    void OnEnable()
    {
        if (!all.Contains(this)) all.Add(this);
    }

    void OnDisable()
    {
        all.Remove(this);
    }

    // How far this station's trigger reaches on the ground (used to keep drops from overlapping).
    public float Footprint => FootprintOf(this);

    // Works on a prefab asset too, which is why it reads the sphere radius instead of bounds.
    public static float FootprintOf(ItemStation station)
    {
        var sphere = station.GetComponent<SphereCollider>();
        if (sphere != null)
        {
            Vector3 s = station.transform.lossyScale;
            return sphere.radius * Mathf.Max(s.x, s.z);
        }

        var col = station.GetComponent<Collider>();
        if (col != null && col.enabled && col.gameObject.scene.IsValid())
            return Mathf.Max(col.bounds.extents.x, col.bounds.extents.z);

        return 1.5f;   // no trigger found: a safe default
    }

    void Start()
    {
        cam = Camera.main;
        if (cam == null)
            Debug.LogWarning("No camera tagged MainCamera; the station label will not show.", this);

        ApplyPickRadius(true);

        if (inventory == null)
            inventory = FindFirstObjectByType<InventoryManager>();
        if (inventory == null)
            Debug.LogWarning("No InventoryManager found; this station cannot give items.", this);

        // A hand-placed station with an empty Visual builds its model from the item.
        // One that already has a hand-built model inside Visual keeps it.
        if (visual != null && visual.childCount == 0)
            BuildModel();

        FitLabelToModel();

        if (visual != null) visualStartLocalPos = visual.localPosition;
        stock = Mathf.Max(0, stock);

        if (WorldLabelLayer.Instance != null)
            label = WorldLabelLayer.Instance.Create($"{name} label");
        else
            Debug.LogWarning("No WorldLabelLayer in the scene; the station label is disabled.", this);

        Refresh();
    }

    void OnDestroy()
    {
        if (label != null) Destroy(label.gameObject);
    }

    void Update()
    {
        if (stock <= 0) return;

        if (visual != null)
        {
            visual.Rotate(Vector3.up, spinSpeed * Time.deltaTime, Space.World);

            Vector3 p = visualStartLocalPos;
            p.y += Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            visual.localPosition = p;
        }

        UpdateLabelPosition();

        // UIManager.IsPlaying: no taking items while the menu or inventory is open.
        if (PlayerInside && UIManager.IsPlaying && Input.GetKeyDown(takeKey))
            TryTake();
    }

    void UpdateLabelPosition()
    {
        if (label == null || cam == null) return;

        Vector3 worldPos = labelAnchor != null
            ? labelAnchor.position
            : transform.position + Vector3.up * 2f;

        Vector3 screen = cam.WorldToScreenPoint(worldPos);

        bool inFront = screen.z > 0f;   // behind the camera would draw a mirrored label
        bool onScreen = screen.x >= 0f && screen.x <= Screen.width
                     && screen.y >= 0f && screen.y <= Screen.height;
        bool near = (cam.transform.position - worldPos).sqrMagnitude
                    <= labelMaxDistance * labelMaxDistance;

        bool visible = inFront && onScreen && near;

        if (label.gameObject.activeSelf != visible)
            label.gameObject.SetActive(visible);

        if (visible)
            label.rectTransform.position = screen;   // overlay canvas: position is in screen pixels
    }

    void TryTake()
    {
        if (stock <= 0 || item == null) return;

        if (inventory == null)
        {
            Debug.LogWarning($"{name}: no InventoryManager, nothing taken.", this);
            return;
        }

        // Spend stock only if the inventory actually accepted the item.
        // (The full notice is shown by InventoryNotice, so no Console line per key press.)
        if (!inventory.Add(item)) return;

        stock = Mathf.Max(0, stock - 1);
        Debug.Log($"{name}: took 1 {item.itemName}, {stock} left.");
        Refresh();

        if (stock <= 0 && destroyWhenEmpty)
            Destroy(gameObject);   // only dropped stations; OnDestroy removes the label
    }

    public void Restock(int amount)
    {
        stock = Mathf.Max(0, stock + amount);
        Refresh();
    }

    bool IsPlayer(Collider other)
    {
        return other.transform.root.CompareTag(playerTag);
    }

    void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other)) return;

        collidersInside++;
        if (collidersInside == 1)
            Debug.Log($"{name}: player entered the station area.");
        Refresh();
    }

    void OnTriggerExit(Collider other)
    {
        if (!IsPlayer(other)) return;

        collidersInside = Mathf.Max(0, collidersInside - 1);
        Refresh();
    }

    // Updates the text and hides everything at zero stock.
    // Whether the label is on screen is decided every frame in UpdateLabelPosition.
    void Refresh()
    {
        bool available = stock > 0;

        if (visual != null) visual.gameObject.SetActive(available);

        if (label == null) return;

        if (!available)
        {
            label.gameObject.SetActive(false);
            return;
        }

        string itemName = item != null ? item.itemName : "Item";
        label.text = $"{itemName} x{stock}";
        if (PlayerInside)
            label.text += $"\n[{takeKey}] Take";
    }

#if UNITY_EDITOR
    // Right-click the "Item Station (Script)" header in the Inspector > "Match World Scale To This Model".
    // Sets item.worldScale so a dropped station shows its model at the same size as THIS station does.
    [ContextMenu("Match World Scale To This Model")]
    void MatchWorldScaleToThisModel()
    {
        if (item == null || item.worldPrefab == null || visual == null)
        {
            Debug.LogWarning($"{name}: needs an Item with a World Prefab, and a Visual.", this);
            return;
        }

        Renderer shown = visual.GetComponentInChildren<Renderer>(true);
        Renderer natural = item.worldPrefab.GetComponentInChildren<Renderer>(true);
        if (shown == null || natural == null)
        {
            Debug.LogWarning($"{name}: no renderer found in this station's model or in the World Prefab.", this);
            return;
        }

        float shownScale = shown.transform.lossyScale.x;
        float naturalScale = natural.transform.lossyScale.x;
        if (naturalScale <= 0f) return;

        item.worldScale = shownScale / naturalScale;
        UnityEditor.EditorUtility.SetDirty(item);
        Debug.Log($"{item.itemName}: World Scale set to {item.worldScale:F2} " +
                  $"(this model renders at {shownScale:F2}, the World Prefab at {naturalScale:F2}).", item);
    }
#endif
}