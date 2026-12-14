using UnityEngine;

// Starts only the mode chosen at the station. The tutorial owns its individual lessons.
public class MarchingEntry : MonoBehaviour
{
    [SerializeField] private MarchingDifficultySettings difficulty;
    [SerializeField] private MarchingSequence sequence;
    [SerializeField] private MarchingTutorial tutorial;

    private void Start()
    {
        if (difficulty.IsTutorial) tutorial.BeginTutorial();
        else sequence.RestartExercise();
    }
}
