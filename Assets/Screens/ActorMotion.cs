using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>
    /// 单个精灵的反馈动画状态：攻击突进、攻击缩放、受击闪白与抖动。
    /// 所有时长都是常量，只有开始时间与方向是每只精灵自己的状态；
    /// 连续触发时覆盖开始时间，因此不会排队卡住。
    /// </summary>
    internal sealed class ActorMotion
    {
        // —— 手感参数 ——
        public const float FlashSeconds = 0.12f;   // 受击闪白
        public const float ShakeSeconds = 0.15f;   // 受击抖动
        public const float AttackSeconds = 0.14f;  // 攻击突进往返
        private const float ShakeAmplitude = 0.05f;  // 抖动幅度（格）
        private const float LungeDistance = 0.25f;   // 突进距离（格）
        private const float PunchSeconds = 0.14f;    // 攻击缩放往返（0.9 → 1.1 → 1）

        private float _flashUntil;
        private float _lungeStart = -1f;
        private Vector3 _lungeDirection;
        private float _shakeStart = -1f;
        private Vector3 _shakeDirection;
        private float _punchStart = -1f;

        /// <summary>攻击：朝目标方向突进并缩放；落空时方向为零，只缩放。</summary>
        public void StartAttack(Vector3 direction, float now)
        {
            StartLunge(direction, now);
            StartPunch(now);
        }

        /// <summary>
        /// 从 now 开始一次朝 direction 的突进；零方向（同格或落空）直接忽略，避免原地抖动。
        /// </summary>
        public void StartLunge(Vector3 direction, float now)
        {
            if (direction.sqrMagnitude < 0.0001f) return;
            _lungeStart = now;
            _lungeDirection = direction;
        }

        /// <summary>
        /// 从 now 开始一次攻击缩放；重复调用只重置起点，不叠加次数。
        /// </summary>
        public void StartPunch(float now)
        {
            _punchStart = now;
        }

        /// <summary>受击：闪白并抖动；重复命中从最新一次重新计时。</summary>
        public void StartHit(float now)
        {
            _flashUntil = now + FlashSeconds;
            _shakeStart = now;
            // 每次受击随机一个抖动方向，连续命中时看起来不会重复同一条直线。
            var angle = Random.Range(0f, Mathf.PI * 2f);
            _shakeDirection = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        }

        /// <summary>
        /// now 是否仍落在受击闪白的时间窗内。
        /// </summary>
        public bool IsFlashing(float now) => now < _flashUntil;

        /// <summary>当前相对目标格的位置偏移：突进 + 抖动叠加。</summary>
        public Vector3 Offset(float now) => LungeOffset(now) + ShakeOffset(now);

        /// <summary>当前的缩放系数：攻击时 0.9 → 1.1 → 1，其余时间为 1。</summary>
        public float ScaleFactor(float now)
        {
            if (_punchStart < 0f) return 1f;
            var k = (now - _punchStart) / PunchSeconds;
            if (k >= 1f)
            {
                _punchStart = -1f;
                return 1f;
            }
            if (k < 0f) return 1f;
            return k < 0.5f
                ? Mathf.Lerp(0.9f, 1.1f, k * 2f)
                : Mathf.Lerp(1.1f, 1f, (k - 0.5f) * 2f);
        }

        /// <summary>突进包络：前 40% 冲出、后 60% 弹回，起点与终点都回到 0。</summary>
        private Vector3 LungeOffset(float now)
        {
            if (_lungeStart < 0f) return Vector3.zero;
            var k = (now - _lungeStart) / AttackSeconds;
            if (k >= 1f)
            {
                _lungeStart = -1f;
                return Vector3.zero;
            }
            if (k < 0f) return Vector3.zero;
            var amount = k < 0.4f ? k / 0.4f : 1f - (k - 0.4f) / 0.6f;
            return _lungeDirection * (LungeDistance * amount);
        }

        /// <summary>抖动包络：1.5 个周期的衰减振荡，首尾都归零。</summary>
        private Vector3 ShakeOffset(float now)
        {
            if (_shakeStart < 0f) return Vector3.zero;
            var k = (now - _shakeStart) / ShakeSeconds;
            if (k >= 1f)
            {
                _shakeStart = -1f;
                return Vector3.zero;
            }
            if (k < 0f) return Vector3.zero;
            var wave = Mathf.Sin(k * Mathf.PI * 3f) * (1f - k);
            return _shakeDirection * (ShakeAmplitude * wave);
        }
    }
}
