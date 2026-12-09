using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pokemon.CardPack
{
    public sealed class FoilPackView : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        [SerializeField] private Transform model;
        [SerializeField] private Transform topSeal;
        [SerializeField] private RectTransform dragArea;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private Vector3 restScale;
        private Vector3 sealPosition;
        private Quaternion sealRotation;
        private int? dragPointer;
        private float yaw;
        private float pitch;
        private enum Mode { Inspect, Zoom, Tear, Open }
        private Mode mode;
        private float pressX;
        private float tearDirection;
        private Vector3 areaScale;
        private Mesh sealMesh;
        private Vector3[] flatVertices;
        private Vector3[] bentVertices;
        private Bounds flatBounds;
        private Vector3 sealScale;
        public float TearProgress { get; private set; }
        public float TearDirection => tearDirection;
        public bool IsOpen => mode == Mode.Open;

        /// <summary>
        /// 记录卡包及封边在场景里摆放的初始姿态。
        /// </summary>
        private void Awake()
        {
            restRotation = model.localRotation;
            restPosition = model.localPosition;
            restScale = model.localScale;
            sealPosition = topSeal.localPosition;
            sealRotation = topSeal.localRotation;
            sealScale = topSeal.localScale;
            areaScale = dragArea.localScale;
            sealMesh = topSeal.GetComponent<MeshFilter>().mesh;
            sealMesh.MarkDynamic();
            flatVertices = sealMesh.vertices;
            bentVertices = new Vector3[flatVertices.Length];
            flatBounds = sealMesh.bounds;
        }

        /// <summary>
        /// 显示新包时将封边合拢并恢复观察角度。
        /// </summary>
        private void OnEnable()
        {
            mode = Mode.Inspect;
            dragPointer = null;
            dragArea.localScale = areaScale;
            yaw = pitch = 0f;
            model.SetLocalPositionAndRotation(restPosition, restRotation);
            model.localScale = restScale;
            topSeal.SetLocalPositionAndRotation(sealPosition, sealRotation);
            topSeal.localScale = sealScale;
            if (TearProgress > 0f)
                SetSealPose(0f);
        }

        /// <summary>
        /// 销毁当前包装独有的可变形封边网格。
        /// </summary>
        private void OnDestroy()
        {
            Destroy(sealMesh);
        }

        /// <summary>
        /// 接受从卡包上开始的单指或鼠标左键拖拽。
        /// </summary>
        /// <param name="eventData">发起拖拽的指针事件。</param>
        public void OnBeginDrag(PointerEventData eventData)
        {
            if (dragPointer.HasValue || eventData.button != PointerEventData.InputButton.Left)
                return;

            if (mode == Mode.Tear)
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(dragArea, eventData.pressPosition,
                    eventData.pressEventCamera, out Vector2 press);
                if (press.y < dragArea.rect.yMax - 48f || !dragArea.rect.Contains(press))
                    return;
                pressX = press.x;
            }
            else if (mode != Mode.Inspect)
                return;

            dragPointer = eventData.pointerId;
        }

        /// <summary>
        /// 按指针在卡包上的移动距离旋转袋身，限制上下倾斜角度。
        /// </summary>
        /// <param name="eventData">当前指针的位置和移动增量。</param>
        public void OnDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId)
                return;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragArea, eventData.position, eventData.pressEventCamera, out Vector2 current);
            if (mode == Mode.Tear)
            {
                float distance = current.x - pressX;
                tearDirection = Mathf.Sign(distance);
                float span = Mathf.Max(65f, flatBounds.extents.x * restScale.x - pressX * tearDirection);
                float progress = Mathf.Clamp01(Mathf.Abs(distance) / span);
                SetSealPose(progress);
                if (progress >= 1f)
                {
                    mode = Mode.Open;
                    dragPointer = null;
                }
                return;
            }
            RectTransformUtility.ScreenPointToLocalPointInRectangle(dragArea, eventData.position - eventData.delta, eventData.pressEventCamera, out Vector2 previous);
            Vector2 delta = current - previous;
            yaw -= delta.x / dragArea.rect.width * 180f;
            pitch = Mathf.Clamp(pitch + delta.y / dragArea.rect.height * 100f, -55f, 55f);
            model.localRotation = Quaternion.Euler(pitch, yaw, 0f) * restRotation;
        }

        /// <summary>
        /// 松开指针并保留当前观察角度。
        /// </summary>
        /// <param name="eventData">结束拖拽的指针事件。</param>
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragPointer == eventData.pointerId)
            {
                dragPointer = null;
            }
        }

        /// <summary>
        /// 将卡包转回展示角度并向右上方扯开顶封。
        /// </summary>
        public IEnumerator TearOpen()
        {
            mode = Mode.Zoom;
            dragPointer = null;
            Quaternion from = model.localRotation;
            const float duration = 0.32f;
            for (float time = 0f; time < duration; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0f, 1f, time / duration);
                model.localRotation = Quaternion.Slerp(from, Quaternion.identity, t);
                dragArea.localScale = areaScale * Mathf.Lerp(1f, 1.27f, t);
                yield return null;
            }
            model.localRotation = Quaternion.identity;
            dragArea.localScale = areaScale * 1.27f;
            mode = Mode.Tear;
            while (mode == Mode.Tear)
            {
                if (!dragPointer.HasValue && TearProgress > 0f)
                    SetSealPose(Mathf.MoveTowards(TearProgress, 0f, Time.unscaledDeltaTime * 3.5f));
                yield return null;
            }

            const float flight = 0.29f;
            for (float time = 0f; time < flight; time += Time.unscaledDeltaTime)
            {
                float t = time / flight;
                topSeal.localPosition = sealPosition + new Vector3(tearDirection * 1.4f * t, 1.55f * t, -0.4f * t);
                topSeal.localRotation = Quaternion.AngleAxis(tearDirection * 75f * t, Vector3.forward) * sealRotation;
                topSeal.localScale = sealScale * (1f - t * t);
                yield return null;
            }
            topSeal.localScale = Vector3.zero;
        }

        /// <summary>
        /// 按照手指拖动的方向和距离抬起卡包封边。
        /// </summary>
        /// <param name="progress">从合拢到撕开的进度。</param>
        private void SetSealPose(float progress)
        {
            TearProgress = progress;
            float hinge = flatBounds.center.x + tearDirection * flatBounds.extents.x * (1f - 2f * progress);
            float radius = Mathf.Lerp(0.69f, 0.43f, progress);
            for (int i = 0; i < flatVertices.Length; i++)
            {
                Vector3 point = flatVertices[i];
                float length = (point.x - hinge) * tearDirection;
                if (length > 0f && progress > 0f)
                {
                    float angle = length / radius;
                    float offset = radius - point.y;
                    point.x = hinge + tearDirection * offset * Mathf.Sin(angle);
                    point.y = radius - offset * Mathf.Cos(angle);
                    point.z += 0.14f * length;
                }
                bentVertices[i] = point;
            }
            sealMesh.vertices = bentVertices;
            sealMesh.RecalculateNormals();
            sealMesh.RecalculateBounds();
        }

        /// <summary>
        /// 发牌时让空袋下落并缩小，让封边继续向外飞出。
        /// </summary>
        /// <param name="progress">袋身退场进度，取值从零到一。</param>
        public void DropWrapper(float progress)
        {
            float recoil = Mathf.Sin(Mathf.PI * progress);
            model.localPosition = restPosition + Vector3.up * (20f * recoil - 210f * progress * progress);
            model.localScale = restScale * (1f + 0.12f * recoil - progress * progress);
            model.localRotation = Quaternion.AngleAxis(-16f * progress, Vector3.forward);
        }
    }
}
