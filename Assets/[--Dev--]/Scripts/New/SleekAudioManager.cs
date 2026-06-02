
using MoreMountains.NiceVibrations;
using UnityEngine;
using UnityEngine.UI;

public class SleekAudioManager : MonoBehaviour
{
    public static SleekAudioManager instance;

    [SerializeField] private AudioSource musicSourceInstance;
    public static AudioSource MusicSource { get; private set; }
    public Sprite[] ToggleImage;
    public Image MusicToggleImage;
    public Image SoundToggleImage;
    public Image VibrationImage;

    void Awake()
    {
        MusicSource = musicSourceInstance;
        if (instance == null)
        {
            instance = this;
        }
      
        MusicOnOff(StaticData.IsSleekMusicEnabled);

        MusicToggleImage.sprite = ToggleImage[StaticData.IsSleekMusicEnabled ? 0 : 1];
        SoundToggleImage.sprite = ToggleImage[StaticData.IsSleekSoundEnabled ? 0 : 1];
        VibrationImage.sprite = ToggleImage[StaticData.IsSleekVibrationEnabled ? 0 : 1];

    }

    static void MusicOnOff(bool value)
    {
        MusicSource.mute = !value;

        if (value)
        {
            MusicSource.Play();
        }
        else
        {
            MusicSource.Pause(); 
        }
    }

    public void MusicToggleButton() // Music
    {
           if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

       StaticData.IsSleekMusicEnabled = !StaticData.IsSleekMusicEnabled;
        MusicToggleImage.sprite = ToggleImage[StaticData.IsSleekMusicEnabled ? 0 : 1];
        Debug.Log("Music : = = > " + StaticData.IsSleekMusicEnabled);
        MusicOnOff(StaticData.IsSleekMusicEnabled);

    }

    public void SoundToggleButton() // Sound
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);
            StaticData.BtnClickSoundAction?.Invoke();

        StaticData.IsSleekSoundEnabled = !StaticData.IsSleekSoundEnabled;
        SoundToggleImage.sprite = ToggleImage[StaticData.IsSleekSoundEnabled ? 0 : 1];
        Debug.Log("Sound : = = > " + StaticData.IsSleekSoundEnabled);
    }

    public void VibrationToggleButton() // Vibration
    {
        if (StaticData.IsSleekVibrationEnabled)
               MMVibrationManager.Haptic(HapticTypes.Selection, false, true, this);

            StaticData.BtnClickSoundAction?.Invoke();

        StaticData.IsSleekVibrationEnabled = !StaticData.IsSleekVibrationEnabled;

        VibrationImage.sprite = ToggleImage[StaticData.IsSleekVibrationEnabled ? 0 : 1];
        Debug.Log("Vibration : = = > " + StaticData.IsSleekVibrationEnabled);
    }
}