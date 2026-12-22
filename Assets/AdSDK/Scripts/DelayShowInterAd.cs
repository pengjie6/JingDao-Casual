using System.Collections;
using UnityEngine;

/// <summary>
/// 结算界面显示后延时展示插屏广告；界面隐藏或回到大厅时自动取消。
/// </summary>
public class DelayShowInterAd : MonoBehaviour
{
    public float delayTime = 3f;
    private Coroutine delay;

    private void OnEnable()
    {
        if (delay != null)
        {
            StopCoroutine(delay);
            delay = null;
        }

        // 大厅里两个结算界面初始化隐藏时会触发 OnEnable，这里不启动计时，避免误播插屏
        if (IsInLobby())
            return;

        delay = StartCoroutine(ShowInterAd());
    }

    private void OnDisable()
    {
        if (delay != null)
        {
            StopCoroutine(delay);
            delay = null;
        }
    }

    private static bool IsInLobby()
    {
        var ui = _Content.InGame.Managers.UIManager.Instance;
        return ui != null && ui.MainMenu != null && ui.MainMenu.IsShown;
    }

    private IEnumerator ShowInterAd()
    {
        yield return new WaitForSecondsRealtime(delayTime);
        // 等待期间若已回到大厅或界面被隐藏，不再展示
        if (!gameObject.activeInHierarchy || IsInLobby())
            yield break;

        if (AdManager.Instance == null)
        {
            Debug.LogWarning("[插屏] AdManager 未初始化，跳过本次插屏");
            yield break;
        }

        AdManager.Instance.ShowInterstitialAd();
    }
}
