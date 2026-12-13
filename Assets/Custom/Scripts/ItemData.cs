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

    [Header("Role")]
    [Tooltip("Turn OFF for pure supplies that only feed other items (bullets, arrows).")]
    public bool equippable = true;

    [Tooltip("What using this item consumes: gun -> Bullet, bow -> Arrow, throwing stone -> the Stone itself. Empty = consumes nothing (melee).")]
    public ItemData consumes;

    public bool CanEquip => equippable;
    public bool NeedsSupply => consumes != null;
}