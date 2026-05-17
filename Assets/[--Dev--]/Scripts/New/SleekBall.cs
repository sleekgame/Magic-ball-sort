// /*
// Created by Darsan
// */

using System;
using System.Collections;
using UnityEngine;

public class SleekBall : MonoBehaviour
{
    [SerializeField] private int Sleek_groupId;
    [SerializeField] private SpriteRenderer Sleek_renderer;
        [SerializeField] private BallSkins[] _ballSkins;
    public int GroupId
    {
        get => Sleek_groupId;
        set
        {
            Sleek_groupId = value;

                Sleek_renderer.sprite = _ballSkins[StaticData.CurrantBallIndex]._groupSprites[value];
            
        }
    }

    private IEnumerator MoveBallEnumerator(Vector2 target)
    {
        var startPoint = transform.position;

        yield return SleekSimpleCoroutine.Sleek_LerpNormalizedEnumerator(n => transform.position = Vector2.Lerp(startPoint, target, n),
            targetNormalized: 1.5f, lerpSpeed: 8);
        transform.position = target;
    }

    private IEnumerator MoveBallEnumerator(params Vector2[] targetPath)
    {

        
        foreach (var vector2 in targetPath)
        {
            yield return MoveBallEnumerator(vector2);
        }
    }

    private IEnumerator MoveBallEnumerator(float delay, params Vector2[] targetPath)
    {
        if (delay > 0)
            yield return new WaitForSeconds(delay);

        yield return MoveBallEnumerator(targetPath);
    }

    public void Move(params Vector2[] targetPath)
    {
        if (targetPath.Length == 0)
            return;
            
           

        StopAllCoroutines();
        StartCoroutine(MoveBallEnumerator(targetPath));
    }

    public void MoveWithDelay(float delay, params Vector2[] targetPath)
    {
        if (targetPath.Length == 0)
            return;

        StopAllCoroutines();
        StartCoroutine(MoveBallEnumerator(delay, targetPath));
    }
}

[Serializable]
public class BallSkins
{
       public Sprite[] _groupSprites = new Sprite[0];
    
}
