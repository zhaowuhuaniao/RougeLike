using System;
using UnityEngine;

namespace Rougelike.Screens
{
    /// <summary>圆形蒙版过渡：外黑内亮，半径从 1.3 收到 0 再从 0 展开。</summary>
    public sealed class IrisTransition
    {
        // 圆周分段数；半径 1.3 放大到全屏后仍看不出多边形棱角。
        private const int Segments = 96;
        private const float Duration = 0.35f;
        private const float OpenRadius = 1.3f;

        private Mesh _mesh;
        private Vector3[] _vertices;
        private Color[] _colors;
        private Transform _transform;
        private float _radius = OpenRadius;
        private int _direction;
        private float _time;
        private float _start = OpenRadius;
        private Action _onClosed;

        /// <summary>
        /// 在棋盘中心生成一个环形网格，并初始化为全亮；网格排序 100，压过所有战斗表现。
        /// </summary>
        public void Build(Transform parent, int width, int height)
        {
            var go = new GameObject("iris");
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((width - 1) * 0.5f, (height - 1) * 0.5f, -1f);
            _transform = go.transform;

            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
            var shader = Shader.Find("Sprites/Default");
            if (shader != null) renderer.material = new Material(shader);
            renderer.sortingOrder = 100;

            _mesh = new Mesh { name = "iris-mesh" };
            filter.sharedMesh = _mesh;
            _vertices = new Vector3[(Segments + 1) * 2];
            _colors = new Color[_vertices.Length];
            for (var i = 0; i < _colors.Length; i++) _colors[i] = Color.black;

            var triangles = new int[Segments * 6];
            for (var i = 0; i < Segments; i++)
            {
                var v = i * 2;
                var t = i * 6;
                triangles[t] = v;
                triangles[t + 1] = v + 2;
                triangles[t + 2] = v + 1;
                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 2;
                triangles[t + 5] = v + 3;
            }
            _mesh.vertices = _vertices;
            _mesh.triangles = triangles;
            _mesh.colors = _colors;
            Rebuild(OpenRadius);
        }

        /// <summary>
        /// 按新半径重建网格顶点：内圈随 radius 收放，外圈固定；颜色全黑，靠遮住外圈实现蒙版。
        /// </summary>
        private void Rebuild(float radius)
        {
            _radius = Mathf.Clamp(radius, 0f, OpenRadius);
            // 外圈固定为初始半径：内圈收小时外圈仍盖住视口，只留下中间的圆形窗口。
            var outer = 1.3f;
            for (var i = 0; i <= Segments; i++)
            {
                var angle = Mathf.PI * 2f * i / Segments;
                var cos = Mathf.Cos(angle);
                var sin = Mathf.Sin(angle);
                _vertices[i * 2] = new Vector3(cos * _radius, sin * _radius, 0f);
                _vertices[i * 2 + 1] = new Vector3(cos * outer, sin * outer, 0f);
            }
            _mesh.vertices = _vertices;
            _mesh.colors = _colors;
            _mesh.RecalculateBounds();
        }

        /// <summary>光圈收到全黑后回调。</summary>
        public void FadeOut(Action onBlack)
        {
            _onClosed = onBlack;
            _start = _radius;
            _direction = 1;
            _time = 0f;
        }

        /// <summary>
        /// 从当前半径展开回全亮。
        /// </summary>
        public void FadeIn()
        {
            _start = _radius;
            _direction = -1;
            _time = 0f;
        }

        /// <summary>
        /// 直接把光圈半径设成 radius，不启动动画。
        /// </summary>
        public void ShowIris(float radius) => Rebuild(radius);

        /// <summary>
        /// 把蒙版网格移到摄像机中心，并放大到能盖住视口对角线，保证边缘不露出棋盘。
        /// </summary>
        public void ConfigureCamera(Camera camera)
        {
            if (camera == null || _transform == null) return;
            var halfHeight = camera.orthographicSize;
            var halfWidth = halfHeight * camera.aspect;
            var diagonal = Mathf.Sqrt(halfHeight * halfHeight + halfWidth * halfWidth);
            var scale = diagonal * 1.1f / OpenRadius;
            _transform.position = new Vector3(camera.transform.position.x, camera.transform.position.y, -1f);
            _transform.localScale = new Vector3(scale, scale, 1f);
        }

        /// <summary>
        /// 推进收拢或展开动画；收拢结束时触发一次 onClosed 回调，展开结束不回调。
        /// </summary>
        public void Tick(float dt)
        {
            if (_direction == 0) return;
            _time += dt;
            // 线性插值，0.35 秒走完整段；k 到 1 后停止推进，不再写网格。
            var k = Mathf.Clamp01(_time / Duration);
            var radius = _direction > 0
                ? Mathf.Lerp(_start, 0f, k)
                : Mathf.Lerp(_start, OpenRadius, k);
            Rebuild(radius);
            if (k < 1f) return;

            var direction = _direction;
            _direction = 0;
            if (direction > 0)
            {
                var callback = _onClosed;
                _onClosed = null;
                callback?.Invoke();
            }
        }
    }
}
