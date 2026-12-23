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

    public ItemStack Copy() => new(Id, Count);
}

/// <summary>
/// The farmer's backpack. The first <see cref="HotbarSize"/> slots are the hotbar along the bottom
/// of the screen; the rest are only seen when the backpack is open.
/// </summary>
public sealed class Inventory
{
    public const int Size = 36;
    public const int HotbarSize = 12;
    public const int ChestSize = 24;
    public const int MaxStack = 99;

    public ItemStack?[] Slots { get; private set; } = new ItemStack?[Size];

    /// <summary>The biggest the bag gets, with every Deep Pockets perk: six more rows.</summary>
    public const int MaxSize = Size + 6 * HotbarSize;

    /// <summary>Makes the bag hold n slots (between its first size and the most), never fewer than now.</summary>
    public void Grow(int n)
    {
        n = Math.Clamp(n, Size, MaxSize);
        if (n <= Slots.Length) return;
        var bigger = new ItemStack?[n];
        Array.Copy(Slots, bigger, Slots.Length);
        Slots = bigger;
    }

    int _selected;

    /// <summary>The hotbar slot in hand. Wraps around the hotbar.</summary>
    public int Selected
    {
        get => _selected;
        set => _selected = ((value % HotbarSize) + HotbarSize) % HotbarSize;
    }

    public ItemStack? SelectedStack => Slots[Selected];

    public const string TorchId = "torch";

    /// <summary>
    /// The torch box: torches here are carried in the farmer's other hand, lit when it gets dark,
    /// so the hotbar stays free for tools. A one-slot array, so it works like any other slot.
    /// </summary>
    public ItemStack?[] TorchSlot { get; } = new ItemStack?[1];
    public ItemStack? Torch => TorchSlot[0];

    /// <summary>Adds items, filling existing stacks first (torches fill the torch box first). Returns how many did not fit.</summary>
    public int Add(string id, int count)
    {
        if (id == TorchId) count = AddTo(TorchSlot, id, count);
        return count == 0 ? 0 : AddTo(Slots, id, count);
    }

    public bool CanAdd(string id, int count)
    {
        if (id == TorchId)
        {
            int room = Torch == null ? ItemDb.Get(id).MaxStack : Math.Max(0, Torch.Def.MaxStack - Torch.Count);
            if (count <= room) return true;
            count -= room;
        }
        return CanAddTo(Slots, id, count);
    }

    public int Count(string id) => Slots.Where(s => s?.Id == id).Sum(s => s!.Count) + (id == TorchId ? Torch?.Count ?? 0 : 0);

    /// <summary>Moves torches from a bag slot into the torch slot, as many as fit. Returns how many moved.</summary>
    public int StowTorches(int slot)
    {
        var st = Slots[slot];
        if (st?.Id != TorchId) return 0;
        int left = AddTo(TorchSlot, TorchId, st.Count);
        int moved = st.Count - left;
        if (left == 0) Slots[slot] = null;
        else st.Count = left;
        return moved;
    }

    /// <summary>How many items match a recipe ingredient.</summary>
    public int Count(Need need) =>
        Slots.Where(s => s != null && need.Matches(s.Def)).Sum(s => s!.Count) + (Torch != null && need.Matches(Torch.Def) ? Torch.Count : 0);

    /// <summary>Removes items of a kind from anywhere in the bag. Fails without change if there are too few.</summary>
    public bool Remove(string id, int count) => Remove(new Need(id, count));

    /// <summary>A creative world's bag: what's used up is never taken out of it.</summary>
    public bool Endless { get; set; }

    public bool Remove(Need need)
    {
        if (Endless) return true;
        if (Count(need) < need.Count) return false;
        int left = need.Count;
        for (int i = Slots.Length - 1; i >= 0 && left > 0; i--)
        {
            var s = Slots[i];
            if (s == null || !need.Matches(s.Def)) continue;
            int take = Math.Min(left, s.Count);
            s.Count -= take;
            left -= take;
            if (s.Count == 0) Slots[i] = null;
        }
        // The torch slot gives up its torches last.
        if (left > 0 && Torch != null && need.Matches(Torch.Def))
        {
            Torch.Count -= left;
            if (Torch.Count <= 0) TorchSlot[0] = null;
        }
        return true;
    }

    /// <summary>Removes items of a kind, the cheapest first: nobody hands over their best fish if a perch will do. Fails without change if there are too few.</summary>
    public bool RemoveCheapest(Need need)
    {
        if (!need.IsTag) return Remove(need);
        if (Endless) return true;
        if (Count(need) < need.Count) return false;
        int left = need.Count;
        foreach (var id in Slots.Where(s => s != null && need.Matches(s.Def)).Select(s => s!.Def).DistinctBy(d => d.Id).OrderBy(d => d.SellPrice).Select(d => d.Id).ToList())
        {
            int take = Math.Min(left, Count(id));
            Remove(id, take);
            left -= take;
            if (left == 0) break;
        }
        return true;
    }

    public void RemoveFromSlot(int slot, int count)
    {
        if (Endless) return;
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

    // ───────── Helpers shared with chests ─────────

    public static int AddTo(ItemStack?[] slots, string id, int count)
    {
        var def = ItemDb.Get(id);
        int left = count;

        for (int i = 0; i < slots.Length && left > 0; i++)
        {
            var s = slots[i];
            if (s == null || s.Id != id || s.Count >= def.MaxStack) continue;
            int take = Math.Min(left, def.MaxStack - s.Count);
            s.Count += take;
            left -= take;
        }

        for (int i = 0; i < slots.Length && left > 0; i++)
        {
            if (slots[i] != null) continue;
            int take = Math.Min(left, def.MaxStack);
            slots[i] = new ItemStack(id, take);
            left -= take;
        }

        return left;
    }

    public static bool CanAddTo(ItemStack?[] slots, string id, int count)
    {
        var def = ItemDb.Get(id);
        int room = 0;
        foreach (var s in slots)
        {
            if (s == null) room += def.MaxStack;
            else if (s.Id == id) room += def.MaxStack - s.Count;
            if (room >= count) return true;
        }
        return room >= count;
    }

    /// <summary>
    /// Moves the stack in slot <paramref name="from"/> of one list into slot <paramref name="to"/> of another:
    /// merges matching stacks, otherwise swaps. Used for dragging in the backpack and chests.
    /// </summary>
    public static void Move(ItemStack?[] fromSlots, int from, ItemStack?[] toSlots, int to)
    {
        if (ReferenceEquals(fromSlots, toSlots) && from == to) return;
        var a = fromSlots[from];
        var b = toSlots[to];
        if (a == null) return;
        if (b != null && b.Id == a.Id && b.Count < b.Def.MaxStack)
        {
            int take = Math.Min(a.Count, b.Def.MaxStack - b.Count);
            b.Count += take;
            a.Count -= take;
            if (a.Count <= 0) fromSlots[from] = null;
            return;
        }
        fromSlots[from] = b;
        toSlots[to] = a;
    }

    /// <summary>Moves a whole stack to the other list (shift-click), filling stacks first. Returns true if any moved.</summary>
    public static bool Transfer(ItemStack?[] fromSlots, int from, ItemStack?[] toSlots)
    {
        var a = fromSlots[from];
        if (a == null) return false;
        int left = AddTo(toSlots, a.Id, a.Count);
        if (left == a.Count) return false;
        if (left == 0) fromSlots[from] = null;
        else a.Count = left;
        return true;
    }
}
