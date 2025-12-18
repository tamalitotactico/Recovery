using UnityEngine;

public class ArmController : MonoBehaviour
{
    public enum AimMode { Mouse, TargetPoint }
    public enum ArmPose { Default, Ranged, Melee, Spear }

    [Header("Referencias")]
    public Transform armBone;
    public Camera mainCamera;
    public Transform targetPoint;

    [Header("Ajustes Generales")]
    public AimMode aimMode = AimMode.Mouse;
    public bool freezed = false;

    [Header("Poses de Arma")]
    public ArmPose currentPose = ArmPose.Default;

    [System.Serializable]
    public class ArmPoseSettings
    {
        public string name;
        public float rotationOffset;
        public Vector3 localPositionOffset;
    }

    [Header("Configuraciones por Pose")]
    public ArmPoseSettings defaultPose = new ArmPoseSettings { name = "Default", rotationOffset = 0f, localPositionOffset = Vector3.zero };
    public ArmPoseSettings rangedPose = new ArmPoseSettings { name = "Ranged", rotationOffset = -10f, localPositionOffset = new Vector3(0.05f, 0.02f, 0) };
    public ArmPoseSettings meleePose = new ArmPoseSettings { name = "Melee", rotationOffset = 15f, localPositionOffset = new Vector3(-0.03f, -0.01f, 0) };
    public ArmPoseSettings spearPose = new ArmPoseSettings { name = "Spear", rotationOffset = -25f, localPositionOffset = new Vector3(0.1f, 0.05f, 0) };

    private ArmPoseSettings activeSettings;

    void OnEnable()
    {
        ApplyPoseSettings(currentPose);
    }

    void OnValidate()
    {
        // Esto hace que el cambio se vea reflejado en el editor sin ejecutar el juego
        ApplyPoseSettings(currentPose);
    }

    void Start()
    {
        ApplyPoseSettings(currentPose);
    }

    void Update()
    {
        if (freezed || armBone == null) return;

        // Pruebas manuales
        if (Input.GetKeyDown(KeyCode.Alpha1)) SetPose(ArmPose.Default);
        if (Input.GetKeyDown(KeyCode.Alpha2)) SetPose(ArmPose.Ranged);
        if (Input.GetKeyDown(KeyCode.Alpha3)) SetPose(ArmPose.Melee);
        if (Input.GetKeyDown(KeyCode.Alpha4)) SetPose(ArmPose.Spear);

        Vector3 targetPos = Vector3.zero;

        // --- Seleccionar modo de apuntado ---
        if (aimMode == AimMode.Mouse && mainCamera != null)
        {
            targetPos = mainCamera.ScreenToWorldPoint(Input.mousePosition);
            targetPos.z = 0;
        }
        else if (aimMode == AimMode.TargetPoint && targetPoint != null)
        {
            targetPos = targetPoint.position;
        }
        else return;

        // --- Calcular dirección y rotación ---
        Vector3 dir = targetPos - armBone.position;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        // --- Aplicar rotación según orientación ---
        if (transform.localScale.x < 0)
        {
            angle += 180f;
            armBone.rotation = Quaternion.Euler(0, 0, angle - activeSettings.rotationOffset);
        }
        else
        {
            armBone.rotation = Quaternion.Euler(0, 0, angle + activeSettings.rotationOffset);
        }

        // --- Aplicar offset ---
        armBone.localPosition = activeSettings.localPositionOffset;
    }

    public void SetPose(ArmPose newPose)
    {
        if (currentPose == newPose) return;
        currentPose = newPose;
        ApplyPoseSettings(newPose);
        Debug.Log($"[ArmController] Pose cambiada a: {newPose}");
    }

    private void ApplyPoseSettings(ArmPose pose)
    {
        switch (pose)
        {
            case ArmPose.Ranged: activeSettings = rangedPose; break;
            case ArmPose.Melee:  activeSettings = meleePose; break;
            case ArmPose.Spear:  activeSettings = spearPose; break;
            default:             activeSettings = defaultPose; break;
        }

        if (armBone != null)
        {
            armBone.localPosition = activeSettings.localPositionOffset;
            armBone.localRotation = Quaternion.Euler(0, 0, activeSettings.rotationOffset);
        }
    }
}
