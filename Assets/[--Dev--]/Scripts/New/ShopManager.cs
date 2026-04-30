
using MoreMountains.NiceVibrations;
using UnityEngine;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    public Sprite Selecte, UnSelect;

    public Image Ball, Tube;

    public GameObject BallSection, TubeSection;


   

    private void OnEnable()
    {
        ShopSelection(0);
    }

    public void ShopSelection(int i)
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

        switch (i)
        {
            case 0: // Ball
                Ball.sprite = Selecte;
                Tube.sprite = UnSelect;

                BallSection.SetActive(true);
                TubeSection.SetActive(false);
                break;
            case 1: // Tube
                Ball.sprite = UnSelect;
                Tube.sprite = Selecte;

                BallSection.SetActive(false);
                TubeSection.SetActive(true);
                break;
           
            default:
                break;
        }
    }


}


