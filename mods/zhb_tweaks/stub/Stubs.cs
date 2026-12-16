// 编译期桩：成员形状必须与 UpperDistrict.Native.Core 真实类型一致（只列我们要调用的成员）。
namespace UpperDistrict.Native.Core;

public sealed class LootProbabilityEntry
{
    public string ItemId { get; }

    public int Tickets { get; }

    public LootProbabilityEntry(string id, int tickets)
    {
        ItemId = id;
        Tickets = tickets;
    }
}

public sealed class LootProbabilityPool
{
    public const int Scale = 1000000;

    public LootProbabilityPool(params LootProbabilityEntry[] entries)
    {
    }
}
