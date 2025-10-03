using UnityEditor;
using UnityEngine;

public class DownloadGoogleData : EditorWindow
{
    private StatsSync.DownloadState _tableType;
    [MenuItem("GoldenBoy/GoogleData")]
    private static void CreateWindow()
    {
        DownloadGoogleData window = GetWindow<DownloadGoogleData>();

        window.Show();
        window.titleContent.text = "Google Sheets tools";
    }

    private void OnGUI()
    {
        _tableType = (StatsSync.DownloadState)EditorGUILayout.EnumPopup("Data Source:", _tableType);;
        if (StatsSync.instance != null && StatsSync.instance.loading)
        {
            GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
            statusStyle.normal.textColor = Color.green;
            GUILayout.Label("Loading...", statusStyle);
            return;
        }

        if (GUILayout.Button("Download"))
        {
            if(_tableType == StatsSync.DownloadState.None)
                _tableType = StatsSync.DownloadState.Balance;
            StatsSync.Download(_tableType);
        }
    }
}
