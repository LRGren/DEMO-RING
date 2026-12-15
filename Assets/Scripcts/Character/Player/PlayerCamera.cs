using System.Collections;
using System.Collections.Generic;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine;

public class PlayerCamera : MonoBehaviour
{
    public static PlayerCamera instance;
    public PlayerManager player;
    public Camera cameraObject;
    public Transform cameraPivotTransform;
    public float aimingFollowCameraYPositionOffset = 1.5f;

    [Header("Camera Settings")]
    public float cameraSmoothTime = 0.1f;
    [SerializeField] private float leftAndRightRotationSpeed = 220f;
    [SerializeField] private float upAndDownRotationSpeed = 220f;
    [SerializeField] private float minimumPivot = -30f;
    [SerializeField] private float maximumPivot = 60f;
    [SerializeField] private float cameraCollisionRadius = 0.2f;
    [SerializeField] private LayerMask collideWithLayers;


    [Header("Camera Values")]
    private Vector3 cameraVelocity;
    private Vector3 cameraObjectPosition;
    [SerializeField] private float leftAndRightAngle;
    [SerializeField] private float upAndDownAngle;
    private float cameraZPosition;
    private float targetCameraZPosition;
    private Coroutine cameraLockOnCoroutine;

    [Header("Lock On")]
    [SerializeField] private float lockOnRadius = 20f;
    [SerializeField] private float minimumLockOnAngle = -50f;
    [SerializeField] private float maximumLockOnAngle = 50f;
    [SerializeField] private float lockOnTargetFollowSpeed = 0.2f;
    [SerializeField] private float setCameraHeightSpeed = 0.2f;
    [SerializeField] private float unlockedCameraHeight = 1.65f;
    [SerializeField] private float lockedCameraHeight = 2f;
    private List<CharacterManager> availableTargets = new List<CharacterManager>();
    public CharacterManager nearestLockOnTarget;
    public CharacterManager leftLockOnTarget;
    public CharacterManager rightLockOnTarget;

    [Header("Aiming")]
    public Transform aimingFollowTransform;
    public Vector3 aimDirection;

    [Header("Cinema")]
    [SerializeField, Min(0f)] private float thrownCameraExtraDistance = 1.5f;

    [Header("Local Player Fill Light")]
    [SerializeField] private bool enablePlayerFill = true;
    [SerializeField, Min(0)] private float fillIntensity = 0.6f;
    [SerializeField, Min(0.1f)] private float fillRange = 3.5f;
    [SerializeField] private Color fillColor = new Color(1f, 0.898f, 0.784f);
    [SerializeField] private Vector3 fillOffset = new Vector3(0.35f, 1.8f, -0.8f);

    private const uint PlayerFillLayer = 1u << 1;
    private Light playerFill;
    private PlayerManager fillTarget;
    private readonly List<SkinnedMeshRenderer> fillMeshes = new List<SkinnedMeshRenderer>();

    private void ReleasePlayerFill()
    {
        if (playerFill) playerFill.enabled = false;
        foreach (var mesh in fillMeshes)
            if (mesh) mesh.renderingLayerMask &= ~PlayerFillLayer;
        fillMeshes.Clear();
        fillTarget = null;
    }

    private void OnDisable() => ReleasePlayerFill();

    private void UpdatePlayerFill()
    {
        if (!enablePlayerFill || !player || !player.IsSpawned || !player.IsOwner ||
            !player.isActiveAndEnabled || !cameraObject || !cameraObject.isActiveAndEnabled ||
            !(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
            !pipeline.useRenderingLayers)
        {
            if (fillMeshes.Count != 0 || (playerFill && playerFill.enabled)) ReleasePlayerFill();
            return;
        }

        if (fillTarget != player)
        {
            ReleasePlayerFill();
            fillTarget = player;
            player.GetComponentsInChildren(true, fillMeshes);
            // Keep the normal scene lighting and include unequipped armor pieces.
            fillMeshes.RemoveAll(mesh => (mesh.renderingLayerMask & PlayerFillLayer) != 0);
            foreach (var mesh in fillMeshes) mesh.renderingLayerMask |= PlayerFillLayer;
        }

        if (!playerFill)
        {
            var obj = new GameObject("Local Player Fill Light");
            obj.transform.SetParent(transform, false);
            playerFill = obj.AddComponent<Light>();
            playerFill.type = LightType.Point;
            playerFill.shadows = LightShadows.None;
            playerFill.bounceIntensity = 0f;
            playerFill.GetUniversalAdditionalLightData().renderingLayers = PlayerFillLayer;
        }

        var yaw = Quaternion.Euler(0f, cameraObject.transform.eulerAngles.y, 0f);
        playerFill.transform.position = player.transform.position + yaw * fillOffset;
        playerFill.color = fillColor;
        playerFill.range = fillRange;
        playerFill.intensity = fillIntensity;
        playerFill.enabled = true;
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        DontDestroyOnLoad(gameObject);
        cameraZPosition = cameraObject.transform.localPosition.z;
    }

    private bool IsPlayerBeingThrown()
    {
        Animator animator = player.animator;
        int layer = animator.GetLayerIndex("Action Override");
        if (layer < 0)
            return false;

        return animator.GetCurrentAnimatorStateInfo(layer).IsTag("Thrown")
            || (animator.IsInTransition(layer)
                && animator.GetNextAnimatorStateInfo(layer).IsTag("Thrown"));
    }

    public void HandleAllCameraActions()
    {
        if (player != null)
        {
            //跟随
            HandleFollowTarget();
            //旋转
            HandleRotation();
            //与物体碰撞
            HandleCollisions();
            UpdatePlayerFill();
        }
    }

    // The player stops calling HandleAllCameraActions when the session ends.
    private void LateUpdate()
    {
        if (playerFill && playerFill.enabled && (!player || !player.isActiveAndEnabled || !player.IsSpawned || !player.IsOwner))
            ReleasePlayerFill();
    }

    private void HandleFollowTarget()
    {
        if (player.playerNetworkManager.isAiming.Value)
        {
            Vector3 targetCameraPosition = Vector3.SmoothDamp(transform.position, player.playerCombatManager.lockOnTransform.position,
            ref cameraVelocity, cameraSmoothTime);
            transform.position = targetCameraPosition;
        }
        else
        {
            Vector3 targetCameraPosition = Vector3.SmoothDamp(transform.position, player.transform.position,
            ref cameraVelocity, cameraSmoothTime);
            transform.position = targetCameraPosition;
        }
    }

    private void HandleRotation()
    {
        if (player.playerNetworkManager.isAiming.Value)
        {
            HandleAimingCameraRotation();
        }
        else
        {
            HandleStandardCameraRotation();
        }
    }

    private void HandleAimingCameraRotation()
    {
        if (!player.playerLocomotionManager.isGrounded)
            player.playerNetworkManager.isAiming.Value = false;

        if (player.isPerformingAction)
            return;

        aimDirection = cameraObject.transform.forward.normalized;

        // LEFT AND RIGHT LOOK
        Vector3 cameraRotationY = Vector3.zero;
        // UP AND DOWN LOOK
        Vector3 cameraRotationX = Vector3.zero;

        leftAndRightAngle += (PlayerInputManager.instance.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;
        upAndDownAngle -= (PlayerInputManager.instance.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
        upAndDownAngle = Mathf.Clamp(upAndDownAngle, minimumPivot, maximumPivot);

        cameraRotationY.y = leftAndRightAngle;
        cameraRotationX.x = upAndDownAngle;

        cameraObject.transform.localEulerAngles = new Vector3(upAndDownAngle, leftAndRightAngle, 0);
    }

    private void HandleStandardCameraRotation()
    {
        //锁定状态下，摄像机始终面向锁定目标
        if (player.playerNetworkManager.isLockOn.Value)
        {
            Vector3 rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - transform.position;
            rotationDirection.Normalize();
            rotationDirection.y = 0; //保持水平旋转
            Quaternion targetRotation = Quaternion.LookRotation(rotationDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, lockOnTargetFollowSpeed);

            rotationDirection = player.playerCombatManager.currentTarget.characterCombatManager.lockOnTransform.position - cameraPivotTransform.position;
            rotationDirection.Normalize();

            targetRotation = Quaternion.LookRotation(rotationDirection);
            cameraPivotTransform.rotation = Quaternion.Slerp(cameraPivotTransform.rotation, targetRotation, lockOnTargetFollowSpeed);

            leftAndRightAngle = transform.eulerAngles.y;
            upAndDownAngle = cameraPivotTransform.eulerAngles.x;
        }
        //非锁定状态下，摄像机根据玩家输入进行旋转
        else
        {

            leftAndRightAngle += (PlayerInputManager.instance.cameraHorizontalInput * leftAndRightRotationSpeed) * Time.deltaTime;

            upAndDownAngle -= (PlayerInputManager.instance.cameraVerticalInput * upAndDownRotationSpeed) * Time.deltaTime;
            upAndDownAngle = Mathf.Clamp(upAndDownAngle, minimumPivot, maximumPivot);

            Vector3 cameraRotation = Vector3.zero;
            Quaternion targetRotation;

            cameraRotation.y = leftAndRightAngle;
            targetRotation = Quaternion.Euler(cameraRotation);
            transform.rotation = targetRotation;

            cameraRotation.x = upAndDownAngle;
            targetRotation = Quaternion.Euler(cameraRotation);
            cameraPivotTransform.rotation = targetRotation;
        }

    }

    private void HandleCollisions()
    {
        bool beingThrown = IsPlayerBeingThrown();

        targetCameraZPosition = beingThrown ? cameraZPosition - thrownCameraExtraDistance : cameraZPosition;

        RaycastHit hit;
        Vector3 direction = cameraObject.transform.position - cameraPivotTransform.position;
        direction.Normalize();

        if (Physics.SphereCast(cameraPivotTransform.position, cameraCollisionRadius, direction, out hit,
                Mathf.Abs(targetCameraZPosition), collideWithLayers))
        {
            float distanceFromHitObject = Vector3.Distance(cameraPivotTransform.position, hit.point);
            targetCameraZPosition = -(distanceFromHitObject - cameraCollisionRadius);
        }

        if (Mathf.Abs(targetCameraZPosition) < cameraCollisionRadius)
        {
            targetCameraZPosition = -cameraCollisionRadius;
        }


        if (player.playerNetworkManager.isAiming.Value && !beingThrown)
        {
            cameraObjectPosition.z = 0;
            cameraObject.transform.localPosition = cameraObjectPosition;
            return;
        }

        cameraObjectPosition.z = Mathf.Lerp(cameraObject.transform.localPosition.z, targetCameraZPosition, 0.2f);
        cameraObject.transform.localPosition = cameraObjectPosition;
    }

    public void HandleLocatingLockOnTargets()
    {
        ClearLockOnTargets();
        float shortestDistance = Mathf.Infinity;                //锁定目标的最短距离
        float shortestDistanceOfRightTarget = Mathf.Infinity;   //用于确定某一轴【当前目标右侧】的最短距离
        float shortestDistanceOfLeftTarget = -Mathf.Infinity;   //用于确定某一轴【当前目标左侧】的最短距离

        //TO DO: Layers
        Collider[] colliders = Physics.OverlapSphere(player.transform.position, lockOnRadius, WorldUtilityManager.instance.GetCharacterLayers());

        for (int i = 0; i < colliders.Length; i++)
        {
            CharacterManager lockOnTarget = colliders[i].GetComponent<CharacterManager>();

            if (player.CanTargetEnemy(lockOnTarget))
            {
                Vector3 lockTargetDirection = lockOnTarget.transform.position - player.transform.position;
                float distanceFromTarget = Vector3.Distance(player.transform.position, lockOnTarget.transform.position);
                float viewableAngle = Vector3.Angle(lockTargetDirection, cameraObject.transform.forward);

                //如果目标死亡
                if (lockOnTarget.isDead.Value)
                    continue;

                //如果目标是自己
                if (lockOnTarget.transform.root == player.transform.root)
                    continue;

                //如果目标在锁定视野内
                if (viewableAngle > minimumLockOnAngle && viewableAngle < maximumLockOnAngle)
                {
                    RaycastHit hit;

                    //TO DO: Layers
                    if (Physics.Linecast(player.playerCombatManager.lockOnTransform.position,
                        lockOnTarget.characterCombatManager.lockOnTransform.position,
                        out hit, WorldUtilityManager.instance.GetEnviroLayers()))
                    {
                        //如果射线碰撞到的物体不是锁定目标
                        continue;
                    }
                    else
                    {
                        //Debug .Log("WE MADE IT");
                        availableTargets.Add(lockOnTarget);
                    }
                }

            }

        }

        //找到最近的锁定目标，优先选择当前目标
        for (int i = 0; i < availableTargets.Count; i++)
        {

            if (availableTargets[i] != null)
            {
                float distanceFromTarget = Vector3.Distance(player.transform.position, availableTargets[i].transform.position);

                if (distanceFromTarget < shortestDistance)
                {
                    shortestDistance = distanceFromTarget;
                    nearestLockOnTarget = availableTargets[i];
                }

                //找到最近目标之后，根据目标相对于玩家的位置，确定左右锁定目标
                if (player.playerNetworkManager.isLockOn.Value)
                {
                    Vector3 relativeEnemyPosition = player.transform.InverseTransformPoint(availableTargets[i].transform.position);

                    var distanceFromLeftTarget = relativeEnemyPosition.x;
                    var distanceFromRightTarget = relativeEnemyPosition.x;

                    if (availableTargets[i] == player.playerCombatManager.currentTarget)
                        continue;

                    if (relativeEnemyPosition.x > 0 && distanceFromRightTarget < shortestDistanceOfRightTarget)
                    {
                        shortestDistanceOfRightTarget = distanceFromRightTarget;
                        rightLockOnTarget = availableTargets[i];
                    }
                    if (relativeEnemyPosition.x < 0 && distanceFromLeftTarget > shortestDistanceOfLeftTarget)
                    {
                        shortestDistanceOfLeftTarget = distanceFromLeftTarget;
                        leftLockOnTarget = availableTargets[i];
                    }
                }
            }
            else
            {
                ClearLockOnTargets();
                player.playerNetworkManager.isLockOn.Value = false;
            }

        }

    }

    public void SetLockOnCameraHeight()
    {
        StopCameraHeightCoroutine();

        if (player == null)
            return;

        float targetHeight = player.playerCombatManager.currentTarget != null
            ? lockedCameraHeight
            : unlockedCameraHeight;
        Vector3 targetLocalPosition = new Vector3(cameraPivotTransform.localPosition.x, targetHeight);

        if (Vector3.Distance(cameraPivotTransform.localPosition, targetLocalPosition) <= 0.01f)
            return;

        cameraLockOnCoroutine = StartCoroutine(SetCameraHeight());
    }

    public void StopCameraHeightCoroutine()
    {
        if (cameraLockOnCoroutine == null)
            return;

        StopCoroutine(cameraLockOnCoroutine);
        cameraLockOnCoroutine = null;
    }

    public void ClearLockOnTargets()
    {
        leftLockOnTarget = null;
        rightLockOnTarget = null;
        nearestLockOnTarget = null;
        availableTargets.Clear();
    }

    public IEnumerator WaitThenFindNewTarget()
    {
        while (player != null && player.isPerformingAction && !player.playerNetworkManager.isAiming.Value)
        {
            yield return null;
        }

        if (player == null || player.playerNetworkManager.isAiming.Value)
            yield break;

        ClearLockOnTargets();
        HandleLocatingLockOnTargets();

        if (nearestLockOnTarget != null)
        {
            player.playerCombatManager.SetTarget(nearestLockOnTarget);
            player.playerNetworkManager.isLockOn.Value = true;
        }

        yield return null;
    }

    private IEnumerator SetCameraHeight()
    {
        Vector3 velocity = Vector3.zero;

        while (player != null)
        {
            float targetHeight = player.playerCombatManager.currentTarget != null
                ? lockedCameraHeight
                : unlockedCameraHeight;
            Vector3 targetCameraHeight = new Vector3(cameraPivotTransform.localPosition.x, targetHeight);

            if (Vector3.Distance(cameraPivotTransform.localPosition, targetCameraHeight) <= 0.01f)
                break;

            if (player.playerCombatManager.currentTarget != null)
            {
                cameraPivotTransform.localPosition =
                    Vector3.SmoothDamp(cameraPivotTransform.localPosition, targetCameraHeight, ref velocity, setCameraHeightSpeed);
                cameraPivotTransform.localRotation =
                    Quaternion.Slerp(cameraPivotTransform.localRotation, Quaternion.identity, lockOnTargetFollowSpeed);
            }
            else
            {
                cameraPivotTransform.localPosition =
                    Vector3.SmoothDamp(cameraPivotTransform.localPosition, targetCameraHeight, ref velocity, setCameraHeightSpeed);
            }

            yield return null;
        }

        if (player != null)
        {
            float finalHeight = player.playerCombatManager.currentTarget != null
                ? lockedCameraHeight
                : unlockedCameraHeight;
            cameraPivotTransform.localPosition = new Vector3(cameraPivotTransform.localPosition.x, finalHeight);

            if (player.playerCombatManager.currentTarget != null)
                cameraPivotTransform.localRotation = Quaternion.identity;
        }

        yield return null;
    }
}
