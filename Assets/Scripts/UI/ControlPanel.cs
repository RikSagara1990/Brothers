using GoldenBoy.Extension;
using UnityEngine;
using UnityEngine.UI;

public class ControlPanel : MonoBehaviour
{
    [SerializeField] private Button _buildingButton;

    private bool _initialized;

    private void OnEnable()
    {
        if (!_initialized)
            Initialized();
    }

    private void Initialized()
    {
        //_buildingButton.SetOnClick(ev =>)
    }
}
