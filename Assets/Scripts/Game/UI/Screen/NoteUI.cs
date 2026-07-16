using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

public class NoteUI : BasePanelController
{
    [SerializeField] private StorageController _storageController;
    [SerializeField] private Sprite ImportSprite;
    [SerializeField] private Sprite ExportSprite;
    [SerializeField] private Sprite OffSprite;
    [Tooltip("Order must match Note links: Left, Right, Forward, Back.")]
    [SerializeField] private List<Button> _modeButtons = new List<Button>();
    [SerializeField] private List<TextMeshProUGUI> _connectChestName = new List<TextMeshProUGUI>();

    [Tooltip("Order must match Note links: Left, Right, Forward, Back.")]
    [SerializeField] private List<Image> _linkModeImages = new List<Image>();
    [SerializeField] private Sprite _importSprite;
    [SerializeField] private Sprite _exportSprite;
  
    private Note _note;

    private void Awake()
    {
        BindButtons();
    }

    public override void Show(object[] data = null)
    {
        base.Show(data);
        if (data != null && data.Length > 0)
        {
            _note = data[0] as Note;
            if (_note != null)
            {
                _note.RefreshAdjacentChests();

                if (_note.Storage != null && _storageController != null)
                {
                    _note.Storage.ProceedStorage(_storageController);
                }

                RefreshAllLinks();
            }
        }
    }

    public override void Hide()
    {
        if (_storageController != null && _storageController.CurrentChest != null)
        {
            _storageController.CloseStorage();
        }

        _note = null;
        base.Hide();
    }

    public void CycleLinkMode(int linkIndex)
    {
        if (_note == null || linkIndex < 0 || linkIndex >= Note.LinkCount)
        {
            return;
        }

        Note.NoteMode current = _note.GetLinkMode(linkIndex);
        Note.NoteMode next = current switch
        {
            Note.NoteMode.Off => Note.NoteMode.Import,
            Note.NoteMode.Import => Note.NoteMode.Export,
            _ => Note.NoteMode.Off
        };

        _note.SetLinkMode(linkIndex, next);
        RefreshLink(linkIndex);
    }

    public void RefreshAllLinks()
    {
        for (int i = 0; i < Note.LinkCount; i++)
        {
            RefreshLink(i);
        }
    }

    private void RefreshLink(int linkIndex)
    {
        Chest connectedChest = _note != null ? _note.GetConnectedChest(linkIndex) : null;

        if (linkIndex < _connectChestName.Count && _connectChestName[linkIndex] != null)
        {
            _connectChestName[linkIndex].text = connectedChest != null
                ? GetDisplayName(connectedChest.gameObject.name)
                : "Not Connected";
        }

        if (linkIndex >= _modeButtons.Count || _modeButtons[linkIndex] == null)
        {
            return;
        }

        Button button = _modeButtons[linkIndex];
        bool hasConnection = connectedChest != null;
        button.interactable = hasConnection;

        Note.NoteMode mode = hasConnection && _note != null
            ? _note.GetLinkMode(linkIndex)
            : Note.NoteMode.Off;
        button.image.sprite = GetModeSprite(mode);

        RefreshModeIcon(linkIndex, mode, hasConnection);
    }

    private void BindButtons()
    {
        for (int i = 0; i < _modeButtons.Count && i < Note.LinkCount; i++)
        {
            Button button = _modeButtons[i];
            if (button == null)
            {
                continue;
            }

            int capturedIndex = i;
            button.onClick.AddListener(() => CycleLinkMode(capturedIndex));
        }
    }

    private Sprite GetModeSprite(Note.NoteMode mode)
    {
        return mode switch
        {
            Note.NoteMode.Import => ImportSprite,
            Note.NoteMode.Export => ExportSprite,
            _ => OffSprite
        };
    }

    private void RefreshModeIcon(int linkIndex, Note.NoteMode mode, bool hasConnection)
    {
        if (linkIndex >= _linkModeImages.Count || _linkModeImages[linkIndex] == null)
        {
            return;
        }

        Image modeImage = _linkModeImages[linkIndex];
        Sprite modeSprite = mode switch
        {
            Note.NoteMode.Import => _importSprite,
            Note.NoteMode.Export => _exportSprite,
            _ => null
        };

        modeImage.sprite = modeSprite;
        modeImage.enabled = hasConnection && modeSprite != null;
    }

    private static string GetDisplayName(string objectName)
    {
        return objectName.Replace("(Clone)", string.Empty).Trim();
    }
}
