using System;
using System.Collections.Generic;   // [修改] 加字典缓存，避免每次按键都 Resources.LoadAll 一遍
using UnityEngine;
using System.IO;
// [修改] 删掉了 using UnityEditor.Overlays; / using UnityEditor.U2D.Tooling.Analyzer;
//        运行时脚本引用编辑器命名空间，打 Player 包会编译失败（编辑器里却能过，很坑）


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
            // [修改] 先 new 一个元素。new SaveDates[N] 只分配数组，元素是 null，
            //        之前直接在 null 上赋 .id，每次退出 Play 都空引用（日志里 bag.cs:170）
            saveDatebag.saveDates[i] = new SaveDates();

            // [修改] 这里要判"格子里有没有物品"，不是"格子对象是否为 null"（ItemSlot 永远不为 null）
            ItemSlot slot = GetSlot(i);
            if (slot != null && !slot.IsEmpty)
            {
                saveDatebag.saveDates[i].id = slot.item.id;
                saveDatebag.saveDates[i].count = slot.count;   // [修改] count 之前从来没被存过
            }
        }

        string json = JsonUtility.ToJson(saveDatebag, true);
        // [修改] 用 Path.Combine 拼路径，跨平台更稳
        string path = Path.Combine(Application.persistentDataPath, "bag_save.json");

        // [修改] 包一层 try/catch，磁盘写失败时至少能在 Console 看到原因，而不是静默崩
        try
        {
            File.WriteAllText(path, json);
            Debug.Log("存档位置" + path);
        }
        catch (Exception e)
        {
            Debug.LogError("存档写入失败：" + e.Message);
        }
    }

    // [修改] 缓存 id -> ItemDate，只加载一次
    private Dictionary<int, ItemDate> itemCache;

    private ItemDate FindItem(int id) 
    {
        if (itemCache == null)
        {
            itemCache = new Dictionary<int, ItemDate>();
            // [修改] 物品已经挪到 Assets/Resources/Itemlist，所以这里能读到了
            ItemDate[] allitems = Resources.LoadAll<ItemDate>("Itemlist");
            if (allitems == null || allitems.Length == 0)
            {
                Debug.LogError("在 Assets/Resources/Itemlist 下没找到任何 ItemDate，请检查目录位置");
            }
            else
            {
                foreach (var item in allitems)
                    if (item != null && !itemCache.ContainsKey(item.id))
                        itemCache[item.id] = item;
            }
        }

        return itemCache.TryGetValue(id, out ItemDate found) ? found : null;
    }

    public void Loadbag()
    {
        // [修改] 用 Path.Combine；局部变量改名为 savePath
        //        （原来的局部变量叫 Path，会遮蔽 System.IO.Path 类，Path.Combine 就编译不过了）
        string savePath = Path.Combine(Application.persistentDataPath, "bag_save.json");

        if (!System.IO.File.Exists(savePath)) 
        {
            Debug.Log("未检测背包存档");
            // [修改] 没有存档时直接返回，不再 ClearAll()
            //        —— 否则 Inspector 里预置的初始物品会被清掉（题目要求进 Play 就能看到背包内容）
            return;
        }

        string json=System.IO.File.ReadAllText(savePath);
        SaveDatebag saveDatebag=JsonUtility.FromJson<SaveDatebag>(json);
        if (saveDatebag == null || saveDatebag.saveDates == null)
        {
            Debug.Log("文件已损坏");
            return;

        }
        ClearAll();

        // [修改] 存档格数可能和当前 SlotCount 不一致（改过 SlotCount / 旧版本存档），取小的那个，避免越界
        int count = Mathf.Min(SlotCount, saveDatebag.saveDates.Length);
        for (int i = 0; i < count; i++)
        {
            SaveDates date = saveDatebag.saveDates[i];
            if (date == null || date.id == 0) continue;   // [修改] 空格子跳过，ClearAll() 已经清过了

            ItemDate item = FindItem(date.id);
            if (item == null)
            {
                // [修改] 物品被删掉/改 id 时不崩，跳过并警告
                Debug.LogWarning("存档里的物品 id=" + date.id + " 找不到对应 ItemDate，已跳过");
                continue;
            }

            // [修改] 复用格子对象、只改字段。
            //        之前这里写 slots[i] = new ItemSlot() / slots[i] = null，
            //        置 null 会让之后的 AddItem、GetItemCount、HasEmptySlot 全部空引用
            if (slots[i] == null) slots[i] = new ItemSlot();
            slots[i].item = item;
            slots[i].count = Mathf.Max(1, date.count);
        }

        Debug.Log("背包存档已读取");
        OnInventoryChanged?.Invoke();
    }
    public void Start()
    {
        Loadbag();
        

    }
    public void Update()
    {
        if (Input.GetKeyUp(KeyCode.T)) 
        {
            // [修改] 把 AddItem 的返回值打印出来。
            //        之前无论成功失败都会打印"已添加"，看起来成功、实际一个都没加
            bool ok = true;
            ok &= AddItem(FindItem(1), 3);
            ok &= AddItem(FindItem(2), 2);
            ok &= AddItem(FindItem(3), 1);
            ok &= AddItem(FindItem(4), 1);
            ok &= AddItem(FindItem(5), 1);
            ok &= AddItem(FindItem(6), 1);
            ok &= AddItem(FindItem(7), 1);
            ok &= AddItem(FindItem(8), 1);
            // [修改] AddItem 内部已经会发 OnInventoryChanged，这里不需要再手工 Invoke 一次
            Debug.Log(ok ? "已添加（1~8 号物品）" : "添加失败：物品没找到，或背包已满");
        }
    }
    public void OnApplicationQuit()
    {
       Savebag();
    }

}
