using UnityEngine;

public class GameFlowManager : MonoBehaviour
{
    public bool GameIsEnding;

    public static GameFlowManager Instance { get; private set; }

    void Awake()
    {
        Instance = this;
    }
}
