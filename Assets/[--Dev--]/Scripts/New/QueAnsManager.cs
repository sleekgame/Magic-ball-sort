using UnityEngine;

public class QueAnsManager : MonoBehaviour
{
    [SerializeField] GameObject[] Marks;

    public void SelectOption(int i)
    {
        foreach (var item in Marks)
            item.SetActive(false);
   
        Marks[i].SetActive(true);
    }
}
