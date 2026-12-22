using _Content.InGame.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 常驻的「返回大厅」入口：点大厅按钮弹出二次确认，确认后重新加载当前关卡场景回到大厅。
/// 全部 UI 在运行时构建，不依赖额外 prefab；Canvas 层级 998，低于 AdConfirm(999)。
/// </summary>
public class ReturnLobbyUi : MonoBehaviour
{
	[Header("大厅按钮位置（屏幕 1080x1920 参考）")]
	[SerializeField] private Vector2 _buttonAnchor = new Vector2(0f, 1f);
	[SerializeField] private Vector2 _buttonPosition = new Vector2(75f, -85f);
	[SerializeField] private Vector2 _buttonSize = new Vector2(110f, 110f);
	[SerializeField] private TMP_FontAsset _font;
	[SerializeField] private Sprite _houseIcon;

	private GameObject _lobbyButtonRoot;

	private static readonly Color Navy = new Color(0.04f, 0.14f, 0.28f, 1f);
	private static readonly Color IceDeep = new Color(0.10f, 0.22f, 0.40f, 1f);
	private static readonly Color IceBlue = new Color(0.35f, 0.85f, 1f, 1f);
	private static readonly Color IceSoft = new Color(0.78f, 0.92f, 1f, 1f);

	private GameObject _confirmPanel;

	private void Awake()
	{
		BuildUi();
	}

	private void Update()
	{
		if (_lobbyButtonRoot == null || UIManager.Instance == null)
			return;

		// 已经在主界面（大厅）时不显示返回大厅按钮
		bool inLobby = UIManager.Instance.MainMenu.IsShown;
		if (_lobbyButtonRoot.activeSelf == inLobby)
			_lobbyButtonRoot.SetActive(!inLobby);

		if (inLobby && _confirmPanel != null && _confirmPanel.activeSelf)
			_confirmPanel.SetActive(false);
	}

	private void BuildUi()
	{
		var canvasGo = new GameObject("ReturnLobbyCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
		canvasGo.transform.SetParent(transform, false);
		var canvas = canvasGo.GetComponent<Canvas>();
		canvas.renderMode = RenderMode.ScreenSpaceOverlay;
		canvas.sortingOrder = 998;

		var scaler = canvasGo.GetComponent<CanvasScaler>();
		scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
		scaler.referenceResolution = new Vector2(1080f, 1920f);
		scaler.matchWidthOrHeight = 0.5f;

		var root = canvasGo.transform;

		// 大厅按钮容器：与 cebianBtn 同风格的蓝圆白房子图标，无额外方框
		_lobbyButtonRoot = new GameObject("LobbyButtonRoot", typeof(RectTransform));
		_lobbyButtonRoot.transform.SetParent(root, false);
		var btnRootRt = _lobbyButtonRoot.GetComponent<RectTransform>();
		btnRootRt.anchorMin = _buttonAnchor;
		btnRootRt.anchorMax = _buttonAnchor;
		btnRootRt.anchoredPosition = _buttonPosition;
		btnRootRt.sizeDelta = _buttonSize;

		var btnRect = _lobbyButtonRoot.transform;
		var iconImg = CreateImage(btnRect, "LobbyButton", new Vector2(0.5f, 0.5f), Vector2.zero,
			_buttonSize, Color.white, true);
		if (_houseIcon != null)
			iconImg.sprite = _houseIcon;
		var button = iconImg.gameObject.AddComponent<Button>();
		button.targetGraphic = iconImg;
		button.onClick.AddListener(ShowConfirm);

		// 二次确认弹窗（默认隐藏）
		_confirmPanel = CreateImage(root, "ReturnLobbyConfirm", Vector2.zero, Vector2.zero,
			Vector2.zero, new Color(0f, 0f, 0f, 0.6f), true).gameObject;
		{
			var rt = _confirmPanel.GetComponent<RectTransform>();
			rt.anchorMin = Vector2.zero;
			rt.anchorMax = Vector2.one;
			rt.offsetMin = Vector2.zero;
			rt.offsetMax = Vector2.zero;
		}
		_confirmPanel.SetActive(false);

		var panel = _confirmPanel.transform;
		// 弹窗边框与主体
		CreateImage(panel, "PanelBorder", new Vector2(0.5f, 0.5f), Vector2.zero,
			new Vector2(660f, 420f), IceBlue, false);
		CreateImage(panel, "PanelBody", new Vector2(0.5f, 0.5f), Vector2.zero,
			new Vector2(640f, 400f), IceDeep, false);

		CreateText(panel, "Question", "确定返回大厅吗？", 52f, Color.white,
			new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(580f, 100f));
		CreateText(panel, "Hint", "当前这一局进度将不会保留", 30f, IceSoft,
			new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(580f, 60f));

		CreateButton(panel, "CancelButton", "取消", new Vector2(0.5f, 0.5f),
			new Vector2(-145f, -115f), new Vector2(220f, 90f), IceSoft, Navy, 44f, HideConfirm);
		CreateButton(panel, "ConfirmButton", "确认", new Vector2(0.5f, 0.5f),
			new Vector2(145f, -115f), new Vector2(220f, 90f), IceBlue, Navy, 44f, OnConfirmReturn);
	}

	private void ShowConfirm()
	{
		if (_confirmPanel != null)
			_confirmPanel.SetActive(true);
	}

	private void HideConfirm()
	{
		if (_confirmPanel != null)
			_confirmPanel.SetActive(false);
	}

	private void OnConfirmReturn()
	{
		HideConfirm();
		ReturnToLobby();
	}

	private void ReturnToLobby()
	{
		if (GameManager.Instance == null || UIManager.Instance == null)
		{
			Debug.LogError("[返回大厅] GameManager 或 UIManager 不存在");
			return;
		}

		// 若处于暂停/失败界面，先恢复时间缩放
		Time.timeScale = 1f;

		// 隐藏可能残留的结算/弹窗界面，其余 HUD 由 GameManager.DeinitializeLevel 统一处理
		UIManager.Instance.DefeatUi.HideView();
		UIManager.Instance.RewardUi.HideView();
		UIManager.Instance.UnlockSkillUi.HideView();
		UIManager.Instance.NewLevelAbilitiesUi.HideView();
		UIManager.Instance.LoadingUi.ShowView();

		// 重新加载当前关卡场景：OnLevelInitialized 会显示 MainMenu 并切回大厅相机
		GameManager.Instance.LoadCurrentLevelScene();
	}

	private Image CreateImage(Transform parent, string name, Vector2 anchor, Vector2 position,
		Vector2 size, Color color, bool raycastTarget)
	{
		var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
		go.transform.SetParent(parent, false);
		var rt = go.GetComponent<RectTransform>();
		rt.anchorMin = anchor;
		rt.anchorMax = anchor;
		rt.anchoredPosition = position;
		rt.sizeDelta = size;
		var img = go.GetComponent<Image>();
		img.color = color;
		img.raycastTarget = raycastTarget;
		return img;
	}

	private Button CreateButton(Transform parent, string name, string label, Vector2 anchor,
		Vector2 position, Vector2 size, Color background, Color textColor, float fontSize, UnityAction onClick)
	{
		var img = CreateImage(parent, name, anchor, position, size, background, true);
		var button = img.gameObject.AddComponent<Button>();
		button.targetGraphic = img;
		var labelText = CreateText(img.transform, "Label", label, fontSize, textColor,
			new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
		// 铺满按钮宽度，保证「确认」「取消」横排显示而不是竖排
		var labelRt = labelText.GetComponent<RectTransform>();
		labelRt.anchorMin = Vector2.zero;
		labelRt.anchorMax = Vector2.one;
		labelRt.offsetMin = Vector2.zero;
		labelRt.offsetMax = Vector2.zero;
		labelText.enableWordWrapping = false;
		button.onClick.AddListener(onClick);
		return button;
	}

	private TMP_Text CreateText(Transform parent, string name, string content, float fontSize, Color color,
		Vector2 anchor, Vector2 position, Vector2 size)
	{
		var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
		go.transform.SetParent(parent, false);
		var rt = go.GetComponent<RectTransform>();
		rt.anchorMin = Vector2.zero;
		rt.anchorMax = Vector2.one;
		rt.offsetMin = Vector2.zero;
		rt.offsetMax = Vector2.zero;
		if (anchor.x > 0.01f || anchor.y > 0.01f)
		{
			rt.anchorMin = anchor;
			rt.anchorMax = anchor;
			rt.anchoredPosition = position;
			rt.sizeDelta = size;
		}
		var text = go.GetComponent<TextMeshProUGUI>();
		text.text = content;
		text.fontSize = fontSize;
		text.color = color;
		text.alignment = TextAlignmentOptions.Center;
		text.raycastTarget = false;
		if (_font != null)
			text.font = _font;
		return text;
	}
}
