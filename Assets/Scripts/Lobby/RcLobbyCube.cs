using DG.Tweening;
using Rolice;
using Rolice.System;
using UnityEngine;

public class RcLobbyCube : MonoBehaviour
{
    private static RcLobbyCube _instance;
    public static RcLobbyCube Instance
    {
        get
        {
            if (_instance == null) _instance = FindFirstObjectByType<RcLobbyCube>();
            return _instance;
        }
    }

    [Header("자동 회전")]
    [SerializeField] private float autoRotateSpeed = 15f;
    [SerializeField] private Vector3 autoRotateAxis = Vector3.up;

    [Header("드래그 회전")]
    [SerializeField] private float dragSensitivity = 0.3f;
    [SerializeField] private float inertiaDecaySpeed = 2f;
    [SerializeField] private float minInertiaSpeed = 0.1f;

    [Header("플로팅 연동")]
    [SerializeField] private RcTweenAnimator floatAnimator;
    [SerializeField] private bool pauseFloatOnDrag = true;

    [Header("프리뷰 슬라이드")]
    [SerializeField] private Vector3 previewOffset = new(-4f, -2.5f, 0f);
    [SerializeField] private float slideDuration = 0.4f;
    [SerializeField] private Ease slideEase = Ease.OutCubic;

    [Header("프리뷰 비주얼")]
    [Tooltip("면 렌더러(6슬롯). 비어 있으면 자식에서 자동 탐색")]
    [SerializeField] private MeshRenderer faceRenderer;
    [Tooltip("주사위 스티커 컴포넌트. 비어 있으면 동일 오브젝트에서 자동 탐색")]
    [SerializeField] private RcStickerComponent stickerComponent;
    [Tooltip("방향별 면 색상. RcDiceDirectionType 순서(+X, -X, +Y, -Y, +Z, -Z). 마주보는 면끼리 같은 색")]
    [SerializeField] private RcColorType[] faceColors =
    {
        RcColorType.Magenta, RcColorType.Magenta, // X : 좌우
        RcColorType.Yellow,  RcColorType.Yellow,  // Y : 위아래
        RcColorType.Cyan,    RcColorType.Cyan,    // Z : 앞뒤
    };
    [Tooltip("방향(RcDiceDirectionType 순서)별 면 렌더러 머티리얼 슬롯 인덱스. 컨텍스트 메뉴 Bake로 갱신")]
    [SerializeField] private int[] faceToSlot = { 0, 2, 1, 3, 5, 4 };

    private Camera mainCamera;
    private Vector2 lastPointerPos;
    private Vector2 dragVelocity;
    private bool isDragging;
    private bool isFloatPaused;

    private Vector3 originPosition;
    private Transform slideRoot; // 플로팅(localPosition)과 충돌 방지용 부모. SlideToPreview/Center가 이걸 이동시킴
    private Tween slideTween;    // 현재 재생 중인 슬라이드 애니메이션. 중복 재생 방지용

    public bool IsDragging => isDragging;
    public bool HasInertia => dragVelocity.magnitude > minInertiaSpeed;
    public RcStickerComponent Sticker => stickerComponent;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        originPosition = transform.position;
        CreateSlideRoot();
        ResolveRenderers();
        if (stickerComponent == null)
            stickerComponent = GetComponent<RcStickerComponent>();
    }

    /// <summary>
    /// 플로팅 애니메이션(localPosition)과 슬라이드가 충돌하지 않도록
    /// 런타임에 부모 오브젝트를 삽입한다. 슬라이드는 부모를 이동시킨다.
    /// </summary>
    private void CreateSlideRoot()
    {
        var go = new GameObject("LobbyCubeSlideRoot");
        go.transform.SetPositionAndRotation(transform.position, Quaternion.identity);

        var originalParent = transform.parent;
        go.transform.SetParent(originalParent, worldPositionStays: true);
        transform.SetParent(go.transform, worldPositionStays: true);

        slideRoot = go.transform;
    }

    /// <summary>
    /// 인스펙터 미할당 대비 폴백. 6슬롯 이상인 면 렌더러를 탐색한다.
    /// </summary>
    private void ResolveRenderers()
    {
        if (faceRenderer != null) return;

        const int faceSlotCount = RcDiceDirectionTypeExt.Count;
        foreach (var r in GetComponentsInChildren<MeshRenderer>(true))
        {
            if (r.sharedMaterials.Length >= faceSlotCount)
            {
                faceRenderer = r;
                break;
            }
        }

        if (faceRenderer == null) Debug.LogWarning("[RcLobbyCube] faceRenderer를 찾지 못함.");
    }

    private void Start()
    {
        mainCamera = Camera.main;

        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();

        ApplyDefaultFaceColors();
        RestoreActiveSkin();
    }

    private void Update()
    {
        HandleInput();
        UpdateRotation();
    }

    private void HandleInput()
    {
        if (Input.GetMouseButtonDown(0))
            BeginDrag();
        else if (Input.GetMouseButtonUp(0))
            EndDrag();

        if (isDragging)
            UpdateDrag();
    }

    private void BeginDrag()
    {
        if (mainCamera == null) return;

        var ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        if (!Physics.Raycast(ray, out var hit) || hit.transform != transform)
            return;

        isDragging = true;
        lastPointerPos = Input.mousePosition;
        dragVelocity = Vector2.zero;
        SetFloatPaused(true);
    }

    private void EndDrag()
    {
        isDragging = false;
    }

    private void UpdateDrag()
    {
        Vector2 currentPos = Input.mousePosition;
        dragVelocity = (currentPos - lastPointerPos) * dragSensitivity;
        lastPointerPos = currentPos;
    }

    private void UpdateRotation()
    {
        if (isDragging)
        {
            RotateByCamera(dragVelocity);
            return;
        }

        if (HasInertia)
        {
            RotateByCamera(dragVelocity);
            dragVelocity = Vector2.Lerp(dragVelocity, Vector2.zero, inertiaDecaySpeed * Time.deltaTime);
        }
        else
        {
            dragVelocity = Vector2.zero;
            SetFloatPaused(false);
            ApplyAutoRotation();
        }
    }

    private void RotateByCamera(Vector2 velocity)
    {
        if (mainCamera == null) return;

        transform.Rotate(mainCamera.transform.up, -velocity.x, Space.World);
        transform.Rotate(mainCamera.transform.right, velocity.y, Space.World);
    }

    private void ApplyAutoRotation()
    {
        transform.Rotate(autoRotateAxis * autoRotateSpeed * Time.deltaTime, Space.World);
    }

    private void SetFloatPaused(bool paused)
    {
        if (floatAnimator == null || !pauseFloatOnDrag) return;
        if (isFloatPaused == paused) return;

        if (paused) floatAnimator.Pause();
        else floatAnimator.Resume();

        isFloatPaused = paused;
    }

    /// <summary>패널 열림 시 호출. 주사위를 프리뷰 위치로 이동.</summary>
    public void SlideToPreview()
    {
        slideTween?.Kill();
        slideTween = slideRoot.DOMove(originPosition + previewOffset, slideDuration)
            .SetEase(slideEase);
    }

    /// <summary>패널 닫힘 시 호출. 주사위를 원위치로 복귀.</summary>
    public void SlideToCenter()
    {
        slideTween?.Kill();
        slideTween = slideRoot.DOMove(originPosition, slideDuration)
            .SetEase(slideEase);
    }

    // ─── Preview Sticker ────────────────────────────────────────────────

    /// <summary>저장된(장착 중인) 스티커로 프리뷰를 되돌린다.</summary>
    public void RestoreActiveSkin()
    {
        RcStickerSystem.ApplyEquipped(stickerComponent);
    }

    /// <summary>스티커를 즉시 적용(저장하지 않음). 상점/가방 프리뷰용.</summary>
    public void PreviewSticker(uint stickerId)
    {
        RcStickerSystem.SetSticker(stickerComponent, stickerId);
    }

    private void ApplyDefaultFaceColors()
    {
        if (faceRenderer == null) return;

        var mats = faceRenderer.sharedMaterials;
        RcDiceSkinApplier.Apply(mats, faceToSlot, faceColors);
        faceRenderer.sharedMaterials = mats;
    }

    private void OnDestroy()
    {
        slideTween?.Kill();
    }

    private void OnValidate()
    {
        const int count = RcDiceDirectionTypeExt.Count;
        if (faceColors == null || faceColors.Length != count) System.Array.Resize(ref faceColors, count);
        if (faceToSlot == null || faceToSlot.Length != count) faceToSlot = new[] { 0, 2, 1, 3, 5, 4 };
    }

#if UNITY_EDITOR
    [ContextMenu("Bake FaceToSlot From Mesh")]
    private void BakeFaceToSlot()
    {
        var mf = faceRenderer != null
            ? faceRenderer.GetComponent<MeshFilter>()
            : RcDiceSkinApplier.FindFaceMeshFilter(transform, RcDiceDirectionTypeExt.Count);
        if (mf == null || mf.sharedMesh == null)
        {
            Debug.LogError("[RcLobbyCube] 면 MeshFilter 없음");
            return;
        }

        UnityEditor.Undo.RecordObject(this, "Bake FaceToSlot");
        faceToSlot = RcDiceSkinApplier.BakeFaceToSlot(transform, mf);
        UnityEditor.EditorUtility.SetDirty(this);
    }
#endif
}
