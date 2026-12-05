namespace Rougelike.Model
{
    /// <summary>
    /// 角色基础属性的字段标识。新增属性时只扩展这里与
    /// <see cref="CharacterStats"/>，Modifier 管线无需改动。
    /// </summary>
    public enum CharacterStat
    {
        MaxHp,
        Attack,
        Defense,
        Move,
        BodyLength,
        SegmentHp
    }
}
