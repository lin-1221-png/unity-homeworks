using System;
using UnityEditor.Overlays;
using UnityEditor.U2D.Tooling.Analyzer;
using UnityEngine;
using System.IO;


public class bag : MonoBehaviour
{
    [Header("背包格子")]
    public int SlotCount = 35;

 
    public ItemSlot[] slots;

    public event Action OnInventoryChanged;

    void Awake() => init();
    public SaveDates Datesave;
    public SaveDatebag saveDatebag;



    public void init()
    {
        if (SlotCount < 0) SlotCount = 0;

        if (slots == null || slots.Length != SlotCount)
        {
            var old = slots;
            slots = new ItemSlot[SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = (old != null && i < old.Length && old[i] != null)
                    ? old[i]                      
                    : new ItemSlot();             
            }
        }
        else
        {
            for (int i = 0; i < slots.Length; i++)
                if (slots[i] == null) slots[i] = new ItemSlot();
        }
    }

    public int Count => slots != null ? slots.Length : 0;


    public ItemSlot GetSlot(int index)
        => (slots != null && index >= 0 && index < slots.Length) ? slots[index] : null;


    public int GetItemCount(ItemDate item)
    {
        if (item == null || slots == null) return 0;
        int total = 0;
        for (int i = 0; i < slots.Length; i++)
            if (!slots[i].IsEmpty && slots[i].item == item)
                total += slots[i].count;
        return total;
    }


    public bool HasEmptySlot
    {
        get
        {
            if (slots == null) return true;
            for (int i = 0; i < slots.Length; i++)
                if (slots[i].IsEmpty) return true;
            return false;
        }
    }

    public bool IsFull => !HasEmptySlot;


    public bool AddItem(ItemDate item, int count = 1)
    {
        if (item == null || count <= 0) return false;
        if (slots == null) init();

        int perSlot = item.canstack ? Mathf.Max(1, item.max) : 1;   
        int remaining = count;
        bool changed = false;


        if (item.canstack)
        {
            for (int i = 0; i < slots.Length && remaining > 0; i++)
            {
                var slot = slots[i];
                if (slot.IsEmpty || slot.item != item || slot.count >= perSlot) continue;

                int add = Mathf.Min(perSlot - slot.count, remaining);
                slot.count += add;
                remaining -= add;
                changed = true;
            }
        }

        for (int i = 0; i < slots.Length && remaining > 0; i++)
        {
            var slot = slots[i];
            if (!slot.IsEmpty) continue;

            int add = Mathf.Min(perSlot, remaining);
            slot.item = item;
            slot.count = add;
            remaining -= add;
            changed = true;
        }

        if (changed) OnInventoryChanged?.Invoke();
        return remaining <= 0;
    }

    public bool RemoveItem(ItemDate item, int count = 1)
    {
        if (item == null || count <= 0 || slots == null) return false;
        if (GetItemCount(item) < count) return false;

        int remaining = count;
        for (int i = slots.Length - 1; i >= 0 && remaining > 0; i--)
        {
            var slot = slots[i];
            if (slot.IsEmpty || slot.item != item) continue;

            int take = Mathf.Min(slot.count, remaining);
            slot.count -= take;
            remaining -= take;
            if (slot.count <= 0) { slot.item = null; slot.count = 0; }
        }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public bool RemoveAt(int index, int count = 1)
    {
        var slot = GetSlot(index);
        if (slot == null || slot.IsEmpty || count <= 0) return false;

        int take = Mathf.Min(slot.count, count);
        slot.count -= take;
        if (slot.count <= 0) { slot.item = null; slot.count = 0; }

        OnInventoryChanged?.Invoke();
        return true;
    }

    public void ClearAll()
    {
        if (slots == null) return;
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].item = null;
            slots[i].count = 0;
        }
        OnInventoryChanged?.Invoke();
    }
    public void Savebag() 
    {
        saveDatebag = new SaveDatebag();
        saveDatebag.saveDates = new SaveDates[SlotCount];
        for (int i = 0; i < SlotCount; i++) 
        {
            if (slots[i] != null)
            {
                saveDatebag.saveDates[i].id = slots[i].item.id;
                saveDatebag.saveDates[i].count= slots[i].count;
            }

        }
        string json = JsonUtility.ToJson(saveDatebag, true);
        string path = Application.persistentDataPath + "/bag_save.json";
        System.IO.File.WriteAllText(path, json);
        Debug.Log("存档位置" + path);
        
    }
    private ItemDate FindItem(int id) 
    {
        ItemDate[] allitems = Resources.LoadAll<ItemDate>("Itemlist");
        foreach (var item in allitems) 
        {
            if(item.id == id) 
                return item;
        }
        return null;
    }
    public void Loadbag()
    {
        string Path = Application.persistentDataPath + "/bag_save.json";
        if (!System.IO.File.Exists(Path)) 
        {
            Debug.Log("未检测背包存档");
            ClearAll();
            return;
        }
        string json=System.IO.File.ReadAllText(Path);
        SaveDatebag saveDatebag=JsonUtility.FromJson<SaveDatebag>(json);
        if (saveDatebag == null || saveDatebag.saveDates == null)
        {
            Debug.Log("文件已损坏");
            return;

        }
        ClearAll();
        for (int i = 0; i < SlotCount; i++)
        {
            SaveDates date =saveDatebag.saveDates[i];
            if (date != null&& date.id != 0) 
            {
                ItemDate item = FindItem(date.id);
                if (item != null)
                {
                    Debug.Log("找到了");
                    slots[i] = new ItemSlot();
                    slots[i].item=item;
                    slots[i].count = saveDatebag.saveDates[i].count;
                }

                
            }
            else
            {
                slots[i] = null;
            }
        }
        OnInventoryChanged?.Invoke();
    }
    //public void Start()
    //{
    //    Loadbag();
    //}
    //public void OnApplicationQuit()
    //{
    //    Savebag();
    //}

}
