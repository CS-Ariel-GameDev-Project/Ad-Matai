using UnityEngine;

// Loads the base HUD's data and saves explicit updates to that data.
// Keeping this separate lets temporary PlayerExperience components remain unsaved.
[RequireComponent(typeof(PlayerExperience))]
public class PlayerExperiencePersistence : MonoBehaviour
{
    private PlayerExperience experience;

    private void Awake()
    {
        experience = GetComponent<PlayerExperience>();
        if (PlayerProgressStore.HasSavedProgress)
            experience.SetProgress(PlayerProgressStore.Rank, PlayerProgressStore.Experience);
    }

    private void OnEnable() => experience.Changed += Save;
    private void OnDisable() => experience.Changed -= Save;

    private void Save() => PlayerProgressStore.SaveProgress(experience.Rank, experience.Experience);
}
