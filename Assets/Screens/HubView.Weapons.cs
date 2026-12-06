using System.Collections.Generic;
using Rougelike.Model;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// HubView 的武器选择部分：把三张卡的创建、高亮与命中接口收在一起。
    /// 主文件只保留房间布局；这里的方法都只转发给 HubWeaponCards，不读鼠标、不改存档。
    /// </summary>
    public sealed partial class HubView
    {
        /// <summary>当前高亮的武器 id；没有卡片时为 null。</summary>
        public string SelectedWeaponId => _weaponCards != null ? _weaponCards.SelectedWeaponId : null;

        /// <summary>当前显示的武器卡数量。</summary>
        public int WeaponCount => _weaponCards != null ? _weaponCards.Count : 0;

        /// <summary>
        /// 填入三张武器卡（顺序由 Game 层决定）并按 selectedWeaponId 高亮。
        /// 卡片文案来自 WeaponDef.NameKey / DescKey，HubView 不写死武器名称或描述。
        /// </summary>
        public void SetWeapons(IReadOnlyList<WeaponDef> weapons, string selectedWeaponId)
        {
            _weaponCards?.SetWeapons(weapons, selectedWeaponId);
        }

        /// <summary>只切换高亮，供点击卡片或调试 select_weapon 后刷新 Hub。</summary>
        public void SetSelectedWeapon(string weaponId)
        {
            _weaponCards?.SetSelectedWeapon(weaponId);
        }

        /// <summary>第 index 张武器卡中心的世界坐标，供 --shot 模拟点击。</summary>
        public Vector3 WeaponCardWorld(int index) =>
            _weaponCards != null ? _weaponCards.CardWorld(index) : transform.position;

        /// <summary>第 index 张卡片的武器 id；越界返回 null。</summary>
        public string WeaponCardId(int index) =>
            _weaponCards != null ? _weaponCards.CardId(index) : null;

        /// <summary>第 index 张卡片显示的“名称 | 描述”，供 --shot 日志确认文案非空。</summary>
        public string WeaponCardText(int index) =>
            _weaponCards != null ? _weaponCards.CardText(index) : string.Empty;

        /// <summary>卡片命中测试：返回武器 id；空白处/没有卡片时返回 null。</summary>
        public string HitTestWeapon(Vector3 world) =>
            _weaponCards != null ? _weaponCards.HitTest(world) : null;
    }
}
