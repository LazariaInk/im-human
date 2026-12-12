using System;
using ImHuman.Match;
using UnityEditor;
using UnityEngine;

namespace ImHuman.EditorTools
{
    public sealed class MatchFlowPreviewWindow : EditorWindow
    {
        private MatchFlow flow;

        [MenuItem("I'm Human/Match Flow Preview")]
        private static void Open()
        {
            GetWindow<MatchFlowPreviewWindow>("Match Flow");
        }

        private void OnEnable()
        {
            flow = new MatchFlow();
        }

        private void OnGUI()
        {
            if (flow == null)
                flow = new MatchFlow();

            EditorGUILayout.HelpBox(
                "Editor-only phase walkthrough. No networking, AI, voting, scoring or scene effects. " +
                "At Results, choose a branch manually; blackout frequency and match length remain TBD.",
                MessageType.Info);

            EditorGUILayout.LabelField("Current phase", flow.Phase.ToString(), EditorStyles.boldLabel);
            EditorGUILayout.Space();

            foreach (MatchPhase next in Enum.GetValues(typeof(MatchPhase)))
            {
                using (new EditorGUI.DisabledScope(!flow.CanTransitionTo(next)))
                {
                    if (GUILayout.Button(next.ToString()))
                    {
                        flow.TransitionTo(next);
                        // Apply one transition per GUI event; don't cascade through later buttons.
                        GUIUtility.ExitGUI();
                    }
                }
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Reset walkthrough"))
                flow = new MatchFlow();
        }
    }
}
