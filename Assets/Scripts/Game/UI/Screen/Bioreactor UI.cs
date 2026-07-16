using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class BioreactorUI : BasePanelController
{
    [SerializeField] private Slider _progressSlider;
    [SerializeField] private TextMeshProUGUI _progressText;
    [SerializeField] private StorageController _storageController;
    [SerializeField] private AutoRotating _autoRotating;
    private Bioreactor _bioreactor;

    private void Update()
    {
        if (_bioreactor != null && _progressSlider != null)
        {
            _progressSlider.value = _bioreactor.Progress;
            _progressText.text = $"THERMAL LOAD LIMIT: {Mathf.RoundToInt(_bioreactor.Progress * 100)}% / 100%";

            if (_autoRotating != null)
            {
                if (_bioreactor.IsGeneratingPower)
                {
                    _autoRotating.ResumeRotating();
                }
                else
                {
                    _autoRotating.StopRotating();
                }
            }
        }
    }

    public override void Show(object[] data = null)
    {
        base.Show(data);
        if (data != null && data.Length > 0)
        {
            _bioreactor = data[0] as Bioreactor;
            if (_bioreactor != null)
            {
                _bioreactor.FuelStorage.ProceedStorage(_storageController);
                UpdateScreen(_bioreactor.Progress);
            }
        }
    }

    public void UpdateScreen(float progress)
    {
        _progressSlider.value = progress;
    }
}
