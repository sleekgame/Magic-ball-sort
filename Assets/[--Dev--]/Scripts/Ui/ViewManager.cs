using System;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class ViewManager : MonoBehaviour
{
    static ViewManager _instance;

    static View m_currentView;

    static Dictionary<Type, View> m_viewsDict = new Dictionary<Type, View>();

    static readonly Stack<View> m_history = new Stack<View>();

    [Space]
    [SerializeField] Image m_loadImg;

    void Awake()
    {
        _instance = this;
    }

    public void Init(View[] allViews)
    {
        m_viewsDict.Clear();

        for (int i = 0; i < allViews.Length; i++)
        {
            if (m_viewsDict.ContainsKey(allViews[i].GetType()) == false) m_viewsDict.Add(allViews[i].GetType(), allViews[i]);
        }

        foreach (var item in allViews)
        {
            item.Init();
            item.gameObject.SetActive(false);
        }
    }

    public static void ShowPanel<T>(Action callback = null, bool isShowFade = true) where T : View
    {
        if (isShowFade) FadeAnimation(() => Show<T>(callback));
        else Show<T>(callback);
    }

    public static void FadeAnimation(Action callback) => _instance.StartCoroutine(_instance.FadeAnimationCR(callback));

    IEnumerator FadeAnimationCR(Action callback)
    {
        m_loadImg.DOFade(0, 0);
        yield return new WaitForEndOfFrame();

        m_loadImg.gameObject.SetActive(true);
        m_loadImg.DOFade(1, 0.2f);
        yield return new WaitForSeconds(0.2f);

        callback?.Invoke();

        m_loadImg.DOFade(0, 0.2f);
        yield return new WaitForSeconds(0.2f);
        m_loadImg.gameObject.SetActive(false);
    }

    public static T GetView<T>() where T : View
    {
        if (m_viewsDict.TryGetValue(typeof(T), out View view)) return view as T;
        return null;
    }

    public static T Show<T>(Action callback) where T : View
    {
        T view = GetView<T>();
        if (view != null)
        {
            Show(view);
            callback?.Invoke();
            return view;
        }
        return null;
    }

    public static T ShowOverlay<T>(bool _isFadeAnimation = false) where T : View
    {
        T view = GetView<T>();

        if (view != null)
        {
            if (_isFadeAnimation) FadeAnimation(() => view.Show());
            else view.Show();
            return view;
        }

        return null;
    }

    public static void ShowLast(bool _isFadeAnimation = false)
    {
        if (m_history.Count == 0) return;

        if (_isFadeAnimation) FadeAnimation(() => Show(m_history.Pop(), false));
        else Show(m_history.Pop(), false);
    }

    public static void ShowOverlay(View view)
    {
        if (view != null) view.Show();
    }

    public static void Show(View view, bool remember = true)
    {
        if (m_currentView != null)
        {
            if (remember) m_history.Push(m_currentView);
            m_currentView.Hide();
        }

        view.Show();
        m_currentView = view;
    }
}