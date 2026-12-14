using UnityEngine;

// Put this on Managers. It creates item stations from code:  Spawn(item, count, position).
// Everything specific to an item (name, display model, model scale) comes from its ItemData.
// Everything generic (trigger size, label height) is set here once.
public class StationSpawner : MonoBehaviour
{
    public static StationSpawner Instance { get; private set; }

    [Header("Optional")]
    [Tooltip("Leave empty: the station is built in code. Assign a prefab only if you want hand-made visuals (particles, a base...).")]
    public ItemStation stationPrefab;

    [Header("Defaults for stations built in code")]
    public float triggerRadius = 1.2f;   // how close the player must be to take items
    public float visualHeight = 1f;      // height of the spinning model above the ground
    public float labelHeight = 2.5f;     // height of the count label's anchor

    // How far a new station's trigger reaches; used to keep drops from overlapping other stations.
    public float Footprint => stationPrefab != null ? ItemStation.FootprintOf(stationPrefab) : triggerRadius;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Creates a station holding `count` of `item`. Dropped stations remove themselves when empty.
    public ItemStation Spawn(ItemData item, int count, Vector3 position, bool destroyWhenEmpty = true)
    {
        if (item == null || count <= 0) return null;

        ItemStation station;

        if (stationPrefab != null)
        {
            station = Instantiate(stationPrefab, position, Quaternion.identity);
        }
        else
        {
            var root = new GameObject($"{item.itemName} station");
            root.transform.position = position;

            var trigger = root.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = triggerRadius;
            trigger.center = new Vector3(0f, 0.5f, 0f);

            Transform visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            visual.localPosition = Vector3.up * visualHeight;

            Transform anchor = new GameObject("LabelAnchor").transform;
            anchor.SetParent(root.transform, false);
            anchor.localPosition = Vector3.up * labelHeight;

            // Fields are set right after AddComponent, before ItemStation.Start runs.
            station = root.AddComponent<ItemStation>();
            station.visual = visual;
            station.labelAnchor = anchor;
            station.pickRadius = triggerRadius;   // one source for the pick range
        }

        station.autoFitLabel = true;   // the label sits just above the model, whatever its size
        station.Setup(item, count);
        station.destroyWhenEmpty = destroyWhenEmpty;   // Setup turns it on; this lets callers turn it off
        return station;
    }
}