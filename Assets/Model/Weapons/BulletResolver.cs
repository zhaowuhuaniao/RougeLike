using System;
using System.Collections.Generic;

namespace Rougelike.Model
{
    /// <summary>
    /// 子弹结算。玩家子弹在回合内即时结算（以约 500 格/秒 的速度横穿地图）；
    /// 敌人子弹是实体，每回合前进一格。支持三种子弹类型：
    /// projectile（命中即停 / 可穿透）、laser（贯穿一条线上的所有目标）、
    /// chain（跳向附近的目标）。
    /// </summary>
    public static class BulletResolver
    {
        /// <summary>沿四方向射出一条射线经过的格子；range 是最大格数，遇到墙即停止。</summary>
        public static List<Cell> Trace(Board board, Cell start, Direction direction, int range)
            => TraceVector(board, start, direction.Delta().X, direction.Delta().Y, range);

        /// <summary>
        /// 按任意方向向量采样出射线经过的格子：以 0.25 格步进，跳过起点、去重，
        /// 遇到墙停止，最多返回 range 格。角度由方向向量决定，不要求是四方向。
        /// </summary>
        public static List<Cell> TraceVector(Board board, Cell start, double dx, double dy, int range)
        {
            var cells = new List<Cell>();
            var length = Math.Sqrt(dx * dx + dy * dy);
            if (length <= 0) return cells;
            dx /= length;
            dy /= length;

            // 从格子中心出发，0.25 格的小步长让射线近似连续，避免沿轴向整格跳过目标。
            double x = start.X + 0.5;
            double y = start.Y + 0.5;
            var seen = new HashSet<Cell>();
            for (var step = 0; step < range * 4; step++)
            {
                x += dx * 0.25;
                y += dy * 0.25;
                var cell = new Cell((int)Math.Floor(x), (int)Math.Floor(y));
                // 起点与已采样过的格子不重复计入；枪口格不能算作命中。
                if (cell == start || !seen.Add(cell)) continue;
                if (board != null && board.IsWall(cell)) break;
                cells.Add(cell);
                if (cells.Count >= range) break;
            }
            return cells;
        }

        /// <summary>
        /// 沿某个角度发射一发子弹（单位：度，0 = 向右，90 = 向上）。
        /// damage 可选：玩家子弹传“玩家有效攻击”（武器基础攻击 + 局外/装备加成），
        /// 不传则回落到武器自己的 damage；敌人武器仍用 weapon.Damage。
        /// </summary>
        public static int FireVector(RunState run, Cell start, double angleDegrees, WeaponDef weapon,
            Action<Actor, int> onHit = null, int? damage = null)
        {
            var radians = angleDegrees * Math.PI / 180.0;
            var cells = TraceVector(run.Board, start, Math.Cos(radians), Math.Sin(radians), weapon.Range);
            return Resolve(run, cells, weapon, onHit, damage ?? weapon.Damage);
        }

        /// <summary>按四方向开火；内部把方向换算成角度后走 FireVector。</summary>
        public static int Fire(RunState run, Cell start, Direction direction, WeaponDef weapon,
            Action<Actor, int> onHit = null, int? damage = null)
            => FireVector(run, start, AngleOf(direction), weapon, onHit, damage);

        /// <summary>
        /// 创建一颗跨回合飞行的玩家子弹。角度先吸附到水平/垂直主轴（子弹按格前进），
        /// 伤害取传入值或武器基础值，射程与穿透原样带进子弹状态。
        /// </summary>
public static PlayerBullet Spawn(Cell start, double angleDegrees, WeaponDef weapon, int? damage = null)
        {
            var radians = angleDegrees * Math.PI / 180.0;
            var cos = Math.Cos(radians);
            var sin = Math.Sin(radians);
            int dx = 0, dy = 0;
            // 取绝对值较大的分量作为主轴：斜角射击在网格上也只能走四个方向。
            if (Math.Abs(cos) >= Math.Abs(sin)) dx = cos >= 0 ? 1 : -1;
            else dy = sin >= 0 ? 1 : -1;

            return new PlayerBullet
            {
                Position = start,
                Dx = dx,
                Dy = dy,
                Damage = damage ?? weapon.Damage,
                Pierce = weapon.Pierce,
                RangeLeft = weapon.Range,
                Speed = Math.Max(1, weapon.PlayerCellsPerTurn)
            };
        }

        /// <summary>四方向 → 角度（度）：右 0、上 90、左 180、下 270。</summary>
        public static double AngleOf(Direction direction)
        {
            switch (direction)
            {
                case Direction.Right: return 0;
                case Direction.Up: return 90;
                case Direction.Left: return 180;
                default: return 270;
            }
        }

        /// <summary>
        /// 沿射线逐格结算命中：chain 交给 ResolveChain，laser 视为无限穿透，
        /// 其余弹型按 weapon.Pierce 递减。同一敌人只结算一次（Boss 多格足迹去重）。
        /// </summary>
        private static int Resolve(RunState run, List<Cell> cells, WeaponDef weapon,
            Action<Actor, int> onHit, int damage)
        {
            if (weapon.Bullet == BulletType.Chain) return ResolveChain(run, cells, weapon, onHit, damage);

            var hits = 0;
            // laser 贯穿整条射线；projectile 命中后按 pierce 决定是否继续。
            var remainingPierce = weapon.Bullet == BulletType.Laser ? int.MaxValue : weapon.Pierce;
            var hitOnce = new HashSet<Actor>();

            foreach (var cell in cells)
            {
                var enemy = EnemyAt(run, cell);
                if (enemy == null || !hitOnce.Add(enemy)) continue;

                var applied = enemy.TakeDamage(damage);
                // 回调与战斗事件仍使用整数伤害；当前 HP 的小数部分只保留在 Actor 里。
                onHit?.Invoke(enemy, (int)Math.Round(applied, MidpointRounding.AwayFromZero));
                hits++;
                if (remainingPierce <= 0) return hits;
                remainingPierce--;
            }
            return hits;
        }

        /// <summary>
        /// 连锁弹：先取射线上第一个敌人作为首跳，之后每次跳到半径内最近的未命中敌人，
        /// 最多跳 ChainCount 次；每个敌人只受一次伤害。
        /// </summary>
        private static int ResolveChain(RunState run, List<Cell> cells, WeaponDef weapon,
            Action<Actor, int> onHit, int damage)
        {
            Actor current = null;
            foreach (var cell in cells)
            {
                current = EnemyAt(run, cell);
                if (current != null) break;
            }
            if (current == null) return 0;

            var hits = 0;
            var hit = new HashSet<Actor>();
            var jumps = Math.Max(1, weapon.ChainCount);
            while (current != null && hits < jumps && hit.Add(current))
            {
                var applied = current.TakeDamage(damage);
                onHit?.Invoke(current, (int)Math.Round(applied, MidpointRounding.AwayFromZero));
                hits++;
                // 后续跳跃只比较曼哈顿距离，不检查墙体/视线（当前连锁规则如此）。
                current = NearestEnemy(run, current.Position, weapon.ChainRadius, hit);
            }
            return hits;
        }

        /// <summary>在给定半径（曼哈顿距离，含边界）内找最近的未命中敌人；没有则返回 null。</summary>
        private static Actor NearestEnemy(RunState run, Cell from, int radius, HashSet<Actor> exclude)
        {
            Actor best = null;
            var bestDistance = int.MaxValue;
            foreach (var enemy in run.Enemies)
            {
                if (!enemy.IsAlive || exclude.Contains(enemy)) continue;
                var distance = Math.Abs(enemy.Position.X - from.X) + Math.Abs(enemy.Position.Y - from.Y);
                if (distance > radius || distance >= bestDistance) continue;
                bestDistance = distance;
                best = enemy;
            }
            return best;
        }

        /// <summary>返回占据该格的敌人；Boss 的任意足迹格都算命中，不只锚点格。</summary>
        private static Actor EnemyAt(RunState run, Cell cell)
        {
            foreach (var enemy in run.Enemies)
                if (enemy.IsAlive && enemy.Occupies(cell)) return enemy;
            return null;
        }
    }

/// <summary>玩家子弹：可跨回合持续飞行（默认每回合 10 格）。</summary>
    public sealed class PlayerBullet
    {
        public Cell Position;
        public int Dx;
        public int Dy;
        public int Damage;
        public int Pierce;
        public int RangeLeft;
        public int Speed;
    }

    /// <summary>敌人子弹：每回合前进一格，跨回合保留，直到命中或撞墙。</summary>
    public sealed class EnemyBullet
    {
        /// <summary>创建一颗敌方子弹；range 是剩余可推进的格数，耗尽后 Expired 为真。</summary>
        public EnemyBullet(Cell position, Direction direction, int damage, int range, string ownerId = null)
        {
            Position = position;
            Direction = direction;
            Damage = damage;
            Range = range;
            OwnerId = ownerId;
        }

        public Cell Position { get; private set; }
        public Direction Direction { get; }
        public int Damage { get; }
        public int Range { get; private set; }

        /// <summary>开火者 id，供命中事件标注伤害来源；旧数据可为 null。</summary>
        public string OwnerId { get; }

        /// <summary>射程是否已经耗尽（Range 被减到 0 或更小）。</summary>
        public bool Expired => Range <= 0;

        /// <summary>前进一格；撞墙或耗尽射程时返回 true。</summary>
        public bool Advance(Board board)
        {
            Position += Direction.Delta();
            Range--;
            return Range <= 0 || board.IsWall(Position);
        }
    }
}
