
using System;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class SleekLevelTileUI : MonoBehaviour, IPointerClickHandler
{
    public event Action<SleekLevelTileUI> SleekClicked;

    [SerializeField] private TMPro.TextMeshProUGUI _sleekTxt;
    [SerializeField] private GameObject _sleekCompleteMark;
    [SerializeField] private GameObject _sleekLockMark;
    [SerializeField] private Image _sleekFillImg;
    [SerializeField] private Sprite _sleekUnlockSprite;
    [SerializeField] private Sprite _sleekLockSprite;
    [SerializeField] private Sprite _currantSprite;


    private SleekViewModel _sleekViewModel;


    public SleekViewModel MViewModel
    {
        get => _sleekViewModel;
        set
        {
            _sleekTxt.text = value.SleekLevel.Number.ToString();
            _sleekTxt.gameObject.SetActive(!value.SleekLocked);
            _sleekFillImg.sprite = value.SleekLocked ? _sleekLockSprite : _sleekUnlockSprite;
            _sleekCompleteMark.SetActive(value.SleekCompleted);
            _sleekLockMark.SetActive(value.SleekLocked);
            _sleekViewModel = value;


            //UnityEngine.Debug.Log(" < === Get Complate Level === > " + SleekResourceManager.GetCompletedLevel(StaticData.CurrantGameMode));
            if ((SleekResourceManager.GetCompletedLevel((GameMode)StaticData.CurrantGameModeCount)+1) == (value.SleekLevel.Number ))
            {
                _sleekFillImg.sprite = _currantSprite;
                UnityEngine.Debug.Log( " Number == > " + value.SleekLevel.Number);

            }

         

        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
       UnityEngine. Debug.Log("On Pointer Click == > ");
        SleekClicked?.Invoke(this);
    }

    public struct SleekViewModel
    {
        public LevelType SleekLevel { get; set; }
        public bool SleekLocked { get; set; }
        public bool SleekCompleted { get; set; }
    }
}
