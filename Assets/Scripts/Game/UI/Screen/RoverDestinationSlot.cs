using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class RoverDestinationSlot : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI _villageNameText;
    [SerializeField] private TextMeshProUGUI _distanceText;
    [SerializeField] private TextMeshProUGUI _travelTimeText;
    [SerializeField] private Button _travelButton;

    private RoverTravelUI _screen;
    private VillageDestination _village;

    private void Awake()
    {
        if (_travelButton != null)
        {
            _travelButton.onClick.AddListener(Travel);
        }
    }

    public void Show(RoverTravelUI screen, VillageDestination village, float distance, float travelHours)
    {
        _screen = screen;
        _village = village;
        gameObject.SetActive(true);

        if (_villageNameText != null)
        {
            _villageNameText.text = village.DestinationName;
        }

        if (_distanceText != null)
        {
            _distanceText.text = $"Distance: {distance:0} m";
        }

        if (_travelTimeText != null)
        {
            _travelTimeText.text = $"Travel time: {travelHours:0.0} h";
        }
    }

    public void Hide()
    {
        _screen = null;
        _village = null;
        gameObject.SetActive(false);
    }

    private void Travel()
    {
        _screen?.TravelTo(_village);
    }
}
