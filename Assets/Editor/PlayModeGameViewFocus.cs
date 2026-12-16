using UnityEditor;
using UnityEngine;

namespace SimulationCourse.EditorTools
{
    /// <summary>
    /// При входе в Play Mode переводит фокус на Game view. По умолчанию Input System
    /// отправляет клавиатуру в игру только когда Game view в фокусе; без этого
    /// W/A/S/D, Q/E и Space не работают, хотя HUD рисуется.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayModeGameViewFocus
    {
        static PlayModeGameViewFocus()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode)
                EditorApplication.delayCall += FocusGameView;
        }

        private static void FocusGameView()
        {
            System.Type gameViewType = System.Type.GetType("UnityEditor.GameView,UnityEditor");
            if (gameViewType == null) return;

            EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
            if (gameView != null) gameView.Focus();
        }
    }
}
