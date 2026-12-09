namespace Highmeadow.Core;

public sealed class ItemStack
{
    public string Id { get; set; } = "";
    public int Count { get; set; }

    public ItemStack() { }

    public ItemStack(string id, int count)
    {
        Id = id;
        Count = count;
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public ItemDef Def => ItemDb.Get(Id);
}

/// <summary>The farmer's bag: a single row of slots that doubles as the hotbar.</summary>
public sealed class Inventory
{
    public const int Size = 12;
    public const int MaxStack = 99;

    public ItemStack?[] Slots { get; } = new ItemStack?[Size];

    int _selected;

    public int Selected
    {
        get => _selected;
        set => _selected = ((value % Size) + Size) % Size;
    }

    public ItemStack? SelectedStack => Slots[Selected];

    /// <summary>Adds items, filling existing stacks first. Returns how many did not fit.</summary>
    public int Add(string id, int count)
    {
        var def = ItemDb.Get(id);
        int left = count;

        for (int i = 0; i < Size && left > 0; i++)
        {
            var s = Slots[i];
            if (s == null || s.Id != id || s.Count >= def.MaxStack) continue;
            int take = Math.Min(left, def.MaxStack - s.Count);
            s.Count += take;
            left -= take;
        }

        for (int i = 0; i < Size && left > 0; i++)
        {
            if (Slots[i] != null) continue;
            int take = Math.Min(left, def.MaxStack);
            Slots[i] = new ItemStack(id, take);
            left -= take;
        }

        return left;
    }

    public bool CanAdd(string id, int count)
    {
        var def = ItemDb.Get(id);
        int room = 0;
        foreach (var s in Slots)
        {
            if (s == null) room += def.MaxStack;
            else if (s.Id == id) room += def.MaxStack - s.Count;
            if (room >= count) return true;
        }
        return room >= count;
    }

    public int Count(string id) => Slots.Where(s => s?.Id == id).Sum(s => s!.Count);

    /// <summary>Removes items of a kind from anywhere in the bag. Fails without change if there are too few.</summary>
    public bool Remove(string id, int count)
    {
        if (Count(id) < count) return false;
        int left = count;
        for (int i = Size - 1; i >= 0 && left > 0; i--)
        {
            var s = Slots[i];
            if (s == null || s.Id != id) continue;
            int take = Math.Min(left, s.Count);
            s.Count -= take;
            left -= take;
            if (s.Count == 0) Slots[i] = null;
        }
        return true;
    }

    public void RemoveFromSlot(int slot, int count)
    {
        var s = Slots[slot];
        if (s == null) return;
        s.Count -= count;
        if (s.Count <= 0) Slots[slot] = null;
    }

    public void Swap(int a, int b) => (Slots[a], Slots[b]) = (Slots[b], Slots[a]);

    public void Clear()
    {
        Array.Clear(Slots);
        Selected = 0;
    }
}
