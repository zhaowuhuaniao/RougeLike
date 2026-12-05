namespace Rougelike.Model
{
    /// <summary>
    /// 角色基础属性的字段标识。新增属性时只扩展这里与
    /// <see cref="CharacterStats"/>，Modifier 管线无需改动。
    /// 注意：角色没有“攻击力”。攻击属于武器（武器基础攻击 + 局外/装备加成），
    /// 因此这里不再有 Attack，避免把武器数值重新塞回角色属性。
    /// </summary>
    public enum CharacterStat
    {
        MaxHp,
        Defense,
        Move,
        BodyLength,
        SegmentHp
    }
}
