using UnityEngine;
using DG.Tweening;

public class MassageHandler : MonoBehaviour
{
RectTransform rectTransform;

    void OnEnable()
    {
      rectTransform = GetComponent<RectTransform>();
             rectTransform.DOAnchorPos(Vector3.up * -150f, 0.5f).SetEase(Ease.OutBack).OnComplete(() =>
             {

      Invoke(nameof(DisapearMassage), 2f);
             });
    }

    void DisapearMassage()
    {
       rectTransform.DOAnchorPos(Vector3.up * 300f, 0.5f).SetEase(Ease.InBack).OnComplete(() => gameObject.SetActive(false));
    }

    
}
