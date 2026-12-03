using HutongGames.PlayMaker;
using TMPro;
using UnityEngine;

public class SessionDetailsDisplay : MonoBehaviour
{
    [SerializeField] private PlayMakerFSM lifecycleFsm;
    [SerializeField] private TMP_Text detailsText;

    private void Update()
    {
        if (lifecycleFsm == null || detailsText == null)
            return;

        var vars = lifecycleFsm.FsmVariables;

        var profile = vars.GetFsmString("ProfileId");
        var world = vars.GetFsmString("WorldId");
        var day = vars.GetFsmInt("StudyDay");
        var session = vars.GetFsmInt("SessionNumber");
        var mode = vars.GetFsmString("SelectedMode");
        var run = vars.GetFsmString("RunId");

        detailsText.text =
            "Dummy QA session\n" +
            "Profile: " + ValueOrPending(profile) + "\n" +
            "World: " + ValueOrPending(world) + "\n" +
            "Study day: " + (day != null ? day.Value.ToString() : "missing") + "\n" +
            "Session: " + (session != null ? session.Value.ToString() : "missing") + "\n" +
            "Mode: " + ValueOrPending(mode) + "\n" +
            "Run ID: " + ValueOrPending(run);
    }

    private static string ValueOrPending(FsmString value)
    {
        return value == null || string.IsNullOrWhiteSpace(value.Value)
            ? "Not selected yet"
            : value.Value;
    }
}
