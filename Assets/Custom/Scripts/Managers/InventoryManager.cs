using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    [Header("Limits")]
    public int capacity = 12;        // every unit counts as one: 12 bullets fill 12 slots

    [Header("Dropping")]
    public Transform dropPoint;            // the Player (or a child of it); its forward is the drop direction
    public float dropDistance = 2.5f;      // raised automatically if smaller than the new station's trigger + 1
    public float mergeRange = 25f;         // a station that still has stock for the same item this close takes the unit
    public LayerMask groundMask;           // your `ground` layer; Nothing = skip the ground check
    public LayerMask obstacleMask;         // trees, rocks, buildings (NOT the ground); Nothing = skip the check
    public float clearanceRadius = 0.5f;   // how much free space a dropped station needs

    readonly List<ItemData> items = new List<ItemData>();

    public IReadOnlyList<ItemData> Items => items;
    public int Count => items.Count;
    public bool IsFull => items.Count >= capacity;

    // The inventory UI subscribes to this.
    public event Action OnChanged;
    // Short player-facing messages ("Inventory full"). InventoryNotice subscribes to this.
    public event Action<string> OnNotice;

    public int GetCount(ItemData item)
    {
        int n = 0;
        for (int i = 0; i < items.Count; i++)
            if (items[i] == item) n++;
        return n;
    }

    public bool Add(ItemData item)
    {
        if (item == null) return false;

        if (IsFull)
        {
            OnNotice?.Invoke("Inventory full");
            return false;
        }

        items.Add(item);
        OnChanged?.Invoke();
        Debug.Log($"Picked up {item.itemName} ({items.Count}/{capacity})");
        return true;
    }

    public bool Remove(ItemData item)
    {
        if (item == null || !items.Remove(item)) return false;
        OnChanged?.Invoke();
        return true;
    }

    // Using an item: if (item.consumes != null && !inventory.Remove(item.consumes)) return;  -> never goes negative.

    // The Drop button on an inventory row: exactly one unit per click.
    public void DropOne(ItemData item)
    {
        if (item == null || GetCount(item) == 0) return;

        if (dropPoint == null)
        {
            Debug.LogWarning("InventoryManager: assign Drop Point (the Player) to allow dropping.", this);
            OnNotice?.Invoke("Can't drop here");
            return;
        }

        // 1. A station for this item that still has stock takes the unit.
        //    A station that ran out is gone for this purpose, so the drop below creates a new one.
        ItemStation target = FindStationFor(item);
        if (target != null)
        {
            items.Remove(item);
            target.Restock(1);
            Debug.Log($"Dropped {item.itemName} into {target.name}");
            OnNotice?.Invoke($"Added to the {item.itemName} station");
            OnChanged?.Invoke();
            return;
        }

        // 2. Otherwise the spawner creates a new station at a valid spot.
        StationSpawner spawner = StationSpawner.Instance;
        if (spawner == null)
        {
            Debug.LogWarning("InventoryManager: add a StationSpawner (for example on Managers) to allow creating dropped stations.", this);
            OnNotice?.Invoke("Can't drop here");
            return;
        }

        if (!TryFindDropSpot(spawner.Footprint, out Vector3 spot))
        {
            OnNotice?.Invoke("Can't drop here");   // the item stays in the inventory
            return;
        }

        items.Remove(item);
        spawner.Spawn(item, 1, spot);

        Debug.Log($"Dropped {item.itemName} as a new station");
        OnNotice?.Invoke($"Dropped {item.itemName}");
        OnChanged?.Invoke();
    }

    ItemStation FindStationFor(ItemData item)
    {
        ItemStation best = null;
        float bestSqr = mergeRange * mergeRange;
        Vector3 p = dropPoint.position;

        foreach (ItemStation s in ItemStation.All)
        {
            if (s == null || s.item != item || s.stock <= 0) continue;

            float d = (s.transform.position - p).sqrMagnitude;
            if (d <= bestSqr)
            {
                best = s;
                bestSqr = d;
            }
        }
        return best;
    }

    // Tries front, left, right, behind. Never drops at the player's feet.
    bool TryFindDropSpot(float footprint, out Vector3 spot)
    {
        float distance = Mathf.Max(dropDistance, footprint + 1f);   // never inside the new trigger

        Vector3[] directions =
        {
            dropPoint.forward, -dropPoint.right, dropPoint.right, -dropPoint.forward
        };

        foreach (Vector3 dir in directions)
        {
            Vector3 candidate = dropPoint.position + dir * distance;
            if (IsValidSpot(candidate, footprint, out spot))
                return true;
        }

        spot = default;
        return false;
    }

    bool IsValidSpot(Vector3 candidate, float footprint, out Vector3 spot)
    {
        spot = candidate;

        // Ground below, and sit on it.
        if (groundMask.value != 0)
        {
            if (!Physics.Raycast(candidate + Vector3.up * 3f, Vector3.down, out RaycastHit hit, 10f,
                                 groundMask, QueryTriggerInteraction.Ignore))
                return false;

            spot = hit.point;
        }

        // Nothing solid in the way.
        if (obstacleMask.value != 0 &&
            Physics.CheckSphere(spot + Vector3.up * (clearanceRadius + 0.1f), clearanceRadius,
                                obstacleMask, QueryTriggerInteraction.Ignore))
            return false;

        // Not on top of another station that is still in use (empty ones are invisible and inert).
        foreach (ItemStation s in ItemStation.All)
        {
            if (s == null || s.stock <= 0) continue;

            float min = s.Footprint + footprint;
            if ((s.transform.position - spot).sqrMagnitude < min * min)
                return false;
        }

        return true;
    }
}