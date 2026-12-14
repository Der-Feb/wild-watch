using UnityEngine;

[CreateAssetMenu(menuName = "Wild Watch/Item", fileName = "NewItem")]
public class ItemData : ScriptableObject
{
    public string itemName = "Item";
    public Sprite icon;               // used by the inventory UI

    [Header("In the world (shown by every ItemStation)")]
    public GameObject worldPrefab;    // the BIG display model; no colliders or scripts needed
    [Tooltip("Multiplies the display model's own scale when it is shown in a station.")]
    public float worldScale = 1f;

    [Tooltip("Moves the display model inside the station (local units). Keep X and Z at 0 so it spins in place; use Y to raise or lower it.")]
    public Vector3 worldOffset = Vector3.zero;

    [Tooltip("Rotates the display model inside the station (degrees), for example to tilt a gun. The station still spins it around the vertical axis.")]
    public Vector3 worldRotation = Vector3.zero;

    [Header("Role")]
    [Tooltip("Turn OFF for pure supplies that only feed other items (bullets, arrows).")]
    public bool equippable = true;

    [Tooltip("What using this item consumes: gun -> Bullet, bow -> Arrow, throwing stone -> the Stone itself. Empty = consumes nothing (melee).")]
    public ItemData consumes;

    public bool CanEquip => equippable;
    public bool NeedsSupply => consumes != null;
}