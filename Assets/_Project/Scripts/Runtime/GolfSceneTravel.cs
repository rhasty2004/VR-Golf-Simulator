using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads the driving range or putting practice scene.
/// The scene names can be set in the Inspector.
/// </summary>
public class GolfSceneTravel : MonoBehaviour
{
    [SerializeField] private string drivingRangeScene = "CarsonMerck";
    [SerializeField] private string puttingScene = "PuttingPractice";

    public void GoToDrivingRange()
    {
        SceneManager.LoadScene(drivingRangeScene);
    }

    public void GoToPuttingGreen()
    {
        SceneManager.LoadScene(puttingScene);
    }
}