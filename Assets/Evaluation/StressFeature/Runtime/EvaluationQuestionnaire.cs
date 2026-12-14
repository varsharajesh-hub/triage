using System;

namespace Mci.Evaluation
{
    // Six NASA-TLX dimensions, collected after the task. This is Raw TLX:
    // equal weights, not the original 15-pair weighting procedure.
    public static class EvaluationQuestionnaire
    {
        public static readonly string[] Names = {
            "Mental demand", "Physical demand", "Temporal demand",
            "Performance", "Effort", "Frustration"
        };
        public static readonly string[] Keys = {
            "mental_demand", "physical_demand", "temporal_demand",
            "performance_poor", "effort", "frustration"
        };
        public static readonly string[] Questions = {
            "How much mental and perceptual activity was required (thinking, deciding, calculating, remembering, looking, searching)?",
            "How much physical activity was required (pushing, pulling, turning, controlling, activating)?",
            "How much time pressure did you feel due to the rate or pace at which the tasks or task elements occurred?",
            "How successful do you think you were in accomplishing the goals of the task? How satisfied were you with your performance?",
            "How hard did you have to work (mentally and physically) to accomplish your level of performance?",
            "How insecure, discouraged, irritated, stressed and annoyed versus secure, gratified, content, relaxed and complacent did you feel during the task?"
        };
        public static string Anchors(int index) => index == 3
            ? "0 = Good performance                              100 = Poor performance"
            : "0 = Low                                             100 = High";

        public static void Validate(int value)
        {
            if (value < 0 || value > 100 || value % 5 != 0)
                throw new ArgumentOutOfRangeException(nameof(value), "Choose 0 to 100 in steps of 5.");
        }

        // The visibility contract is shared by the desktop and XR presentations.
        // No questionnaire, backdrop, or invisible raycast surface during the task.
        public static bool ShowForm(EvaluationRun run, bool saved)
        {
            if (run == null) return false;
            return run.status == "awaiting_baseline" || run.status == "awaiting_post_rating" ||
                run.status == "awaiting_workload" ||
                (!saved && (run.status == "completed" || run.status == "completed_with_issues" || run.status == "interrupted"));
        }
    }
}
