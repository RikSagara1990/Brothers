using UnityEditor;
using UnityEngine;

public class DownloadGoogleData : EditorWindow
{
    private string _tableUrl = "";
    [MenuItem("GoldenBoy/GoogleData")]
    private static void CreateWindow()
    {
        DownloadGoogleData window = GetWindow<DownloadGoogleData>();

        window.GetCurrentUrl();
        window.Show();
        window.titleContent.text = "Google Sheets tools";
    }

    private void OnGUI()
    {
        _tableUrl = EditorGUILayout.TextField("Google sheet URL:", _tableUrl);
        if (StatsSync.instance != null && StatsSync.instance.loading)
        {
            GUIStyle statusStyle = new GUIStyle(EditorStyles.label);
            statusStyle.normal.textColor = Color.green;
            GUILayout.Label("Loading...", statusStyle);
            return;
        }

        if (GUILayout.Button("Download"))
        {
            StatsSync.Download(_tableUrl);
        }
    }

    private void GetCurrentUrl()
    {
        if (StatsSync.instance != null && !string.IsNullOrEmpty(StatsSync.instance.tableUrl))
            _tableUrl = StatsSync.instance.tableUrl;

        if (string.IsNullOrEmpty(_tableUrl))
            _tableUrl = CloudConnectorEditor.SpreadsheetId;
    }
}
