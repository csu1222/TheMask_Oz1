using System.Collections.Generic;
using UnityEngine;

public class Inventory : MonoBehaviour
{
    // 어디서나 접근 가능한 싱글톤 인스턴스
    public static Inventory Instance { get; private set; }

    public delegate void OnInventoryChanged();
    public OnInventoryChanged onInventoryChanged;

    public List<ItemData> items = new List<ItemData>();
    
    [SerializeField] private int maxSpace = 20; // 인벤토리 최대 슬롯 수

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // 아이템 추가 함수
    public bool AddItem(ItemData item)
    {
        if (items.Count >= maxSpace)
        {
            Debug.Log("인벤토리가 가득 찼습니다!");
            return false;
        }

        items.Add(item);

        onInventoryChanged?.Invoke();
        return true;
    }

    public void RemoveItem(ItemData item)
    {
        if (items.Contains(item))
        {
            items.Remove(item);
            onInventoryChanged?.Invoke();
        }
    }
}