using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

/// <summary>
/// ゲームのメインUI管理クラス
/// タイトル画面・プレイヤー選択・ゲームボード・ゲーム終了画面を制御
/// </summary>
public partial class GameBoardUI : Control
{
	// =============================================
	// フィールド
	// =============================================

	private GameManager _gm;
	private Timer _autoTimer;
	private int _aiCount = 1; // 選択されたAI数
	private int _eventDeckSize = 10;
	private bool _hideAiMoney = false;
	private Label _eventDeckSizeLabel;

	// 選択中のカード
	private TulipCard _selectedMarketCard = null;
	private List<TulipCard> _selectedHandCards = new List<TulipCard>(); // トグル選択用（最大3枚）

	// 収集家への売却選択モーダル用
	private ColorRect _collectorSellOverlay = null;
	private Label _colSellTitleLabel;
	private Label _colSellDescLabel;
	private HBoxContainer _colSellCardContainer;
	private Button _colSellConfirmBtn;
	private Button _colSellCancelBtn;
	private CollectorCard _currentColSellCollector = null;
	private int _currentColSellBonus = 10;
	private List<TulipCard> _selectedColSellCards = new List<TulipCard>();

	// ルールブック閲覧モーダル用
	private ColorRect _rulebookOverlay = null;
	private TextureRect _rulebookImageRect;
	private Label _rulebookPageLabel;
	private Button _rulebookPrevBtn;
	private Button _rulebookNextBtn;
	private Button _rulebookCloseBtn;
	private int _currentRulebookPage = 1; // 1〜12
	private const int TOTAL_RULEBOOK_PAGES = 12;
	private const string RULEBOOK_PATH = "res://Tulip-Bubble_2022_rulebook/Tulip-Bubble_2022_rulebook-";

	// 動的に更新するコンテナ
	private HBoxContainer _nextShipmentRow;
	private HBoxContainer _newArrivalsRow;
	private HBoxContainer _marketRowContainer;
	private HBoxContainer _handCardRow;
	private HBoxContainer _playerPanelsContainer;
	private GridContainer _priceGrid;
	private PanelContainer _eventPanel;
	private const string ASSET_PATH = "res://gigafile-0612-9afa2c310986c0d00782bdd645edc0b0/";
	private HBoxContainer _col10Container;
	private HBoxContainer _col15Container;
	private HBoxContainer _col20Container;
	private HBoxContainer _eventContainer;

	// ラベル類
	private Label _roundLabel;
	private Label _phaseLabel;
	private Label _statusLabel;
	private RichTextLabel _logRichLabel;
	private Label _eventLabel;
	private Label _yellowPriceLabel;
	private Label _redPriceLabel;
	private Label _whitePriceLabel;
	private Label _eventDeckCountLabel;



	// アクションボタン
	private Button _buyBtn;
	private Button _financeBtn;
	private Button _sellBtn;
	private Button _passBtn;

	// 画面レイヤー
	private Control _titleScreen;
	private Control _gameScreen;
	private ColorRect _gameOverOverlay;
	private Label _gameOverLabel;
	private Label _gameOverResultLabel;

	// 定数
	private const float AUTO_DELAY_AI = 1.0f;
	private const float AUTO_DELAY_CLEANUP = 1.0f;

	// =============================================
	// カラーパレット
	// =============================================
	private static readonly Color C_BG = new Color(0.07f, 0.09f, 0.13f);
	private static readonly Color C_PANEL = new Color(0.10f, 0.13f, 0.19f);
	private static readonly Color C_PANEL2 = new Color(0.12f, 0.16f, 0.23f);
	private static readonly Color C_TEXT = new Color(0.88f, 0.92f, 0.97f);
	private static readonly Color C_FADED = new Color(0.45f, 0.50f, 0.58f);
	private static readonly Color C_GOLD = new Color(1.00f, 0.83f, 0.22f);
	private static readonly Color C_BLUE = new Color(0.33f, 0.63f, 1.00f);
	private static readonly Color C_GREEN = new Color(0.22f, 0.78f, 0.40f);
	private static readonly Color C_RED = new Color(0.90f, 0.28f, 0.28f);
	private static readonly Color C_PURPLE = new Color(0.80f, 0.45f, 0.95f);
	private static readonly Color C_ORANGE = new Color(0.95f, 0.58f, 0.18f);

	private static readonly Color C_TULIP_YELLOW = new Color(0.97f, 0.82f, 0.0f);
	private static readonly Color C_TULIP_RED = new Color(0.85f, 0.16f, 0.16f);
	private static readonly Color C_TULIP_WHITE = new Color(0.90f, 0.91f, 0.95f);
	private static readonly Color C_TULIP_BLACK = new Color(0.10f, 0.08f, 0.14f);
	private static readonly Color C_CARD_FADED = new Color(0.22f, 0.25f, 0.32f);
	private static readonly Color C_SELECTED = new Color(0.18f, 0.40f, 0.88f);

	// =============================================
	// 初期化
	// =============================================

	public override void _Ready()
	{
		GetWindow().ContentScaleMode = Window.ContentScaleModeEnum.CanvasItems;
		GetWindow().ContentScaleAspect = Window.ContentScaleAspectEnum.Keep;
		GetWindow().ContentScaleSize = new Vector2I(1280, 720);
		GetWindow().Size = new Vector2I(1280, 720);
		GetWindow().Title = "🌷 チューリップバブル";

		SetAnchorsPreset(Control.LayoutPreset.FullRect);

		BuildBackground();
		BuildTitleScreen();
		BuildGameScreen();
		BuildRulebookOverlay();

		_autoTimer = new Timer { OneShot = true };
		_autoTimer.Timeout += OnAutoTimerFire;
		AddChild(_autoTimer);

		ShowTitleScreen();
	}

	// =============================================
	// 背景
	// =============================================

	private void BuildBackground()
	{
		var bg = new ColorRect();
		bg.Color = C_BG;
		AddChild(bg);
		bg.SetAnchorsPreset(Control.LayoutPreset.FullRect);
	}

	// =============================================
	// タイトル / プレイヤー選択画面
	// =============================================

	private void BuildTitleScreen()
	{
		_titleScreen = new Control();
		AddChild(_titleScreen);
		_titleScreen.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		var center = new CenterContainer();
		_titleScreen.AddChild(center);
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 24);
		vbox.CustomMinimumSize = new Vector2(520, 0);
		center.AddChild(vbox);

		// タイトル
		var titlePanel = MakePanel(new Color(0.08f, 0.11f, 0.18f, 0.95f), 16);
		var titleMargin = MakeMargin(titlePanel, 40, 28, 40, 28);
		var titleVbox = new VBoxContainer();
		titleVbox.AddThemeConstantOverride("separation", 10);
		titleMargin.AddChild(titleVbox);

		var tulipLabel = MakeLabel("🌷🌷🌷", 36, C_TULIP_YELLOW);
		tulipLabel.HorizontalAlignment = HorizontalAlignment.Center;
		titleVbox.AddChild(tulipLabel);

		var nameLabel = MakeLabel("チューリップバブル", 32, C_GOLD);
		nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
		titleVbox.AddChild(nameLabel);

		var subLabel = MakeLabel("Tulip Bubble", 16, C_FADED);
		subLabel.HorizontalAlignment = HorizontalAlignment.Center;
		titleVbox.AddChild(subLabel);

		vbox.AddChild(titlePanel);

		// プレイヤー数選択
		var selectPanel = MakePanel(C_PANEL, 12);
		var selectMargin = MakeMargin(selectPanel, 28, 20, 28, 20);
		var selectVbox = new VBoxContainer();
		selectVbox.AddThemeConstantOverride("separation", 14);
		selectMargin.AddChild(selectVbox);

		var selectLabel = MakeLabel("対戦相手（AI）の人数を選択", 16, C_TEXT);
		selectLabel.HorizontalAlignment = HorizontalAlignment.Center;
		selectVbox.AddChild(selectLabel);

		// AI人数ボタン
		var btnRow = new HBoxContainer();
		btnRow.AddThemeConstantOverride("separation", 12);
		btnRow.Alignment = BoxContainer.AlignmentMode.Center;
		selectVbox.AddChild(btnRow);

		for (int ai = 1; ai <= 3; ai++)
		{
			int captured = ai;
			string[] labels = { "AI 1人\n（2人対戦）", "AI 2人\n（3人対戦）", "AI 3人\n（4人対戦）" };
			var btn = MakeStyledButton(labels[ai - 1], C_BLUE, 150, 70);
			btn.Pressed += () => { _aiCount = captured; StartGame(1, _aiCount); };
			btnRow.AddChild(btn);
		}

		// 区切り線
		selectVbox.AddChild(MakeSeparator());

		// 設定項目ヘッダー
		var settingsHeader = MakeLabel("⚙️ ゲーム設定", 14, C_GOLD);
		settingsHeader.HorizontalAlignment = HorizontalAlignment.Center;
		selectVbox.AddChild(settingsHeader);

		var settingsGrid = new GridContainer();
		settingsGrid.Columns = 2;
		settingsGrid.AddThemeConstantOverride("h_separation", 20);
		settingsGrid.AddThemeConstantOverride("v_separation", 10);
		settingsGrid.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		selectVbox.AddChild(settingsGrid);

		// 1. イベントカード枚数設定
		settingsGrid.AddChild(MakeLabel("イベントカード枚数 (ショートゲーム):", 12, C_TEXT));

		var sizeHBox = new HBoxContainer();
		sizeHBox.AddThemeConstantOverride("separation", 10);
		settingsGrid.AddChild(sizeHBox);

		var btnMinus = MakeStyledButton(" - ", C_BLUE, 30, 24);
		var btnPlus = MakeStyledButton(" + ", C_BLUE, 30, 24);
		_eventDeckSizeLabel = MakeLabel($"{_eventDeckSize} 枚", 12, C_TEXT);
		_eventDeckSizeLabel.CustomMinimumSize = new Vector2(40, 0);
		_eventDeckSizeLabel.HorizontalAlignment = HorizontalAlignment.Center;

		btnMinus.Pressed += () => {
			if (_eventDeckSize > 3) {
				_eventDeckSize--;
				_eventDeckSizeLabel.Text = $"{_eventDeckSize} 枚";
			}
		};
		btnPlus.Pressed += () => {
			if (_eventDeckSize < 10) {
				_eventDeckSize++;
				_eventDeckSizeLabel.Text = $"{_eventDeckSize} 枚";
			}
		};

		sizeHBox.AddChild(btnMinus);
		sizeHBox.AddChild(_eventDeckSizeLabel);
		sizeHBox.AddChild(btnPlus);

		// 2. AI所持金非表示設定
		settingsGrid.AddChild(MakeLabel("相手の現金を隠す (ブラインド):", 12, C_TEXT));

		var toggleBtn = MakeStyledButton(_hideAiMoney ? "ON" : "OFF", _hideAiMoney ? C_GREEN : C_FADED, 80, 24);
		toggleBtn.Pressed += () => {
			_hideAiMoney = !_hideAiMoney;
			toggleBtn.Text = _hideAiMoney ? "ON" : "OFF";
			toggleBtn.AddThemeStyleboxOverride("normal", MakeStyleBox(_hideAiMoney ? C_GREEN.Darkened(0.2f) : C_FADED.Darkened(0.42f), 6));
		};
		settingsGrid.AddChild(toggleBtn);

		vbox.AddChild(selectPanel);

		// 説明
		var descPanel = MakePanel(new Color(0.09f, 0.12f, 0.17f), 10);
		var descMargin = MakeMargin(descPanel, 20, 14, 20, 14);
		var descLabel = new RichTextLabel();
		descLabel.BbcodeEnabled = true;
		descLabel.FitContent = true;
		descLabel.CustomMinimumSize = new Vector2(0, 80);
		descLabel.Text =
			"[center][color=#aab8cc]🌷 チューリップカードを購入・売却して資産を増やしましょう\n" +
			"💰 競売（オークション）や特別報酬による駆け引きが楽しめます\n" +
			"👑 取引商（収集家）にセットで売ることで特別ボーナスがもらえます\n" +
			"💀 バブル崩壊が起きたらゲーム終了！最も現金を持つプレイヤーの勝利です[/color][/center]";
		descLabel.AddThemeFontSizeOverride("normal_font_size", 13);
		descMargin.AddChild(descLabel);
		vbox.AddChild(descPanel);

		// ルールブックを読むボタン
		var ruleBtn = MakeStyledButton("📖 公式ルールブックを読む", C_BLUE, 200, 38);
		ruleBtn.Pressed += OpenRulebook;
		vbox.AddChild(ruleBtn);
	}

	private void ShowTitleScreen()
	{
		_titleScreen.Visible = true;
		_gameScreen.Visible = false;
		if (_gameOverOverlay != null)
			_gameOverOverlay.Visible = false;
	}

	// =============================================
	// ゲーム画面の構築
	// =============================================

	private void BuildGameScreen()
	{
		_gameScreen = new Control();
		AddChild(_gameScreen);
		_gameScreen.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_gameScreen.Visible = false;

		var margin = new MarginContainer();
		_gameScreen.AddChild(margin);
		margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		margin.AddThemeConstantOverride("margin_left", 8);
		margin.AddThemeConstantOverride("margin_right", 8);
		margin.AddThemeConstantOverride("margin_top", 4);
		margin.AddThemeConstantOverride("margin_bottom", 4);

		var hbox = new HBoxContainer();
		hbox.AddThemeConstantOverride("separation", 8);
		margin.AddChild(hbox);

		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 4);
		vbox.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		vbox.CustomMinimumSize = new Vector2(980, 0);
		hbox.AddChild(vbox);

		// 1. トップバー
		vbox.AddChild(BuildTopBar());

		// 3. 市場エリア（余白を埋める）
		var market = BuildMarketSection();
		market.SizeFlagsVertical = SizeFlags.ExpandFill;
		vbox.AddChild(market);

		// 4. プレイヤーパネル
		vbox.AddChild(BuildPlayerPanelsSection());

		// 5. 手札 + アクション
		vbox.AddChild(BuildHandSection());

		// 6. ステータスバー
		vbox.AddChild(BuildStatusBar());

		// 右側：相場表 + 取引商
		var rightPanel = BuildRightPanel();
		hbox.AddChild(rightPanel);

		// 7. ゲーム終了オーバーレイ
		BuildGameOverOverlay();

		// 8. 収集家売却用選択オーバーレイ
		BuildCollectorSellOverlay();
	}

	private PanelContainer BuildTopBar()
	{
		var panel = MakePanel(new Color(0.09f, 0.12f, 0.19f), 8);
		panel.CustomMinimumSize = new Vector2(0, 42);

		var margin = MakeMargin(panel, 14, 4, 14, 4);
		var hbox = new HBoxContainer();
		hbox.AddThemeConstantOverride("separation", 14);
		margin.AddChild(hbox);

		// タイトル
		hbox.AddChild(MakeLabel("🌷 チューリップバブル", 18, C_GOLD));

		// スペーサー
		hbox.AddChild(MakeSpacer());

		// ラウンド
		_roundLabel = MakeLabel("ラウンド 1", 15, C_BLUE);
		hbox.AddChild(_roundLabel);

		hbox.AddChild(MakeLabel("｜", 14, C_FADED));

		// フェーズ
		_phaseLabel = MakeLabel("[売却フェイズ]", 15, C_GREEN);
		hbox.AddChild(_phaseLabel);

		hbox.AddChild(MakeSpacer());

		// ルールブックボタン
		var ruleBtn = MakeStyledButton("📖 ルール", C_BLUE, 110, 34);
		ruleBtn.AddThemeFontSizeOverride("font_size", 12);
		ruleBtn.Pressed += OpenRulebook;
		hbox.AddChild(ruleBtn);

		// タイトルに戻るボタン
		var titleBtn = MakeStyledButton("🏠 タイトル", C_FADED, 110, 34);
		titleBtn.AddThemeFontSizeOverride("font_size", 12);
		titleBtn.Pressed += ShowTitleScreen;
		hbox.AddChild(titleBtn);

		return panel;
	}

	private PanelContainer BuildEventAndPriceBar()
	{
		var panel = MakePanel(new Color(0.11f, 0.14f, 0.21f), 8);
		_eventPanel = panel;

		var margin = MakeMargin(panel, 10, 6, 10, 6);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 5);
		margin.AddChild(vbox);

		// タイトル
		var title = MakeLabel("📢 ラウンドイベント", 13, C_GOLD);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(title);

		vbox.AddChild(MakeSeparator());

		// イベント情報（画像アイコン + 説明文）
		_eventContainer = new HBoxContainer();
		_eventContainer.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(_eventContainer);

		_eventLabel = MakeLabel("イベント: なし", 11, C_PURPLE);
		_eventLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_eventLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_eventContainer.AddChild(_eventLabel);

		vbox.AddChild(MakeSeparator());

		// デッキ情報と参考価格のヘッダー
		var subHeader = new HBoxContainer();
		subHeader.AddChild(MakeLabel("📊 参考価格 (Bランク)", 11, C_GOLD));
		subHeader.AddChild(MakeSpacer());
		
		_eventDeckCountLabel = MakeLabel("残り: ?枚", 10, C_FADED);
		subHeader.AddChild(_eventDeckCountLabel);
		vbox.AddChild(subHeader);

		// 各色の参考価格表示 (横並び)
		var priceHBox = new HBoxContainer();
		priceHBox.AddThemeConstantOverride("separation", 8);
		priceHBox.Alignment = BoxContainer.AlignmentMode.Center;
		vbox.AddChild(priceHBox);

		_yellowPriceLabel = MakeLabel("黄: Lv?", 11, C_TULIP_YELLOW);
		priceHBox.AddChild(_yellowPriceLabel);

		_redPriceLabel = MakeLabel("赤: Lv?", 11, new Color(1.0f, 0.5f, 0.5f));
		priceHBox.AddChild(_redPriceLabel);

		_whitePriceLabel = MakeLabel("白: Lv?", 11, new Color(0.85f, 0.88f, 0.95f));
		priceHBox.AddChild(_whitePriceLabel);

		return panel;
	}

	/// <summary>
	/// 右側パネル全体（相場表 + 取引商）
	/// </summary>
	private VBoxContainer BuildRightPanel()
	{
		var rightVbox = new VBoxContainer();
		rightVbox.AddThemeConstantOverride("separation", 6);
		rightVbox.CustomMinimumSize = new Vector2(260, 0);

		// イベント＆参考価格情報（最上段）
		var eventPanel = BuildEventAndPriceBar();
		rightVbox.AddChild(eventPanel);

		// 相場表（中段）
		var priceTable = BuildRightPriceTable();
		rightVbox.AddChild(priceTable);

		// 取引商パネル（下部・大きめ）
		var collectorPanel = BuildCollectorPanel();
		collectorPanel.SizeFlagsVertical = SizeFlags.ExpandFill;
		rightVbox.AddChild(collectorPanel);

		return rightVbox;
	}

	/// <summary>
	/// 取引商（収集家）パネル - 右下に大きく表示
	/// </summary>
	private PanelContainer BuildCollectorPanel()
	{
		var panel = MakePanel(new Color(0.09f, 0.12f, 0.18f), 10);

		var margin = MakeMargin(panel, 10, 8, 10, 8);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		margin.AddChild(vbox);

		// タイトル
		var title = MakeLabel("🤝 取引商（収集家）", 14, C_GOLD);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(title);

		vbox.AddChild(MakeSeparator());

		// +10 収集家
		_col10Container = new HBoxContainer();
		_col10Container.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(_col10Container);

		vbox.AddChild(MakeSeparator());

		// +15 収集家
		_col15Container = new HBoxContainer();
		_col15Container.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(_col15Container);

		vbox.AddChild(MakeSeparator());

		// +20 貴族
		_col20Container = new HBoxContainer();
		_col20Container.AddThemeConstantOverride("separation", 6);
		vbox.AddChild(_col20Container);

		return panel;
	}

	private PanelContainer BuildMarketSection()
	{
		var panel = MakePanel(new Color(0.08f, 0.10f, 0.16f), 8);

		var margin = MakeMargin(panel, 10, 4, 10, 4);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 4);
		margin.AddChild(vbox);

		// 次回入荷
		var row1Label = MakeLabel("📦 次回入荷予定（入札不可）", 11, C_FADED);
		vbox.AddChild(row1Label);
		_nextShipmentRow = new HBoxContainer();
		_nextShipmentRow.AddThemeConstantOverride("separation", 5);
		vbox.AddChild(_nextShipmentRow);

		vbox.AddChild(MakeSeparator());

		// 新着
		var row2Label = MakeLabel("🆕 新着（入札可）", 11, C_BLUE);
		vbox.AddChild(row2Label);
		_newArrivalsRow = new HBoxContainer();
		_newArrivalsRow.AddThemeConstantOverride("separation", 5);
		vbox.AddChild(_newArrivalsRow);

		vbox.AddChild(MakeSeparator());

		// 市場
		var row3Label = MakeLabel("🏪 売り場市場（入札可）", 11, C_BLUE);
		vbox.AddChild(row3Label);
		_marketRowContainer = new HBoxContainer();
		_marketRowContainer.AddThemeConstantOverride("separation", 5);
		vbox.AddChild(_marketRowContainer);

		return panel;
	}

	private PanelContainer BuildPlayerPanelsSection()
	{
		var panel = MakePanel(C_PANEL, 6);
		panel.CustomMinimumSize = new Vector2(0, 70);

		var margin = MakeMargin(panel, 10, 4, 10, 4);
		_playerPanelsContainer = new HBoxContainer();
		_playerPanelsContainer.AddThemeConstantOverride("separation", 10);
		margin.AddChild(_playerPanelsContainer);

		return panel;
	}

	private PanelContainer BuildHandSection()
	{
		var panel = MakePanel(new Color(0.09f, 0.11f, 0.17f), 6);
		panel.CustomMinimumSize = new Vector2(0, 100);

		var margin = MakeMargin(panel, 10, 4, 10, 4);
		var hbox = new HBoxContainer();
		hbox.AddThemeConstantOverride("separation", 14);
		margin.AddChild(hbox);

		// 手札エリア
		var handSection = new VBoxContainer();
		handSection.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		handSection.AddThemeConstantOverride("separation", 5);
		hbox.AddChild(handSection);

		handSection.AddChild(MakeLabel("🃏 あなたの手札 (最大3枚選択可)", 11, C_BLUE));

		_handCardRow = new HBoxContainer();
		_handCardRow.AddThemeConstantOverride("separation", 5);
		_handCardRow.SizeFlagsVertical = SizeFlags.ExpandFill;
		handSection.AddChild(_handCardRow);

		// アクションボタン
		var actionBox = new VBoxContainer();
		actionBox.AddThemeConstantOverride("separation", 3);
		actionBox.CustomMinimumSize = new Vector2(200, 0);
		hbox.AddChild(actionBox);

		actionBox.AddChild(MakeLabel("アクション", 11, C_TEXT));

		_buyBtn = MakeStyledButton("購入", C_BLUE, 0, 22);
		_buyBtn.Pressed += OnBuyPressed;
		actionBox.AddChild(_buyBtn);

		_financeBtn = MakeStyledButton("ローン", new Color(0.35f, 0.65f, 0.35f), 0, 22);
		_financeBtn.Pressed += OnFinancePressed;
		actionBox.AddChild(_financeBtn);

		_sellBtn = MakeStyledButton("売却", C_ORANGE, 0, 22);
		_sellBtn.Pressed += OnSellPressed;
		actionBox.AddChild(_sellBtn);

		_passBtn = MakeStyledButton("パス", C_FADED, 0, 22);
		_passBtn.Pressed += OnPassPressed;
		actionBox.AddChild(_passBtn);

		return panel;
	}

	private PanelContainer BuildStatusBar()
	{
		var panel = MakePanel(new Color(0.09f, 0.11f, 0.16f), 6);
		panel.CustomMinimumSize = new Vector2(0, 80);

		var margin = MakeMargin(panel, 10, 6, 10, 6);
		
		_logRichLabel = new RichTextLabel();
		_logRichLabel.BbcodeEnabled = true;
		_logRichLabel.ScrollActive = true;
		_logRichLabel.ScrollFollowing = true;
		_logRichLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_logRichLabel.SizeFlagsVertical = SizeFlags.ExpandFill;
		_logRichLabel.AddThemeColorOverride("default_color", new Color(0.78f, 0.88f, 0.78f));
		_logRichLabel.AddThemeFontSizeOverride("normal_font_size", 12);
		
		margin.AddChild(_logRichLabel);

		// コンパイルエラー防止のダミー
		_statusLabel = new Label();

		return panel;
	}

	private void BuildGameOverOverlay()
	{
		_gameOverOverlay = new ColorRect();
		_gameOverOverlay.Color = new Color(0f, 0f, 0f, 0.88f);
		_gameScreen.AddChild(_gameOverOverlay);
		_gameOverOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_gameOverOverlay.Visible = false;

		var center = new CenterContainer();
		_gameOverOverlay.AddChild(center);
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		var card = MakePanel(new Color(0.10f, 0.13f, 0.20f), 16);
		card.CustomMinimumSize = new Vector2(440, 0);

		var cardMargin = MakeMargin(card, 36, 28, 36, 28);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 18);
		cardMargin.AddChild(vbox);

		_gameOverLabel = MakeLabel("💀 バブルバースト！", 26, C_RED);
		_gameOverLabel.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(_gameOverLabel);

		var divider = new HSeparator();
		vbox.AddChild(divider);

		_gameOverResultLabel = MakeLabel("", 16, C_TEXT);
		_gameOverResultLabel.HorizontalAlignment = HorizontalAlignment.Center;
		_gameOverResultLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vbox.AddChild(_gameOverResultLabel);
		var sep2 = new HSeparator();
		vbox.AddChild(sep2);

		var btnRow = new HBoxContainer();
		btnRow.AddThemeConstantOverride("separation", 12);
		btnRow.Alignment = BoxContainer.AlignmentMode.Center;
		vbox.AddChild(btnRow);

		var retryBtn = MakeStyledButton("🔄 もう一度", C_GREEN, 160, 42);
		retryBtn.Pressed += () => StartGame(1, _aiCount);
		btnRow.AddChild(retryBtn);

		var titleBtn2 = MakeStyledButton("🏠 タイトルへ", C_BLUE, 160, 42);
		titleBtn2.Pressed += ShowTitleScreen;
		btnRow.AddChild(titleBtn2);

		center.AddChild(card);
	}

	// =============================================
	// 相場表（右側パネル）
	// =============================================

	private PanelContainer BuildRightPriceTable()
	{
		var panel = MakePanel(C_PANEL, 8);

		var margin = MakeMargin(panel, 10, 8, 10, 8);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 6);
		margin.AddChild(vbox);

		var title = MakeLabel("📈 チューリップ相場表", 13, C_GOLD);
		title.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(title);

		vbox.AddChild(MakeSeparator());

		_priceGrid = new GridContainer();
		_priceGrid.Columns = 5;
		_priceGrid.AddThemeConstantOverride("h_separation", 10);
		_priceGrid.AddThemeConstantOverride("v_separation", 4);
		_priceGrid.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
		vbox.AddChild(_priceGrid);

		vbox.AddChild(MakeSeparator());

		var ruleTip = MakeLabel("💡 相場ルール:\n市場に残ったカードが多い色は下落し、\n少ない（または無い）色は上昇します。", 10, C_FADED);
		ruleTip.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		vbox.AddChild(ruleTip);

		return panel;
	}

	private void RefreshPriceGrid()
	{
		if (_priceGrid == null || _gm?.Market == null) return;

		ClearChildren(_priceGrid);

		// ヘッダー (現在地 -> Lv -> A -> B -> C)
		_priceGrid.AddChild(MakeLabel("現在地", 10, C_GOLD));
		_priceGrid.AddChild(MakeLabel("Lv", 10, C_GOLD));
		_priceGrid.AddChild(MakeLabel(" Ａ ", 10, C_GOLD));
		_priceGrid.AddChild(MakeLabel(" Ｂ ", 10, C_GOLD));
		_priceGrid.AddChild(MakeLabel(" Ｃ ", 10, C_GOLD));

		var market = _gm.Market;
		int yLv = market.PriceLevels[TulipColor.Yellow];
		int rLv = market.PriceLevels[TulipColor.Red];
		int wLv = market.PriceLevels[TulipColor.White];

		// Level VII (7) から I (1) まで
		for (int levelNum = 7; levelNum >= 1; levelNum--)
		{
			string lvRom = levelNum switch
			{
				1 => "I",
				2 => "II",
				3 => "III",
				4 => "IV",
				5 => "V",
				6 => "VI",
				7 => "VII",
				_ => levelNum.ToString()
			};

			int priceA = MarketBoard.GetPriceAt(levelNum, TulipRank.A);
			int priceB = MarketBoard.GetPriceAt(levelNum, TulipRank.B);
			int priceC = MarketBoard.GetPriceAt(levelNum, TulipRank.C);

			// 1. 現在位置のマーク（実線）と前ターンのマーク（半透明）を計算
			var markerBox = new HBoxContainer();
			markerBox.AddThemeConstantOverride("h_separation", 1);
			markerBox.Alignment = BoxContainer.AlignmentMode.Center;

			bool hasAny = false;

			// 黄色の判定
			if (yLv == levelNum)
			{
				AddMarker(markerBox, TulipColor.Yellow, false); // 現在地
				hasAny = true;
			}

			// 赤色の判定
			if (rLv == levelNum)
			{
				AddMarker(markerBox, TulipColor.Red, false); // 現在地
				hasAny = true;
			}

			// 白色の判定
			if (wLv == levelNum)
			{
				AddMarker(markerBox, TulipColor.White, false); // 現在地
				hasAny = true;
			}

			if (!hasAny)
			{
				var dash = MakeLabel("-", 10, C_FADED);
				dash.HorizontalAlignment = HorizontalAlignment.Center;
				markerBox.AddChild(dash);
			}
			_priceGrid.AddChild(markerBox);

			// 2. レベル
			var lvLbl = MakeLabel(lvRom, 11, C_TEXT);
			lvLbl.HorizontalAlignment = HorizontalAlignment.Center;
			_priceGrid.AddChild(lvLbl);

			// 3. 等級 A
			var lblA = MakeLabel($"{priceA}g", 11, C_TEXT);
			lblA.HorizontalAlignment = HorizontalAlignment.Center;
			_priceGrid.AddChild(lblA);

			// 4. 等級 B
			var lblB = MakeLabel($"{priceB}g", 11, C_TEXT);
			lblB.HorizontalAlignment = HorizontalAlignment.Center;
			_priceGrid.AddChild(lblB);

			// 5. 等級 C
			var lblC = MakeLabel($"{priceC}g", 11, C_TEXT);
			lblC.HorizontalAlignment = HorizontalAlignment.Center;
			_priceGrid.AddChild(lblC);
		}
	}

	/// <summary>
	/// 価格マーカー（現在または前ターンの履歴）をコンテナに追加する
	/// </summary>
	private void AddMarker(HBoxContainer container, TulipColor color, bool isGhost)
	{
		string colorName = color switch
		{
			TulipColor.Yellow => "黄色",
			TulipColor.Red => "赤",
			TulipColor.White => "白",
			_ => ""
		};

		string emoji = color switch
		{
			TulipColor.Yellow => "🟡",
			TulipColor.Red => "🔴",
			TulipColor.White => "⬜",
			_ => ""
		};

		Color fontColor = color switch
		{
			TulipColor.Yellow => C_TULIP_YELLOW,
			TulipColor.Red => C_TULIP_RED,
			TulipColor.White => C_TULIP_WHITE,
			_ => C_TEXT
		};

		string mp = ASSET_PATH + $"価格マーカー{colorName}(背景透過して).png";
		if (Godot.FileAccess.FileExists(mp))
		{
			var t = new TextureRect();
			t.Texture = GD.Load<Texture2D>(mp);
			t.CustomMinimumSize = new Vector2(18, 18);
			t.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
			if (isGhost)
			{
				// ゴースト（前ターン履歴）の場合は半透明で少し小さくする
				t.SelfModulate = new Color(1, 1, 1, 0.35f);
				t.CustomMinimumSize = new Vector2(13, 13);
				t.SizeFlagsVertical = SizeFlags.ShrinkCenter;
			}
			container.AddChild(t);
		}
		else
		{
			string text = emoji;
			if (isGhost) text += "′";
			var lbl = MakeLabel(text, isGhost ? 9 : 11, isGhost ? fontColor.Darkened(0.42f) : fontColor);
			container.AddChild(lbl);
		}
	}

	// =============================================
	// ゲーム開始
	// =============================================

	private void StartGame(int humanCount, int aiCount)
	{
		_selectedMarketCard = null;
		_selectedHandCards.Clear();

		_gm = new GameManager();
		_gm.Setup(humanCount, aiCount, _eventDeckSize);

		_titleScreen.Visible = false;
		_gameScreen.Visible = true;
		if (_gameOverOverlay != null)
			_gameOverOverlay.Visible = false;

		RefreshUI();
		CheckAutoPhase();
	}

	// =============================================
	// UI更新
	// =============================================

	private void RefreshUI()
	{
		if (_gm == null) return;

		// ラウンド・フェーズ
		_roundLabel.Text = $"ラウンド {_gm.Round}";
		_phaseLabel.Text = GetPhaseText(_gm.Phase);
		_phaseLabel.AddThemeColorOverride("font_color", GetPhaseColor(_gm.Phase));

		// イベント表示の更新
		ClearChildren(_eventContainer);
		Color eventBgColor = new Color(0.11f, 0.14f, 0.21f); // デフォルト
		Color eventBorderColor = new Color(0, 0, 0, 0f);
		int borderWidth = 0;
		Color labelColor = C_PURPLE;

		if (_gm.Events.CurrentEvent != null && _gm.Round > 1)
		{
			var ev = _gm.Events.CurrentEvent;
			if (ev.Type == EventType.Crash || ev.Type == EventType.BubbleBust)
			{
				eventBgColor = new Color(0.24f, 0.08f, 0.08f); // 赤系（警告）
				eventBorderColor = C_RED;
				borderWidth = 2;
				labelColor = C_RED;
			}
			else if (ev.Type == EventType.Rise || ev.Type == EventType.Surge)
			{
				eventBgColor = new Color(0.08f, 0.22f, 0.12f); // 緑系（上昇）
				eventBorderColor = C_GREEN;
				borderWidth = 2;
				labelColor = C_GOLD;
			}

			string imgName = ev.Type switch
			{
				EventType.Rise => ev.TargetColor switch
				{
					TulipColor.Yellow => "黄色上昇.png",
					TulipColor.Red => "赤上昇.png",
					TulipColor.White => "白上昇.png",
					_ => null
				},
				EventType.Surge => "高騰.png",
				EventType.Crash => "暴落.png",
				EventType.BubbleBust => "バブル崩壊.png",
				_ => null
			};

			if (imgName != null)
			{
				string p = ASSET_PATH + imgName;
				if (Godot.FileAccess.FileExists(p))
				{
					var tex = new TextureRect();
					tex.Texture = GD.Load<Texture2D>(p);
					tex.CustomMinimumSize = new Vector2(16, 22);
					tex.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
					_eventContainer.AddChild(tex);
				}
			}
		}

		if (_eventPanel != null)
		{
			var style = borderWidth > 0 
				? MakeStyleBoxBordered(eventBgColor, 8, eventBorderColor, borderWidth)
				: MakeStyleBox(eventBgColor, 8);
			_eventPanel.AddThemeStyleboxOverride("panel", style);
		}

		string eventDesc = string.IsNullOrEmpty(_gm.LastEventDescription) ? "イベント: なし" : _gm.LastEventDescription;
		_eventLabel = MakeLabel(eventDesc, 12, labelColor);
		_eventLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
		_eventLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		_eventContainer.AddChild(_eventLabel);

		// 価格レベル
		RefreshPriceLabels();

		// 相場表グリッド
		RefreshPriceGrid();

		// 収集家
		RefreshCollectors();

		// 市場
		RefreshMarket();

		// プレイヤーパネル
		RefreshPlayerPanels();

		// 手札
		RefreshHand();

		// ボタン
		RefreshActionButtons();

		// ログ履歴の更新
		if (_logRichLabel != null && _gm.ActionLog != null)
		{
			var sb = new StringBuilder();
			foreach (var log in _gm.ActionLog)
			{
				sb.AppendLine(log);
			}
			_logRichLabel.Text = sb.ToString();
			
			// 自動スクロール
			CallDeferred(MethodName.ScrollToBottom);
		}

		// ゲーム終了
		if (_gm.IsGameOver)
			ShowGameOver();
	}

	private void ScrollToBottom()
	{
		var vbar = _logRichLabel.GetVScrollBar();
		if (vbar != null)
		{
			vbar.Value = vbar.MaxValue;
		}
	}

	private void RefreshPriceLabels()
	{
		if (_gm?.Market == null) return;
		var market = _gm.Market;

		int yLv = market.PriceLevels[TulipColor.Yellow];
		int rLv = market.PriceLevels[TulipColor.Red];
		int wLv = market.PriceLevels[TulipColor.White];

		int prevYLv = market.PreviousPriceLevels[TulipColor.Yellow];
		int prevRLv = market.PreviousPriceLevels[TulipColor.Red];
		int prevWLv = market.PreviousPriceLevels[TulipColor.White];

		// B ランクの価格を参考値として表示（前ターン比較の矢印付き）
		int yPrice = MarketBoard.GetPriceAt(yLv, TulipRank.B);
		int rPrice = MarketBoard.GetPriceAt(rLv, TulipRank.B);
		int wPrice = MarketBoard.GetPriceAt(wLv, TulipRank.B);

		string yTrend = yLv > prevYLv ? "↑" : yLv < prevYLv ? "↓" : "→";
		string rTrend = rLv > prevRLv ? "↑" : rLv < prevRLv ? "↓" : "→";
		string wTrend = wLv > prevWLv ? "↑" : wLv < prevWLv ? "↓" : "→";

		_yellowPriceLabel.Text = $"🟡黄 Lv{yLv}{yTrend}({yPrice}g)";
		_redPriceLabel.Text = $"🔴赤 Lv{rLv}{rTrend}({rPrice}g)";
		_whitePriceLabel.Text = $"⬜白 Lv{wLv}{wTrend}({wPrice}g)";
		_eventDeckCountLabel.Text = $"残り: {_gm.Events.RemainingCards}枚";
	}

	private void RefreshCollectors()
	{
		if (_gm?.Market == null) return;

		var col10 = _gm.GetActiveCollector(10);
		var col15 = _gm.GetActiveCollector(15);
		var col20 = _gm.GetActiveCollector(20);

		// +10 収集家
		ClearChildren(_col10Container);
		BuildCollectorRow(_col10Container, col10, 10, "+10", "収集家", C_TEXT);

		// +15 収集家
		ClearChildren(_col15Container);
		BuildCollectorRow(_col15Container, col15, 15, "+15", "収集家", C_TEXT);

		// +20 貴族
		ClearChildren(_col20Container);
		BuildCollectorRow(_col20Container, col20, 20, "+20", "貴族", C_GOLD);
	}

	/// <summary>
	/// 取引商の1行分を構築（画像 + テキスト情報を縦に配置）
	/// </summary>
	private void BuildCollectorRow(HBoxContainer container, CollectorCard col, int bonus, string bonusTag, string fallbackName, Color activeColor)
	{
		if (col != null)
		{
			// 画像
			string p = ASSET_PATH + $"{col.Name}.png";
			if (Godot.FileAccess.FileExists(p))
			{
				var tex = new TextureRect();
				tex.Texture = GD.Load<Texture2D>(p);
				tex.CustomMinimumSize = new Vector2(32, 44);
				tex.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
				tex.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
				container.AddChild(tex);
			}

			// テキスト情報（縦並び）
			var infoVbox = new VBoxContainer();
			infoVbox.AddThemeConstantOverride("separation", 1);
			infoVbox.SizeFlagsHorizontal = SizeFlags.ExpandFill;
			container.AddChild(infoVbox);

			// ボーナスバッジ + 名前
			var nameColor = (bonus == 20) ? C_GOLD : C_BLUE;
			if (col.IsUsedThisRound) nameColor = C_RED;
			string nameText = col.IsUsedThisRound
				? $"{bonusTag} [{col.Name}] (売却済)"
				: $"{bonusTag} [{col.Name}]";
			infoVbox.AddChild(MakeLabel(nameText, 12, nameColor));

			// 条件テキスト
			var condLabel = MakeLabel(col.DisplayCondition, 11, C_FADED);
			condLabel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
			infoVbox.AddChild(condLabel);

			// 売却ボタンの常設
			bool canSell = false;
			if (col != null && !col.IsUsedThisRound && _gm != null && 
				_gm.Phase == GamePhase.SellPhase && 
				_gm.CurrentPlayer.IsHuman && 
				!_gm.CurrentPlayer.HasSoldToCollectorThisRound && 
				col.CanSellFromHand(_gm.CurrentPlayer.Hand))
			{
				canSell = true;
			}

			var sellBtn = MakeStyledButton(canSell ? "売却" : "売却不可", canSell ? C_GREEN : C_FADED, 75, 28);
			sellBtn.Disabled = !canSell;
			if (canSell)
			{
				sellBtn.Pressed += () => {
					OpenCollectorSellModal(col, bonus);
				};
			}
			container.AddChild(sellBtn);
		}
		else
		{
			var lbl = MakeLabel($"{bonusTag} {fallbackName}: (山札切れ)", 12, C_FADED);
			container.AddChild(lbl);
		}
	}

	private void RefreshMarket()
	{
		if (_gm?.Market == null) return;
		var market = _gm.Market;
		bool isHumanTurn = (_gm.Phase == GamePhase.SellPhase || _gm.Phase == GamePhase.BidPhase) && _gm.CurrentPlayer.IsHuman;

		// 次回入荷（購入不可・伏せ表示）
		ClearChildren(_nextShipmentRow);
		if (market.NextShipment.Count == 0)
		{
			_nextShipmentRow.AddChild(MakeLabel("（補充なし）", 11, C_FADED));
		}
		else
		{
			foreach (var card in market.NextShipment)
			{
				_nextShipmentRow.AddChild(MakeCardWidget(card, false, false, false));
			}
		}

		// 新着（購入/入札可能）
		ClearChildren(_newArrivalsRow);
		if (market.NewArrivals.Count == 0)
		{
			_newArrivalsRow.AddChild(MakeLabel("（空）", 11, C_FADED));
		}
		else
		{
			foreach (var card in market.NewArrivals)
			{
				bool sel = _selectedMarketCard == card;
				bool clickable = isHumanTurn && _gm.Phase == GamePhase.BidPhase; // 入札フェイズのみ選択可能
				var widget = MakeCardWidget(card, true, clickable, sel);
				if (clickable)
				{
					var c = card;
					((Button)widget).Pressed += () => OnMarketCardClicked(c);
				}
				_newArrivalsRow.AddChild(widget);
			}
		}

		// 市場（購入/入札可能）
		ClearChildren(_marketRowContainer);
		if (market.MarketRow.Count == 0)
		{
			_marketRowContainer.AddChild(MakeLabel("（空）", 11, C_FADED));
		}
		else
		{
			foreach (var card in market.MarketRow)
			{
				bool sel = _selectedMarketCard == card;
				bool clickable = isHumanTurn && _gm.Phase == GamePhase.BidPhase;
				var widget = MakeCardWidget(card, true, clickable, sel);
				if (clickable)
				{
					var c = card;
					((Button)widget).Pressed += () => OnMarketCardClicked(c);
				}
				_marketRowContainer.AddChild(widget);
			}
		}
	}

	private void RefreshPlayerPanels()
	{
		if (_gm?.Players == null) return;
		ClearChildren(_playerPanelsContainer);

		for (int idx = 0; idx < _gm.Players.Count; idx++)
		{
			var player = _gm.Players[idx];
			bool isCurrent = idx == _gm.CurrentPlayerIndex && !_gm.IsGameOver;

			var panelBg = isCurrent
				? new Color(0.12f, 0.25f, 0.42f)
				: new Color(0.10f, 0.13f, 0.19f);

			var panel = MakePanel(panelBg, 8);
			panel.SizeFlagsHorizontal = SizeFlags.ExpandFill;

			var margin = MakeMargin(panel, 10, 5, 10, 5);
			var vbox = new VBoxContainer();
			vbox.AddThemeConstantOverride("separation", 2);
			margin.AddChild(vbox);

			// プレイヤー名（現在のターンは矢印付き）
			string nameStr = isCurrent ? $"▶ {player.PlayerName}" : player.PlayerName;
			Color nameColor = player.IsHuman ? C_BLUE : new Color(0.7f, 0.72f, 0.82f);
			if (isCurrent) nameColor = C_GREEN;
			vbox.AddChild(MakeLabel(nameStr, 13, nameColor));

			// ギルダー (AIの所持金を隠す設定が有効な場合は "💰 ❓g" にする)
			string moneyText = (player.IsHuman || !_hideAiMoney) ? $"💰 {player.Guilders}g" : "💰 ❓g";
			vbox.AddChild(MakeLabel(moneyText, 15, C_GOLD));

			// マーカー数、手札、借金
			int debt = player.GetTotalDebt();
			string infoStr = $"🃏 {player.Hand.Count}枚  📌 {player.BidMarkersAvailable}/{player.MaxBidMarkers}";
			if (debt > 0) infoStr += $"  借金 {debt}g";
			Color infoColor = debt > 0 ? C_RED : C_FADED;
			vbox.AddChild(MakeLabel(infoStr, 11, infoColor));

			_playerPanelsContainer.AddChild(panel);
		}
	}

	private void RefreshHand()
	{
		ClearChildren(_handCardRow);
		if (_gm == null) return;

		var human = _gm.Players.FirstOrDefault(p => p.IsHuman);
		if (human == null) return;

		if (human.Hand.Count == 0)
		{
			_handCardRow.AddChild(MakeLabel("（手札なし）", 12, C_FADED));
			return;
		}

		foreach (var card in human.Hand)
		{
			bool sel = _selectedHandCards.Contains(card);
			// 売却フェイズか、または抵当（借金）返済可能な場合はクリック可能
			bool clickable = (_gm.Phase == GamePhase.SellPhase && _gm.CurrentPlayer.IsHuman) || card.IsFinanced;
			var widget = MakeCardWidget(card, true, clickable, sel, forHand: true);

			if (clickable)
			{
				var c = card;
				((Button)widget).Pressed += () => OnHandCardClicked(c);
			}
			_handCardRow.AddChild(widget);
		}
	}

	private void RefreshActionButtons()
	{
		if (_buyBtn == null) return;

		_buyBtn.Disabled = true;
		_financeBtn.Disabled = true;
		_sellBtn.Disabled = true;
		_passBtn.Disabled = true;

		_buyBtn.Text = "購入";
		_financeBtn.Text = "ローン";
		_sellBtn.Text = "売却";
		_passBtn.Text = "パス";

		if (_gm == null || _gm.IsGameOver) return;

		bool isHumanTurn = false;

		switch (_gm.Phase)
		{
			case GamePhase.SellPhase:
				isHumanTurn = _gm.CurrentPlayer.IsHuman;
				_passBtn.Disabled = !isHumanTurn;
				_passBtn.Text = "⏭ 売却を終了";

				int selectedCount = _selectedHandCards.Count;
				if (selectedCount == 1)
				{
					var card = _selectedHandCards[0];
					if (isHumanTurn)
					{
						if (card.IsFinanced)
						{
							// 返済可能
							int debt = card.FinanceDebt;
							_financeBtn.Text = $"📋 借金返済 ({debt}g)";
							_financeBtn.Disabled = _gm.CurrentPlayer.Guilders < debt;
						}
						else
						{
							// 通常売却
							int price = _gm.Market.GetMarketPrice(card);
							_sellBtn.Text = $"📤 市場に売却 (+{price}g)";
							_sellBtn.Disabled = false;
						}
					}
				}
				else if (selectedCount == 3)
				{
					if (isHumanTurn && !_gm.CurrentPlayer.HasSoldToCollectorThisRound)
					{
						var col10 = _gm.GetActiveCollector(10);
						var col15 = _gm.GetActiveCollector(15);
						var col20 = _gm.GetActiveCollector(20);

						if (col10 != null && col10.IsConditionMet(_selectedHandCards))
						{
							_buyBtn.Text = $"🤝 +10収集家へ売却";
							_buyBtn.Disabled = false;
						}
						if (col15 != null && col15.IsConditionMet(_selectedHandCards))
						{
							_financeBtn.Text = $"🤝 +15収集家へ売却";
							_financeBtn.Disabled = false;
						}
						if (col20 != null && !col20.IsUsedThisRound && col20.IsConditionMet(_selectedHandCards))
						{
							_sellBtn.Text = $"👑 +20貴族へ売却";
							_sellBtn.Disabled = false;
						}
					}
				}
				break;

			case GamePhase.BidPhase:
				isHumanTurn = _gm.CurrentPlayer.IsHuman;
				_passBtn.Disabled = !isHumanTurn;
				_passBtn.Text = "⏭ 入札を終了";

				if (isHumanTurn && _selectedMarketCard != null)
				{
					int limit = _gm.BidRound == 1 ? 2 : 1;
					if (_gm.CurrentPlacedBidsCount < limit && _gm.CurrentPlayer.BidMarkersAvailable > 0)
					{
						if (!_selectedMarketCard.BidPlayers.Contains(_gm.CurrentPlayer))
						{
							_buyBtn.Text = "📌 マーカーを置く";
							_buyBtn.Disabled = false;
						}
					}
				}
				break;

			case GamePhase.BuyPhase:
				if (!_gm.IsAuctionActive)
				{
					// 単独入札解決
					var card = _gm.CurrentResolvingCard;
					if (card != null && card.BidPlayers.Count == 1)
					{
						var winner = card.BidPlayers[0];
						if (winner.IsHuman)
						{
							int price = _gm.Market.GetMarketPrice(card);
							_buyBtn.Text = $"💰 現金で購入 ({price}g)";
							_buyBtn.Disabled = winner.Guilders < price;

							_financeBtn.Text = $"📋 ローンで購入";
							_financeBtn.Disabled = false;
						}
					}
				}
				else
				{
					// 競売アクティブ中
					if (_gm.AuctionActivePlayers.Count == 1 && _gm.AuctionHighestBidder.IsHuman)
					{
						// 落札現金かローン選択
						_buyBtn.Text = $"💰 現金で支払う ({_gm.AuctionHighestBid}g)";
						_buyBtn.Disabled = _gm.AuctionHighestBidder.Guilders < _gm.AuctionHighestBid;

						_financeBtn.Text = $"📋 ローンで支払う";
						_financeBtn.Disabled = false;
					}
					else
					{
						if (_gm.AuctionCurrentPlayerIndex >= 0 && _gm.AuctionCurrentPlayerIndex < _gm.AuctionActivePlayers.Count)
						{
							var currentBidPlayer = _gm.AuctionActivePlayers[_gm.AuctionCurrentPlayerIndex];
							if (currentBidPlayer.IsHuman)
							{
								int next1 = _gm.AuctionHighestBid + 1;
								int next5 = _gm.AuctionHighestBid + 5;
								int next10 = _gm.AuctionHighestBid + 10;

								_buyBtn.Text = $"🔥 {next1}g で入札";
								_buyBtn.Disabled = false;

								_financeBtn.Text = $"🔥 {next5}g で入札";
								_financeBtn.Disabled = false;

								_sellBtn.Text = $"🔥 {next10}g で入札";
								_sellBtn.Disabled = false;

								_passBtn.Text = "❌ 競売をパス";
								_passBtn.Disabled = false;
							}
						}
					}
				}
				break;
		}
	}

	private void ShowGameOver()
	{
		if (_gameOverOverlay == null) return;

		var ranking = _gm.GetFinalRanking();
		var sb = new StringBuilder();
		sb.AppendLine("─── 最終スコア ───\n");

		for (int i = 0; i < ranking.Count; i++)
		{
			string medal = i == 0 ? "🥇" : i == 1 ? "🥈" : i == 2 ? "🥉" : $"  {i + 1}位";
			string tag = ranking[i].player.IsHuman ? " ← あなた" : "";
			sb.AppendLine($"{medal} {ranking[i].player.PlayerName}: {ranking[i].score}g{tag}");
		}

		bool humanWon = ranking[0].player.IsHuman;
		_gameOverLabel.Text = humanWon ? "🎉 あなたの勝利！" : "💀 敗北しました...";
		_gameOverLabel.AddThemeColorOverride("font_color", humanWon ? C_GOLD : C_RED);
		_gameOverResultLabel.Text = sb.ToString();

		_gameOverOverlay.Visible = true;
	}

	// =============================================
	// 自動フェーズ制御
	// =============================================

	private void CheckAutoPhase()
	{
		if (_gm == null || _gm.IsGameOver) return;

		float delay = -1f;

		if (_gm.Phase == GamePhase.SellPhase || _gm.Phase == GamePhase.BidPhase)
		{
			if (!_gm.CurrentPlayer.IsHuman)
			{
				delay = AUTO_DELAY_AI;
			}
		}
		else if (_gm.Phase == GamePhase.BuyPhase)
		{
			if (!_gm.IsAuctionActive)
			{
				var card = _gm.CurrentResolvingCard;
				if (card != null && card.BidPlayers.Count == 1)
				{
					var winner = card.BidPlayers[0];
					if (!winner.IsHuman)
					{
						delay = AUTO_DELAY_AI;
					}
				}
			}
			else
			{
				// 競売中：現在の競売プレイヤーがAIかチェック
				if (_gm.AuctionActivePlayers.Count == 1 && _gm.AuctionHighestBidder != null && !_gm.AuctionHighestBidder.IsHuman)
				{
					// AIの落札後処理（支払い）
					delay = AUTO_DELAY_AI;
				}
				else if (_gm.AuctionActivePlayers.Count > 0)
				{
					if (_gm.AuctionCurrentPlayerIndex >= 0 && _gm.AuctionCurrentPlayerIndex < _gm.AuctionActivePlayers.Count)
					{
						var currentBidPlayer = _gm.AuctionActivePlayers[_gm.AuctionCurrentPlayerIndex];
						if (!currentBidPlayer.IsHuman)
						{
							delay = AUTO_DELAY_AI;
						}
					}
				}
			}
		}
		else if (_gm.Phase == GamePhase.CleanupPhase)
		{
			delay = AUTO_DELAY_CLEANUP;
		}

		if (delay > 0f)
		{
			_autoTimer.Stop();
			_autoTimer.Start(delay);
		}
	}

	private void OnAutoTimerFire()
	{
		if (_gm == null || _gm.IsGameOver) return;

		if (_gm.Phase == GamePhase.SellPhase || _gm.Phase == GamePhase.BidPhase)
		{
			if (!_gm.CurrentPlayer.IsHuman)
			{
				AIPlayer.ExecuteTurn(_gm);
			}
		}
		else if (_gm.Phase == GamePhase.BuyPhase)
		{
			if (!_gm.IsAuctionActive)
			{
				var card = _gm.CurrentResolvingCard;
				if (card != null && card.BidPlayers.Count == 1)
				{
					var winner = card.BidPlayers[0];
					if (!winner.IsHuman)
					{
						AIPlayer.ExecuteTurn(_gm);
					}
				}
			}
			else
			{
				// 競売中のAI処理
				if (_gm.AuctionActivePlayers.Count == 1 && _gm.AuctionHighestBidder != null && !_gm.AuctionHighestBidder.IsHuman)
				{
					// AIの落札後支払い処理
					AIPlayer.ExecuteTurn(_gm);
				}
				else if (_gm.AuctionActivePlayers.Count > 0)
				{
					if (_gm.AuctionCurrentPlayerIndex >= 0 && _gm.AuctionCurrentPlayerIndex < _gm.AuctionActivePlayers.Count)
					{
						var currentBidPlayer = _gm.AuctionActivePlayers[_gm.AuctionCurrentPlayerIndex];
						if (!currentBidPlayer.IsHuman)
						{
							AIPlayer.ExecuteTurn(_gm);
						}
					}
				}
			}
		}
		else if (_gm.Phase == GamePhase.CleanupPhase)
		{
			_gm.RunCleanupPhase();
		}

		RefreshUI();

		if (!_gm.IsGameOver)
			CheckAutoPhase();
	}

	// =============================================
	// イベントハンドラ
	// =============================================

	private void OnMarketCardClicked(TulipCard card)
	{
		_selectedMarketCard = (_selectedMarketCard == card) ? null : card;
		_selectedHandCards.Clear();
		RefreshUI();
	}

	private void OnHandCardClicked(TulipCard card)
	{
		if (_selectedHandCards.Contains(card))
		{
			_selectedHandCards.Remove(card);
		}
		else
		{
			if (_selectedHandCards.Count < 3)
			{
				_selectedHandCards.Add(card);
			}
			else
			{
				_selectedHandCards.RemoveAt(0);
				_selectedHandCards.Add(card);
			}
		}
		_selectedMarketCard = null;
		RefreshUI();
	}

	private void OnBuyPressed()
	{
		if (_gm == null) return;

		switch (_gm.Phase)
		{
			case GamePhase.SellPhase:
				if (_selectedHandCards.Count == 3)
				{
					bool ok = _gm.SellToCollector(_selectedHandCards, 10);
					if (ok) _selectedHandCards.Clear();
				}
				break;

			case GamePhase.BidPhase:
				if (_selectedMarketCard != null)
				{
					bool ok = _gm.PlaceBid(_selectedMarketCard);
					if (ok) _selectedMarketCard = null;
				}
				break;

			case GamePhase.BuyPhase:
				if (!_gm.IsAuctionActive)
				{
					_gm.ResolveSingleBid(false); // 現金購入
				}
				else
				{
					if (_gm.AuctionActivePlayers.Count == 1 && _gm.AuctionHighestBidder.IsHuman)
					{
						_gm.CompleteAuction(_gm.AuctionHighestBidder, _gm.AuctionHighestBid, false, false); // 現金落札
					}
					else
					{
						_gm.AuctionBid(_gm.AuctionHighestBid + 1); // +1g
					}
				}
				break;
		}
		RefreshUI();
		CheckAutoPhase();
	}

	private void OnFinancePressed()
	{
		if (_gm == null) return;

		switch (_gm.Phase)
		{
			case GamePhase.SellPhase:
				if (_selectedHandCards.Count == 3)
				{
					bool ok = _gm.SellToCollector(_selectedHandCards, 15);
					if (ok) _selectedHandCards.Clear();
				}
				else if (_selectedHandCards.Count == 1 && _selectedHandCards[0].IsFinanced)
				{
					bool ok = _gm.RepayFinance(_selectedHandCards[0]);
					if (ok) _selectedHandCards.Clear();
				}
				break;

			case GamePhase.BuyPhase:
				if (!_gm.IsAuctionActive)
				{
					_gm.ResolveSingleBid(true); // ローン購入
				}
				else
				{
					if (_gm.AuctionActivePlayers.Count == 1 && _gm.AuctionHighestBidder.IsHuman)
					{
						_gm.CompleteAuction(_gm.AuctionHighestBidder, _gm.AuctionHighestBid, false, true); // ローン落札
					}
					else
					{
						_gm.AuctionBid(_gm.AuctionHighestBid + 5); // +5g
					}
				}
				break;
		}
		RefreshUI();
		CheckAutoPhase();
	}

	private void OnSellPressed()
	{
		if (_gm == null) return;

		switch (_gm.Phase)
		{
			case GamePhase.SellPhase:
				if (_selectedHandCards.Count == 3)
				{
					bool ok = _gm.SellToCollector(_selectedHandCards, 20);
					if (ok) _selectedHandCards.Clear();
				}
				else if (_selectedHandCards.Count == 1)
				{
					bool ok = _gm.SellCardToMarket(_selectedHandCards[0]);
					if (ok) _selectedHandCards.Clear();
				}
				break;

			case GamePhase.BuyPhase:
				if (_gm.IsAuctionActive && _gm.AuctionActivePlayers.Count > 1)
				{
					_gm.AuctionBid(_gm.AuctionHighestBid + 10); // +10g
				}
				break;
		}
		RefreshUI();
		CheckAutoPhase();
	}

	private void OnPassPressed()
	{
		if (_gm == null) return;

		switch (_gm.Phase)
		{
			case GamePhase.SellPhase:
				_gm.PassSell();
				_selectedHandCards.Clear();
				break;

			case GamePhase.BidPhase:
				_gm.PassBid();
				_selectedMarketCard = null;
				break;

			case GamePhase.BuyPhase:
				if (_gm.IsAuctionActive && _gm.AuctionActivePlayers.Count > 1)
				{
					_gm.AuctionPass();
				}
				break;
		}
		RefreshUI();
		CheckAutoPhase();
	}

	// =============================================
	// カードウィジェット
	// =============================================

	private Button MakeCardWidget(TulipCard card, bool showPrice, bool clickable, bool isSelected, bool forHand = false)
	{
		var btn = new Button();
		btn.CustomMinimumSize = new Vector2(forHand ? 72 : 65, forHand ? 80 : 72);
		btn.ClipText = true;

		// 1. 背景用 TextureRect
		var texRect = new TextureRect();
		texRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		texRect.StretchMode = TextureRect.StretchModeEnum.Scale;
		texRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		btn.AddChild(texRect);
		btn.MoveChild(texRect, 0); // 背面に配置

		string imgFile = GetCardImageFile(card, showPrice);
		string p = ASSET_PATH + imgFile;
		if (Godot.FileAccess.FileExists(p))
		{
			texRect.Texture = GD.Load<Texture2D>(p);
		}



		// 2. カードのテキスト重ね表示（ButtonのTextの代わりに前面のLabelを使用）
		var margin = new MarginContainer();
		margin.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		margin.MouseFilter = Control.MouseFilterEnum.Ignore;
		margin.AddThemeConstantOverride("margin_left", 4);
		margin.AddThemeConstantOverride("margin_right", 4);
		margin.AddThemeConstantOverride("margin_top", 4);
		margin.AddThemeConstantOverride("margin_bottom", 4);
		btn.AddChild(margin);

		var vbox = new VBoxContainer();
		vbox.MouseFilter = Control.MouseFilterEnum.Ignore;
		vbox.AddThemeConstantOverride("separation", 1);
		vbox.Alignment = BoxContainer.AlignmentMode.Center;
		margin.AddChild(vbox);

		// テキスト色の決定
		Color textColor = isSelected ? C_GOLD : C_TEXT;
		if (!showPrice) textColor = C_FADED;

		if (showPrice)
		{
			if (card.IsBlackTulip)
			{
				var lblTitle = MakeLabel("Black", 14, textColor);
				lblTitle.HorizontalAlignment = HorizontalAlignment.Center;
				lblTitle.AddThemeConstantOverride("outline_size", 3);
				lblTitle.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.05f, 0.08f));
				vbox.AddChild(lblTitle);

				var lblPrice = MakeLabel("120g", 12, textColor);
				lblPrice.HorizontalAlignment = HorizontalAlignment.Center;
				lblPrice.AddThemeConstantOverride("outline_size", 3);
				lblPrice.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.05f, 0.08f));
				vbox.AddChild(lblPrice);
			}
			else
			{
				// 品種名 (例: A-1, B-2 など)
				var lblTitle = MakeLabel($"{card.Rank}-{card.VarietyNumber}", 14, textColor);
				lblTitle.HorizontalAlignment = HorizontalAlignment.Center;
				lblTitle.AddThemeConstantOverride("outline_size", 3);
				lblTitle.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.05f, 0.08f));
				vbox.AddChild(lblTitle);

				if (_gm?.Market != null)
				{
					int price = _gm.Market.GetMarketPrice(card);
					var lblPrice = MakeLabel($"{price}g", 12, textColor);
					lblPrice.HorizontalAlignment = HorizontalAlignment.Center;
					lblPrice.AddThemeConstantOverride("outline_size", 3);
					lblPrice.AddThemeColorOverride("font_outline_color", new Color(0.04f, 0.05f, 0.08f));
					vbox.AddChild(lblPrice);
				}
			}
		}
		else
		{
			var lblUnknown = MakeLabel("?", 12, textColor);
			lblUnknown.HorizontalAlignment = HorizontalAlignment.Center;
			lblUnknown.AddThemeConstantOverride("outline_size", 2);
			lblUnknown.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.1f, 0.15f));
			vbox.AddChild(lblUnknown);
		}

		if (card.IsFinanced)
		{
			var lblDebt = MakeLabel("📋借金", 8, C_RED);
			lblDebt.HorizontalAlignment = HorizontalAlignment.Center;
			lblDebt.AddThemeConstantOverride("outline_size", 2);
			lblDebt.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.1f, 0.15f));
			vbox.AddChild(lblDebt);
		}

		// 入札マーカーがある場合
		if (card.BidPlayers != null && card.BidPlayers.Count > 0)
		{
			string bidNames = string.Join(",", card.BidPlayers.Select(p => p.PlayerName.Replace("プレイヤー", "P").Replace("AI ", "A")));
			
			// マーカーの背景とテキストを綺麗に表示
			var markerPanel = new PanelContainer();
			markerPanel.MouseFilter = Control.MouseFilterEnum.Ignore;
			
			// 少し半透明の青背景にして目立たせる
			markerPanel.AddThemeStyleboxOverride("panel", MakeStyleBox(new Color(0.18f, 0.40f, 0.88f, 0.85f), 3));
			
			var markerMargin = new MarginContainer();
			markerMargin.MouseFilter = Control.MouseFilterEnum.Ignore;
			markerMargin.AddThemeConstantOverride("margin_left", 2);
			markerMargin.AddThemeConstantOverride("margin_right", 2);
			markerMargin.AddThemeConstantOverride("margin_top", 1);
			markerMargin.AddThemeConstantOverride("margin_bottom", 1);
			markerPanel.AddChild(markerMargin);
			
			var lblMarker = MakeLabel($"📌{bidNames}", 8, C_GOLD);
			lblMarker.HorizontalAlignment = HorizontalAlignment.Center;
			lblMarker.AddThemeConstantOverride("outline_size", 2);
			lblMarker.AddThemeColorOverride("font_outline_color", new Color(0.08f, 0.1f, 0.15f));
			markerMargin.AddChild(lblMarker);
			
			vbox.AddChild(markerPanel);
		}

		// スタイル（選択状態によるボーダー強調）
		Color baseColor = isSelected ? new Color(0.18f, 0.40f, 0.88f, 0.4f) : new Color(0, 0, 0, 0f);
		if (isSelected)
		{
			var selectedStyle = MakeStyleBoxBordered(baseColor, 6, new Color(0.3f, 0.62f, 1.0f), 3);
			btn.AddThemeStyleboxOverride("normal", selectedStyle);
			btn.AddThemeStyleboxOverride("hover", selectedStyle);
			btn.AddThemeStyleboxOverride("pressed", selectedStyle);
			btn.AddThemeStyleboxOverride("disabled", selectedStyle);
		}
		else
		{
			var transStyle = MakeStyleBox(baseColor, 6);
			btn.AddThemeStyleboxOverride("normal", transStyle);
			btn.AddThemeStyleboxOverride("hover", MakeStyleBox(new Color(1f, 1f, 1f, 0.12f), 6));
			btn.AddThemeStyleboxOverride("pressed", MakeStyleBox(new Color(0f, 0f, 0f, 0.15f), 6));
			btn.AddThemeStyleboxOverride("disabled", transStyle);
		}

		btn.Disabled = !clickable;
		return btn;
	}

	private static string GetCardImageFile(TulipCard card, bool showPrice)
	{
		if (!showPrice) return "チューリップカード裏面.png";
		if (card.IsBlackTulip) return "BLACK.png";

		return card.Color switch
		{
			TulipColor.Yellow => card.Rank switch
			{
				TulipRank.A => "等級B YELLOW.png", // 存在しないためBで代用
				TulipRank.B => "等級B YELLOW.png",
				_ => "等級C YELLOW.png"
			},
			TulipColor.Red => card.Rank switch
			{
				TulipRank.A => "等級A RED.png",
				TulipRank.B => "等級A RED.png", // 存在しないためAで代用
				_ => "等級C RED.png"
			},
			TulipColor.White => card.Rank switch
			{
				TulipRank.A => "等級B WHITE.png", // 存在しないためBで代用
				TulipRank.B => "等級B WHITE.png",
				_ => "等級C WHITE.png"
			},
			_ => "チューリップカード裏面.png"
		};
	}

	private Color GetCardBgColor(TulipCard card, bool showPrice, bool isSelected)
	{
		Color base_;

		if (!showPrice) // 次回入荷（伏せ）
		{
			base_ = C_CARD_FADED;
		}
		else if (card.IsBlackTulip)
		{
			base_ = C_TULIP_BLACK;
		}
		else
		{
			base_ = card.Color switch
			{
				TulipColor.Yellow => C_TULIP_YELLOW,
				TulipColor.Red => C_TULIP_RED,
				TulipColor.White => C_TULIP_WHITE,
				_ => new Color(0.5f, 0.5f, 0.5f)
			};
		}

		if (isSelected)
			base_ = base_.Lerp(C_SELECTED, 0.32f);

		return base_;
	}

	private static Color GetCardTextColor(TulipCard card, bool showPrice)
	{
		if (!showPrice) return new Color(0.48f, 0.53f, 0.60f);
		if (card.IsBlackTulip) return new Color(0.82f, 0.78f, 0.90f);
		if (card.Color == TulipColor.White) return new Color(0.12f, 0.15f, 0.22f);
		return new Color(0.10f, 0.06f, 0.06f);
	}

	private static string GetTulipEmoji(TulipColor color)
	{
		return color switch
		{
			TulipColor.Yellow => "🌼",
			TulipColor.Red => "🌺",
			TulipColor.White => "🤍",
			_ => "🌸"
		};
	}

	// =============================================
	// フェーズ表示
	// =============================================

	private static string GetPhaseText(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.PrepPhase => "[準備中...]",
			GamePhase.SellPhase => "[売却フェイズ]",
			GamePhase.BidPhase => "[購入: 入札フェイズ]",
			GamePhase.BuyPhase => "[購入: 競り・解決中]",
			GamePhase.CleanupPhase => "[整理中...]",
			GamePhase.GameOver => "[ゲーム終了]",
			_ => "[?]"
		};
	}

	private static Color GetPhaseColor(GamePhase phase)
	{
		return phase switch
		{
			GamePhase.PrepPhase => new Color(0.82f, 0.42f, 0.95f),
			GamePhase.SellPhase => new Color(0.28f, 0.88f, 0.42f),
			GamePhase.BidPhase => new Color(0.92f, 0.62f, 0.20f),
			GamePhase.BuyPhase => new Color(0.92f, 0.40f, 0.20f),
			GamePhase.CleanupPhase => new Color(0.50f, 0.70f, 0.90f),
			GamePhase.GameOver => new Color(0.92f, 0.30f, 0.30f),
			_ => new Color(0.70f, 0.70f, 0.75f)
		};
	}

	// =============================================
	// ユーティリティ
	// =============================================

	private static void ClearChildren(Node parent)
	{
		if (parent == null) return;
		foreach (Node child in parent.GetChildren().ToArray())
		{
			parent.RemoveChild(child);
			child.QueueFree();
		}
	}

	private static PanelContainer MakePanel(Color bg, int radius)
	{
		var panel = new PanelContainer();
		panel.AddThemeStyleboxOverride("panel", MakeStyleBox(bg, radius));
		return panel;
	}

	private static MarginContainer MakeMargin(Control parent, int l, int t, int r, int b)
	{
		var m = new MarginContainer();
		m.AddThemeConstantOverride("margin_left", l);
		m.AddThemeConstantOverride("margin_top", t);
		m.AddThemeConstantOverride("margin_right", r);
		m.AddThemeConstantOverride("margin_bottom", b);
		parent.AddChild(m);
		return m;
	}

	private static Label MakeLabel(string text, int fontSize, Color color)
	{
		var lbl = new Label();
		lbl.Text = text;
		lbl.AddThemeFontSizeOverride("font_size", fontSize);
		lbl.AddThemeColorOverride("font_color", color);
		return lbl;
	}

	private static Control MakeSpacer()
	{
		var s = new Control();
		s.SizeFlagsHorizontal = SizeFlags.ExpandFill;
		return s;
	}

	private static HSeparator MakeSeparator()
	{
		return new HSeparator();
	}

	private static Button MakeStyledButton(string text, Color color, float minW = 0, float minH = 36)
	{
		var btn = new Button();
		btn.Text = text;
		if (minW > 0 || minH > 0)
			btn.CustomMinimumSize = new Vector2(minW, minH);

		btn.AddThemeStyleboxOverride("normal", MakeStyleBox(color.Darkened(0.42f), 6));
		btn.AddThemeStyleboxOverride("hover", MakeStyleBox(color.Darkened(0.22f), 6));
		btn.AddThemeStyleboxOverride("pressed", MakeStyleBox(color.Darkened(0.08f), 6));
		btn.AddThemeStyleboxOverride("disabled", MakeStyleBox(color.Darkened(0.62f), 6));
		btn.AddThemeColorOverride("font_color", new Color(0.90f, 0.94f, 1.0f));
		btn.AddThemeColorOverride("font_color_disabled", new Color(0.45f, 0.48f, 0.55f));
		btn.AddThemeFontSizeOverride("font_size", 12);

		return btn;
	}

	private static StyleBoxFlat MakeStyleBox(Color bg, int radius)
	{
		var s = new StyleBoxFlat();
		s.BgColor = bg;
		s.CornerRadiusTopLeft = radius;
		s.CornerRadiusTopRight = radius;
		s.CornerRadiusBottomLeft = radius;
		s.CornerRadiusBottomRight = radius;
		return s;
	}

	private static StyleBoxFlat MakeStyleBoxBordered(Color bg, int radius, Color borderColor, int borderW)
	{
		var s = MakeStyleBox(bg, radius);
		s.BorderColor = borderColor;
		s.BorderWidthTop = borderW;
		s.BorderWidthBottom = borderW;
		s.BorderWidthLeft = borderW;
		s.BorderWidthRight = borderW;
		return s;
	}

	// =============================================
	// 収集家への売却選択モーダル
	// =============================================

	private void BuildCollectorSellOverlay()
	{
		_collectorSellOverlay = new ColorRect();
		_collectorSellOverlay.Color = new Color(0.04f, 0.05f, 0.08f, 0.85f); // ダークで高級感のある半透明背景
		_collectorSellOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_collectorSellOverlay.MouseFilter = Control.MouseFilterEnum.Stop;
		_collectorSellOverlay.Visible = false;
		AddChild(_collectorSellOverlay);

		var center = new CenterContainer();
		_collectorSellOverlay.AddChild(center);
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		var panel = MakePanel(C_PANEL, 16);
		panel.CustomMinimumSize = new Vector2(620, 360);
		center.AddChild(panel);

		var margin = MakeMargin(panel, 24, 20, 24, 20);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 14);
		margin.AddChild(vbox);

		// タイトル
		_colSellTitleLabel = MakeLabel("🤝 収集家への売却", 18, C_GOLD);
		_colSellTitleLabel.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(_colSellTitleLabel);

		// 説明
		_colSellDescLabel = MakeLabel("売却するカードを3枚選択してください。", 12, C_TEXT);
		_colSellDescLabel.HorizontalAlignment = HorizontalAlignment.Center;
		vbox.AddChild(_colSellDescLabel);

		vbox.AddChild(MakeSeparator());

		// カード並び用のコンテナ
		_colSellCardContainer = new HBoxContainer();
		_colSellCardContainer.Alignment = BoxContainer.AlignmentMode.Center;
		_colSellCardContainer.AddThemeConstantOverride("separation", 10);
		vbox.AddChild(_colSellCardContainer);

		vbox.AddChild(MakeSeparator());

		// ボタン
		var btnHBox = new HBoxContainer();
		btnHBox.Alignment = BoxContainer.AlignmentMode.Center;
		btnHBox.AddThemeConstantOverride("separation", 24);
		vbox.AddChild(btnHBox);

		_colSellConfirmBtn = MakeStyledButton("売却決定", C_GREEN, 160, 38);
		_colSellConfirmBtn.Pressed += OnCollectorSellConfirmPressed;
		btnHBox.AddChild(_colSellConfirmBtn);

		_colSellCancelBtn = MakeStyledButton("キャンセル", C_RED, 160, 38);
		_colSellCancelBtn.Pressed += () => {
			_collectorSellOverlay.Visible = false;
			_currentColSellCollector = null;
			_selectedColSellCards.Clear();
		};
		btnHBox.AddChild(_colSellCancelBtn);
	}

	private void OpenCollectorSellModal(CollectorCard col, int bonus)
	{
		if (col == null || _gm == null) return;

		_currentColSellCollector = col;
		_currentColSellBonus = bonus;
		_selectedColSellCards.Clear();

		_colSellTitleLabel.Text = $"🤝 [{col.Name}] への売却 (ボーナス +{bonus}g)";
		_colSellDescLabel.Text = $"条件: {col.DisplayCondition}\n売却する3枚を選んでください。";

		// 手札の中で売却対象になりうるカード（ブラックチューリップ・借金中以外）を候補とする
		var candidates = _gm.CurrentPlayer.Hand.Where(c => !c.IsFinanced && !c.IsBlackTulip).ToList();

		// 自動初期選択の補助（1つ以上の組み合わせがあるなら、最初のものを自動で選んでおく）
		var allSets = col.FindAllMatchingSets(_gm.CurrentPlayer.Hand);
		if (allSets.Count > 0)
		{
			foreach (var c in allSets[0])
			{
				_selectedColSellCards.Add(c);
			}
		}

		UpdateCollectorSellModalUI(candidates);
		_collectorSellOverlay.Visible = true;
	}

	private void UpdateCollectorSellModalUI(List<TulipCard> candidates)
	{
		ClearChildren(_colSellCardContainer);

		foreach (var card in candidates)
		{
			bool isSel = _selectedColSellCards.Contains(card);
			
			// 収集家選択用のカードボタンを作成
			var cardBtn = MakeCardWidget(card, showPrice: true, clickable: true, isSelected: isSel, forHand: true);
			
			// ボタンが押されたときのトグル処理
			cardBtn.Pressed += () => {
				if (_selectedColSellCards.Contains(card))
				{
					_selectedColSellCards.Remove(card);
				}
				else
				{
					if (_selectedColSellCards.Count < 3)
					{
						_selectedColSellCards.Add(card);
					}
					else
					{
						_selectedColSellCards.RemoveAt(0);
						_selectedColSellCards.Add(card);
					}
				}
				UpdateCollectorSellModalUI(candidates);
			};

			_colSellCardContainer.AddChild(cardBtn);
		}

		// 確認ボタンの有効状態とテキスト更新
		bool valid = _currentColSellCollector.IsConditionMet(_selectedColSellCards);
		_colSellConfirmBtn.Disabled = !valid;
		_colSellConfirmBtn.Text = valid ? "売却決定" : $"カードを選択中 ({_selectedColSellCards.Count}/3)";
	}

	private void OnCollectorSellConfirmPressed()
	{
		if (_gm == null || _currentColSellCollector == null) return;

		if (_currentColSellCollector.IsConditionMet(_selectedColSellCards))
		{
			bool ok = _gm.SellToCollector(_selectedColSellCards, _currentColSellBonus);
			if (ok)
			{
				_selectedHandCards.Clear();
				_collectorSellOverlay.Visible = false;
				_currentColSellCollector = null;
				_selectedColSellCards.Clear();
				RefreshUI();
				CheckAutoPhase();
			}
		}
	}

	// =============================================
	// ルールブック閲覧モーダル
	// =============================================

	private void BuildRulebookOverlay()
	{
		_rulebookOverlay = new ColorRect();
		_rulebookOverlay.Color = new Color(0.04f, 0.05f, 0.08f, 0.90f); // 暗い半透明
		_rulebookOverlay.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		_rulebookOverlay.MouseFilter = Control.MouseFilterEnum.Stop;
		_rulebookOverlay.Visible = false;
		AddChild(_rulebookOverlay);

		var center = new CenterContainer();
		_rulebookOverlay.AddChild(center);
		center.SetAnchorsPreset(Control.LayoutPreset.FullRect);

		var panel = MakePanel(C_PANEL, 16);
		panel.CustomMinimumSize = new Vector2(1000, 660); // 画面に合わせた大きめのパネル
		center.AddChild(panel);

		var margin = MakeMargin(panel, 20, 16, 20, 16);
		var vbox = new VBoxContainer();
		vbox.AddThemeConstantOverride("separation", 10);
		margin.AddChild(vbox);

		// ヘッダー（タイトル + 閉じるボタン）
		var header = new HBoxContainer();
		vbox.AddChild(header);

		header.AddChild(MakeLabel("📖 公式ルールブック", 16, C_GOLD));
		header.AddChild(MakeSpacer());

		_rulebookCloseBtn = MakeStyledButton("閉じる", C_RED, 100, 32);
		_rulebookCloseBtn.Pressed += () => {
			_rulebookOverlay.Visible = false;
		};
		header.AddChild(_rulebookCloseBtn);

		vbox.AddChild(MakeSeparator());

		// 中央：画像表示部
		var imgPanel = MakePanel(new Color(0.05f, 0.07f, 0.10f), 8);
		imgPanel.CustomMinimumSize = new Vector2(960, 520);
		imgPanel.SizeFlagsVertical = SizeFlags.ExpandFill;
		vbox.AddChild(imgPanel);

		_rulebookImageRect = new TextureRect();
		_rulebookImageRect.ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize;
		_rulebookImageRect.StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered;
		_rulebookImageRect.SetAnchorsPreset(Control.LayoutPreset.FullRect);
		imgPanel.AddChild(_rulebookImageRect);

		vbox.AddChild(MakeSeparator());

		// フッター（前ページ、ページ表示、次ページ）
		var footer = new HBoxContainer();
		footer.Alignment = BoxContainer.AlignmentMode.Center;
		footer.AddThemeConstantOverride("separation", 30);
		vbox.AddChild(footer);

		_rulebookPrevBtn = MakeStyledButton("◀ 前のページ", C_BLUE, 140, 36);
		_rulebookPrevBtn.Pressed += () => {
			if (_currentRulebookPage > 1)
			{
				_currentRulebookPage--;
				UpdateRulebookPage();
			}
		};
		footer.AddChild(_rulebookPrevBtn);

		_rulebookPageLabel = MakeLabel("1 / 12 ページ", 14, C_TEXT);
		_rulebookPageLabel.HorizontalAlignment = HorizontalAlignment.Center;
		footer.AddChild(_rulebookPageLabel);

		_rulebookNextBtn = MakeStyledButton("次のページ ▶", C_BLUE, 140, 36);
		_rulebookNextBtn.Pressed += () => {
			if (_currentRulebookPage < TOTAL_RULEBOOK_PAGES)
			{
				_currentRulebookPage++;
				UpdateRulebookPage();
			}
		};
		footer.AddChild(_rulebookNextBtn);
	}

	private void OpenRulebook()
	{
		_currentRulebookPage = 1;
		UpdateRulebookPage();
		_rulebookOverlay.Visible = true;
	}

	private void UpdateRulebookPage()
	{
		string pageStr = _currentRulebookPage.ToString("D2");
		string path = $"{RULEBOOK_PATH}{pageStr}.png";

		if (Godot.FileAccess.FileExists(path))
		{
			_rulebookImageRect.Texture = GD.Load<Texture2D>(path);
		}
		else
		{
			_rulebookImageRect.Texture = null;
		}

		_rulebookPageLabel.Text = $"{_currentRulebookPage} / {TOTAL_RULEBOOK_PAGES} ページ";
		_rulebookPrevBtn.Disabled = _currentRulebookPage == 1;
		_rulebookNextBtn.Disabled = _currentRulebookPage == TOTAL_RULEBOOK_PAGES;
	}
}
