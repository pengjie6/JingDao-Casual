using _Content.Data;
using _Content.InGame.Managers;
using Common.UI;
using TMPro;
using UnityEngine;

namespace _Content.InGame.UI.Main
{
	public class DefeatUi: UIViewWrapper
	{
		[SerializeField] private TextMeshProUGUI _enemiesCount;
		[SerializeField] private TextMeshProUGUI _characterLevel;
		[SerializeField] private GameObject _reviveButton;
		[SerializeField] private GameObject _restartButton;

		/// <summary>本次复活是否已经处理过，防止重复触发复活。</summary>
		private bool _reviveHandled;

		public override void ShowView(bool force = false)
		{
			_reviveHandled = false;
			base.ShowView(force);
			UpdateInformation();
		}

		private void UpdateInformation()
		{
			_characterLevel.text = PlayerData.Instance.CurrentCharacterLevel.ToString();
			_enemiesCount.text = EnemyManager.Instance.GetDefeatedEnemyCount().ToString();
			_reviveButton.SetActive(GameplayManager.Instance.CanReviveThisRun);
		}

		/// <summary>
		/// 死亡界面的「复活」按钮。
		/// 有库存次数：直接扣一次，免广告复活；
		/// 没库存：打开 AdConfirm 广告确认面板，走 AdManager 播激励视频，看完才复活。
		/// </summary>
		public void OnRevive()
		{
			var gameplay = GameplayManager.Instance;
			if (!gameplay.CanReviveThisRun || _reviveHandled)
				return;

			// 有库存：直接从次数里扣，不看广告
			if (gameplay.TryConsumeReviveChance())
			{
				ReviveOnce();
				return;
			}

			// 没库存：走 AdManager 的激励视频确认面板（AdConfirm 内部调用 AdManager.ShowRewardedVideoAd）。
			// 只有看完广告回调成功才会执行 ReviveOnce；广告没播成/中途退出则不复活，按钮保留可重试。
			if (AdManager.Instance == null)
			{
				Debug.LogError("[广告] 场景里没有 AdManager，无法播放激励视频复活");
				return;
			}

			AdConfirm.Show(ReviveOnce);
		}

		/// <summary>复活只执行一次，后续回调全部忽略。</summary>
		private void ReviveOnce()
		{
			if (_reviveHandled)
				return;

			_reviveHandled = true;
			GameManager.Instance.RevivePlayer();
		}

		public void OnRestart()
		{
			_reviveHandled = true;
			GameManager.Instance.RestartAfterDefeat();
		}
	}
}
