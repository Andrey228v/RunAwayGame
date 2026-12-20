using UnityEngine;

[CreateAssetMenu(fileName = "LevelConfig", menuName = "Game/Level Configuration")]
public class LevelConfig : ScriptableObject
{
    [Header("Level Identification")]
    [Tooltip("Permanent save key. Changing this requires a save migration.")]
    [SerializeField] private string _levelId;
    [SerializeField] private string _levelName;
    [SerializeField] private string _sceneName;

    [Header("Achievements")]
    [SerializeField] private string _startAchievementId;
    [SerializeField] private string _finishAchievementId;

    [Header("Spawn Settings")]
    [SerializeField] private Vector3 _startPoint;
    [SerializeField] private Vector3 _finishPoint;
    [SerializeField] private Vector3 _playerStartRotation;

    public string LevelId => _levelId;
    public string LevelName => _levelName;
    public string SceneName => _sceneName;
    public string StartAchievementId => _startAchievementId;
    public string FinishAchievementId => _finishAchievementId;
    public Vector3 StartPosition => _startPoint;
    public Quaternion PlayerStartRotation => Quaternion.Euler(_playerStartRotation);
    public Vector3 StartRotationEuler => _playerStartRotation;
    public Vector3 FinishPosition => _finishPoint;
}
