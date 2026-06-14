using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// ゲームのフェーズ（公式ルール準拠）
/// </summary>
public enum GamePhase
{
	TitleScreen,    // タイトル/プレイヤー選択画面
	PrepPhase,      // 準備フェイズ (相場変動、入荷、スタートプレイヤー変更)
	SellPhase,      // 売却フェイズ (市場・収集家への売却)
	BidPhase,       // 入札フェイズ (マーカーの二巡配置)
	BuyPhase,       // 競り・購入解決フェイズ (購入と競りの処理)
	CleanupPhase,   // 整理フェイズ (需給反映、不要カード廃棄)
	GameOver        // ゲーム終了
}

/// <summary>
/// ゲームの進行・状態を管理するクラス
/// Tulip Bubble 2022 ルールブックに完全準拠
/// </summary>
public partial class GameManager : RefCounted
{
	public MarketBoard Market { get; private set; }
	public EventDeck Events { get; private set; }
	public List<Player> Players { get; private set; }
	public int CurrentPlayerIndex { get; private set; }
	public GamePhase Phase { get; private set; }
	public int Round { get; private set; }
	public string LastEventDescription { get; private set; }
	public bool IsGameOver { get; private set; }
	private string _statusMessage = "";
	public string StatusMessage
	{
		get => _statusMessage;
		private set
		{
			_statusMessage = value;
			if (!string.IsNullOrEmpty(value) && (ActionLog.Count == 0 || ActionLog[^1] != value))
			{
				ActionLog.Add(value);
			}
		}
	}
	public List<string> ActionLog { get; } = new List<string>();

	public int StartPlayerIndex { get; private set; }
	public int BidRound { get; private set; } // 入札の周回数 (1か2)
	public int CurrentPlacedBidsCount { get; private set; } // 今の手番での配置数

	// 競売管理用データ
	public bool IsAuctionActive { get; private set; }
	public TulipCard CurrentAuctionCard { get; private set; }
	public int AuctionHighestBid { get; private set; }
	public Player AuctionHighestBidder { get; private set; }
	public List<Player> AuctionActivePlayers { get; private set; }
	public int AuctionCurrentPlayerIndex { get; private set; }
	public int AuctionStarterPrice { get; private set; }

	// 現在解決中のカードリスト
	public List<TulipCard> CardsToResolve { get; private set; }
	public TulipCard CurrentResolvingCard => (CardsToResolve != null && CardsToResolve.Count > 0) ? CardsToResolve[0] : null;

	public Player CurrentPlayer => (Players != null && Players.Count > 0)
		? Players[CurrentPlayerIndex]
		: null;

	public Player StartPlayer => (Players != null && Players.Count > 0)
		? Players[StartPlayerIndex]
		: null;

	/// <summary>
	/// ゲームをセットアップする
	/// </summary>
	public void Setup(int humanCount, int aiCount, int eventDeckSize = 10)
	{
		int total = humanCount + aiCount;
		Players = new List<Player>();

		for (int i = 0; i < humanCount; i++)
		{
			var p = new Player();
			p.Initialize(i, $"プレイヤー{i + 1}", true);
			Players.Add(p);
		}
		for (int i = 0; i < aiCount; i++)
		{
			var p = new Player();
			p.Initialize(humanCount + i, $"AI {i + 1}", false);
			Players.Add(p);
		}

		Market = new MarketBoard();
		Market.Setup(total);

		// 初期手札の配布（等級Bから1枚、等級Cから1枚をランダムに配る）
		var rng = new Random();
		foreach (var p in Players)
		{
			// 等級Bを探す
			var bCard = Market.TulipDeck.FirstOrDefault(c => c.Rank == TulipRank.B && !c.IsBlackTulip);
			if (bCard != null)
			{
				Market.TulipDeck.Remove(bCard);
				p.AddCard(bCard);
			}

			// 等級Cを探す
			var cCard = Market.TulipDeck.FirstOrDefault(c => c.Rank == TulipRank.C && !c.IsBlackTulip);
			if (cCard != null)
			{
				Market.TulipDeck.Remove(cCard);
				p.AddCard(cCard);
			}
		}

		Events = new EventDeck();
		Events.Setup(eventDeckSize);

		CurrentPlayerIndex = 0;
		StartPlayerIndex = 0;
		Round = 1;
		IsGameOver = false;
		LastEventDescription = "";
		StatusMessage = "ゲーム開始！準備フェイズを開始します。";

		Phase = GamePhase.PrepPhase;
		RunPrepPhase();
	}

	/// <summary>
	/// 準備フェイズを実行する
	/// </summary>
	public void RunPrepPhase()
	{
		Phase = GamePhase.PrepPhase;

		// 前ターンの価格レベルを記録
		if (Market != null)
		{
			Market.RecordPreviousPriceLevels();
		}

		// 1. 相場変動
		var eventCard = Events.DrawEvent();
		if (eventCard == null)
		{
			LastEventDescription = "📢 イベントデッキが切れました！バブルバースト！";
			IsGameOver = true;
			Phase = GamePhase.GameOver;
			StatusMessage = "バブルバースト！ゲーム終了！";
			return;
		}

		LastEventDescription = $"📢 {eventCard.Description}";
		bool isBubbleBust = Events.ApplyEvent(eventCard, Market);

		if (isBubbleBust)
		{
			ResolveBubbleBust();
			IsGameOver = true;
			Phase = GamePhase.GameOver;
			return;
		}

		// 2. 入荷（第1ラウンドはスキップ）
		if (Round > 1)
		{
			// 入荷予定（NextShipment）のものを入荷分（NewArrivals）へ移動
			Market.NewArrivals.AddRange(Market.NextShipment);
			Market.NextShipment.Clear();

			// 入荷予定に補充
			int cardsPerRow = Players.Count + 2;
			for (int i = 0; i < cardsPerRow && Market.TulipDeck.Count > 0; i++)
			{
				Market.NextShipment.Add(Market.TulipDeck[0]);
				Market.TulipDeck.RemoveAt(0);
			}
		}

		// 3. 親（スタートプレイヤー）の変更（第1ラウンドはスキップ）
		if (Round > 1)
		{
			StartPlayerIndex = (StartPlayerIndex + 1) % Players.Count;
		}

		StatusMessage = $"ラウンド {Round} 準備完了。売却フェイズに進みます。";
		Phase = GamePhase.SellPhase;
		CurrentPlayerIndex = StartPlayerIndex;
	}

	/// <summary>
	/// バブル崩壊時の精算処理
	/// </summary>
	private void ResolveBubbleBust()
	{
		StatusMessage = "バブルバースト！市場が崩壊しました。手元カードは0gになり、借金のみ精算します。";
		foreach (var p in Players)
		{
			int debt = p.GetTotalDebt();
			p.Pay(debt); // 現金を減らす
			p.Hand.Clear(); // チューリップカードは無価値になり消滅
			p.ResetBidMarkers();
		}
	}

	/// <summary>
	/// 手札のカードを市場へ売却
	/// </summary>
	public bool SellCardToMarket(TulipCard card)
	{
		if (Phase != GamePhase.SellPhase) return false;
		var player = CurrentPlayer;
		if (player == null || !player.Hand.Contains(card)) return false;

		int marketPrice = Market.GetMarketPrice(card);
		int netGain = marketPrice;

		// 抵当入りのカードの場合は借金額を引き、精算
		if (card.IsFinanced)
		{
			netGain -= card.FinanceDebt;
			card.IsFinanced = false;
			card.FinanceDebt = 0;
		}

		player.RemoveCard(card);
		player.Receive(netGain);

		// 市場の「売り場 (MarketRow)」にカードが追加される
		Market.MarketRow.Add(card);

		StatusMessage = $"{player.PlayerName}が「{card.GetDisplayName()}」を市場に売却しました。(受取: {netGain}g)";
		return true;
	}

	/// <summary>
	/// 現在公開中の特定の収集家カードを取得
	/// </summary>
	public CollectorCard GetActiveCollector(int bonus)
	{
		if (Market == null) return null;
		return bonus switch
		{
			10 => Market.CollectorPile10.LastOrDefault(),
			15 => Market.CollectorPile15.LastOrDefault(),
			20 => Market.CollectorPile20.LastOrDefault(),
			_ => null
		};
	}

	/// <summary>
	/// 手札のセットを収集家に売却
	/// </summary>
	public bool SellToCollector(List<TulipCard> cards, int bonusAmount)
	{
		if (Phase != GamePhase.SellPhase) return false;
		var player = CurrentPlayer;
		if (player == null) return false;

		if (player.HasSoldToCollectorThisRound)
		{
			StatusMessage = "このラウンドはすでに収集家に売却済みです（1ラウンドに1人まで）";
			return false;
		}

		var collector = GetActiveCollector(bonusAmount);
		if (collector == null || collector.IsUsedThisRound)
		{
			StatusMessage = "該当の収集家カードは現在利用できません。";
			return false;
		}

		// 手札チェック
		if (cards.Any(c => !player.Hand.Contains(c))) return false;

		// 条件チェック
		if (!collector.IsConditionMet(cards))
		{
			StatusMessage = $"{collector.Name}の条件（{collector.DisplayCondition}）を満たしていません。";
			return false;
		}

		// 売却処理
		int marketPriceSum = cards.Sum(c => Market.GetMarketPrice(c));
		int totalPayout = marketPriceSum + collector.Bonus;

		foreach (var card in cards)
		{
			player.RemoveCard(card);
		}

		player.Receive(totalPayout);
		player.HasSoldToCollectorThisRound = true;

		// 収集家山札の更新
		if (collector.Bonus == 20)
		{
			// 貴族は動かさず、今ラウンド使用済みに
			collector.IsUsedThisRound = true;
		}
		else
		{
			// +10, +15山札は売却されたカードを底に移す
			var pile = collector.Bonus == 10 ? Market.CollectorPile10 : Market.CollectorPile15;
			pile.Remove(collector);
			pile.Insert(0, collector);
		}

		StatusMessage = $"{player.PlayerName}が{collector.Name}にカードを売却し、計{totalPayout}gを獲得しました！";
		return true;
	}

	/// <summary>
	/// 売却手番をパス（終了）
	/// </summary>
	public void PassSell()
	{
		if (Phase != GamePhase.SellPhase) return;
		StatusMessage = $"{CurrentPlayer.PlayerName}が売却を終えました。";
		
		CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;
		if (CurrentPlayerIndex == StartPlayerIndex)
		{
			StartBidPhase();
		}
	}

	/// <summary>
	/// 入札フェイズを開始
	/// </summary>
	private void StartBidPhase()
	{
		Phase = GamePhase.BidPhase;
		BidRound = 1;
		CurrentPlayerIndex = StartPlayerIndex;
		CurrentPlacedBidsCount = 0;

		// 黒いチューリップ即時勝利のチェック
		CheckBlackTulipWin();
		if (IsGameOver) return;

		// すべての市場カードの入札者リストをクリア
		var allCards = Market.GetBuyableCards();
		foreach (var c in allCards)
		{
			c.BidPlayers.Clear();
		}

		StatusMessage = "購入フェイズ（入札1周目）。カードにマーカーを置いてください。";
	}

	/// <summary>
	/// 黒いチューリップ購入勝利チェック
	/// </summary>
	public void CheckBlackTulipWin()
	{
		var potentialWinners = new List<Player>();
		foreach (var p in Players)
		{
			if (p.GetTotalDebt() == 0 && p.Guilders >= MarketBoard.BlackTulipPrice)
			{
				potentialWinners.Add(p);
			}
		}

		if (potentialWinners.Count > 0)
		{
			IsGameOver = true;
			Phase = GamePhase.GameOver;

			// 最多現金のプレイヤーが勝者
			int maxMoney = potentialWinners.Max(p => p.Guilders);
			var winners = potentialWinners.Where(p => p.Guilders == maxMoney).ToList();

			var winnerNames = string.Join(" と ", winners.Select(w => w.PlayerName));
			StatusMessage = $"🎉 {winnerNames}が「伝説の黒いチューリップ」を120gで購入し、勝利しました！";
		}
	}

	/// <summary>
	/// カードに入札マーカーを置く
	/// </summary>
	public bool PlaceBid(TulipCard card)
	{
		if (Phase != GamePhase.BidPhase) return false;
		var player = CurrentPlayer;
		if (player == null) return false;

		int limit = BidRound == 1 ? 2 : 1;
		if (CurrentPlacedBidsCount >= limit)
		{
			StatusMessage = $"この手番ではこれ以上置けません (上限: {limit}枚)";
			return false;
		}

		if (player.BidMarkersAvailable <= 0)
		{
			StatusMessage = "手元に使用可能な入札マーカーがありません";
			return false;
		}

		var buyable = Market.GetBuyableCards();
		if (!buyable.Contains(card))
		{
			StatusMessage = "そのカードには入札できません";
			return false;
		}

		if (card.BidPlayers.Contains(player))
		{
			StatusMessage = "すでに同じカードに入札しています";
			return false;
		}

		card.BidPlayers.Add(player);
		player.UseBidMarker();
		CurrentPlacedBidsCount++;

		StatusMessage = $"{player.PlayerName}が「{card.GetDisplayName()}」に入札しました。";

		if (CurrentPlacedBidsCount >= limit || player.BidMarkersAvailable <= 0)
		{
			EndBidTurn();
		}
		return true;
	}

	/// <summary>
	/// 入札をパス（手番終了）
	/// </summary>
	public void PassBid()
	{
		if (Phase != GamePhase.BidPhase) return;
		StatusMessage = $"{CurrentPlayer.PlayerName}が入札手番を終了しました。";
		EndBidTurn();
	}

	private void EndBidTurn()
	{
		CurrentPlacedBidsCount = 0;
		CurrentPlayerIndex = (CurrentPlayerIndex + 1) % Players.Count;

		if (CurrentPlayerIndex == StartPlayerIndex)
		{
			if (BidRound == 1)
			{
				BidRound = 2;
				StatusMessage = "購入フェイズ（入札2周目）。カードにマーカーを置いてください。";
			}
			else
			{
				StartBuyPhase();
				return;
			}
		}

		// 次のプレイヤーが入札マーカーを持っていない場合は自動パス
		if (Phase == GamePhase.BidPhase && CurrentPlayer.BidMarkersAvailable <= 0)
		{
			StatusMessage = $"{CurrentPlayer.PlayerName}はマーカーがないためパスします。";
			EndBidTurn();
		}
	}

	/// <summary>
	/// マーカーの購入解決フェイズ開始
	/// </summary>
	private void StartBuyPhase()
	{
		Phase = GamePhase.BuyPhase;
		CardsToResolve = new List<TulipCard>();

		// 左から右へ、NewArrivalsの後にMarketRow
		foreach (var c in Market.NewArrivals)
		{
			if (c.BidPlayers.Count > 0) CardsToResolve.Add(c);
		}
		foreach (var c in Market.MarketRow)
		{
			if (c.BidPlayers.Count > 0) CardsToResolve.Add(c);
		}

		ResolveNextCard();
	}

	/// <summary>
	/// 次の入札を解決
	/// </summary>
	public void ResolveNextCard()
	{
		if (CardsToResolve == null || CardsToResolve.Count == 0)
		{
			StartCleanupPhase();
			return;
		}

		var card = CurrentResolvingCard;
		if (card.BidPlayers.Count == 1)
		{
			var player = card.BidPlayers[0];
			CurrentPlayerIndex = player.PlayerIndex; // アクティブプレイヤーを単独入札者に設定
			int price = Market.GetMarketPrice(card);
			StatusMessage = $"{player.PlayerName}が単独入札した「{card.GetDisplayName()}」({price}g) の解決待ち。";
		}
		else if (card.BidPlayers.Count > 1)
		{
			StartAuction(card);
		}
	}

	/// <summary>
	/// 単独入札されたカードの購入を完了する
	/// </summary>
	public bool ResolveSingleBid(bool useFinance)
	{
		if (Phase != GamePhase.BuyPhase || IsAuctionActive) return false;
		var card = CurrentResolvingCard;
		if (card == null || card.BidPlayers.Count != 1) return false;

		var player = card.BidPlayers[0];
		int price = Market.GetMarketPrice(card);

		if (useFinance)
		{
			// ローンで購入
			card.IsFinanced = true;
			card.FinanceDebt = price;
			player.AddCard(card);
			// マーカーはカード上に残り、回収しない
			StatusMessage = $"{player.PlayerName}が「{card.GetDisplayName()}」をローンで購入しました。(借金: {price}g)";
		}
		else
		{
			// 現金で購入
			if (player.Guilders < price)
			{
				StatusMessage = "資金が足りないため、ローンで購入するか手動でローンを選択する必要があります。";
				return false;
			}
			player.Pay(price);
			player.AddCard(card);
			// 現金購入のためマーカーを回収
			player.RecoverBidMarker();
			card.BidPlayers.Clear();
			StatusMessage = $"{player.PlayerName}が「{card.GetDisplayName()}」を {price}g で購入しました。";
		}

		// 購入によりその色の価格が1段階上昇
		Market.RaisePriceLevel(card.Color);

		// 市場から除去
		Market.RemoveCardFromMarket(card);
		CardsToResolve.RemoveAt(0);

		ResolveNextCard();
		return true;
	}

	/// <summary>
	/// 競売を開始
	/// </summary>
	private void StartAuction(TulipCard card)
	{
		IsAuctionActive = true;
		CurrentAuctionCard = card;
		AuctionStarterPrice = Market.GetMarketPrice(card);
		AuctionHighestBid = AuctionStarterPrice;
		AuctionHighestBidder = null;

		// 競り順：スタートプレイヤーから時計回りに近い順
		AuctionActivePlayers = card.BidPlayers
			.OrderBy(p => (p.PlayerIndex - StartPlayerIndex + Players.Count) % Players.Count)
			.ToList();

		AuctionCurrentPlayerIndex = 0;
		if (AuctionActivePlayers.Count > 0)
		{
			CurrentPlayerIndex = AuctionActivePlayers[0].PlayerIndex; // 最初の手番プレイヤーをアクティブに設定
		}
		StatusMessage = $"🔥「{card.GetDisplayName()}」の競売発生！相場価格: {AuctionStarterPrice}g。手番: {AuctionActivePlayers[0].PlayerName}";
	}

	/// <summary>
	/// 競売で入札価格を宣言する
	/// </summary>
	public bool AuctionBid(int newBid)
	{
		if (!IsAuctionActive) return false;
		var player = AuctionActivePlayers[AuctionCurrentPlayerIndex];

		int minBid = (AuctionHighestBidder == null) ? AuctionStarterPrice + 1 : AuctionHighestBid + 1;
		if (newBid < minBid)
		{
			StatusMessage = $"提示額が低すぎます (最小: {minBid}g)";
			return false;
		}

		AuctionHighestBid = newBid;
		AuctionHighestBidder = player;
		StatusMessage = $"{player.PlayerName}が {newBid}g を提示しました。";

		// 次の競売手番プレイヤーへ
		AuctionCurrentPlayerIndex = (AuctionCurrentPlayerIndex + 1) % AuctionActivePlayers.Count;
		CurrentPlayerIndex = AuctionActivePlayers[AuctionCurrentPlayerIndex].PlayerIndex; // アクティブプレイヤーを更新
		return true;
	}

	/// <summary>
	/// 競売をパス（離脱）する
	/// </summary>
	public void AuctionPass()
	{
		if (!IsAuctionActive) return;
		var player = AuctionActivePlayers[AuctionCurrentPlayerIndex];

		StatusMessage = $"{player.PlayerName}が競売を降りました。";
		AuctionActivePlayers.RemoveAt(AuctionCurrentPlayerIndex);

		if (AuctionActivePlayers.Count == 1 && AuctionHighestBidder != null)
		{
			// 落札決定
			AuctionCurrentPlayerIndex = 0; // 安全のためにインデックスを更新
			var winner = AuctionActivePlayers[0];
			CurrentPlayerIndex = winner.PlayerIndex; // アクティブプレイヤーを落札者に設定し、支払選択を待つ
			StatusMessage = $"落札決定！{winner.PlayerName}が {AuctionHighestBid}g で落札しました。支払方法を選択してください。";
			// UIで落札者が購入処理（CompleteAuction）を行うのを待つ
		}
		else if (AuctionActivePlayers.Count == 0 || (AuctionActivePlayers.Count == 1 && AuctionHighestBidder == null))
		{
			// 誰も価格を上げなかった場合：一番遠いプレイヤーが相場価格で強制購入
			var forcedPlayer = CurrentAuctionCard.BidPlayers
				.OrderByDescending(p => (p.PlayerIndex - StartPlayerIndex + Players.Count) % Players.Count)
				.First();

			StatusMessage = $"誰も入札を上げなかったため、最も遠い {forcedPlayer.PlayerName} が相場価格 {AuctionStarterPrice}g で強制購入します。";
			CompleteAuction(forcedPlayer, AuctionStarterPrice, true, true);
		}
		else
		{
			if (AuctionCurrentPlayerIndex >= AuctionActivePlayers.Count)
			{
				AuctionCurrentPlayerIndex = 0;
			}
			CurrentPlayerIndex = AuctionActivePlayers[AuctionCurrentPlayerIndex].PlayerIndex; // アクティブプレイヤーを更新
		}
	}

	/// <summary>
	/// 競売を完了し購入処理を行う
	/// </summary>
	public void CompleteAuction(Player winner, int finalBid, bool forced = false, bool useFinance = false)
	{
		var card = CurrentAuctionCard;
		int basePrice = AuctionStarterPrice;

		// 競り負けたプレイヤー全員に特別報酬を分配 (落札額 - 相場価格) / 競合者数
		var competitors = card.BidPlayers.Where(p => p != winner).ToList();
		int diff = finalBid - basePrice;
		if (diff > 0 && competitors.Count > 0)
		{
			int reward = diff / competitors.Count; // 端数切捨て
			if (reward > 0)
			{
				foreach (var comp in competitors)
				{
					comp.Receive(reward);
				}
				StatusMessage = $"{winner.PlayerName}が落札。競合者に特別報酬 {reward}g を分配しました。";
			}
		}

		// 勝者の購入処理
		if (useFinance || (forced && winner.Guilders < finalBid))
		{
			// ローンで購入
			card.IsFinanced = true;
			card.FinanceDebt = finalBid;
			winner.AddCard(card);
			// マーカーは手元に戻さない（カード上に残り、回収しない）
		}
		else
		{
			// 現金で購入
			winner.Pay(finalBid);
			winner.AddCard(card);
			winner.RecoverBidMarker(); // マーカー回収
		}

		// 競り負けた参加者のマーカーを回収
		foreach (var comp in competitors)
		{
			comp.RecoverBidMarker();
		}

		// その色の価格が1段階上昇
		Market.RaisePriceLevel(card.Color);

		// 市場からカード除去
		Market.RemoveCardFromMarket(card);
		card.BidPlayers.Clear();

		IsAuctionActive = false;
		CurrentAuctionCard = null;

		CardsToResolve.Remove(card);

		ResolveNextCard();
	}

	/// <summary>
	/// 抵当に入っているカードの借金を返済（買い戻し）する
	/// </summary>
	public bool RepayFinance(TulipCard card)
	{
		var player = Players.FirstOrDefault(p => p.Hand.Contains(card));
		if (player == null || !card.IsFinanced) return false;

		int cost = card.FinanceDebt;
		if (player.Guilders < cost)
		{
			StatusMessage = $"ギルダーが足りません (必要: {cost}g, 所持: {player.Guilders}g)";
			return false;
		}

		player.Pay(cost);
		card.IsFinanced = false;
		card.FinanceDebt = 0;
		player.RecoverBidMarker(); // 手元に戻る

		StatusMessage = $"{player.PlayerName}が借金 {cost}g を返済し、「{card.GetDisplayName()}」を買い戻しました。";
		return true;
	}

	/// <summary>
	/// 整理フェイズを開始
	/// </summary>
	private void StartCleanupPhase()
	{
		Phase = GamePhase.CleanupPhase;
		StatusMessage = "整理フェイズを行います。価格の調整とカードの廃棄を行っています。";
	}

	/// <summary>
	/// 整理フェイズを実行する
	/// </summary>
	public void RunCleanupPhase()
	{
		// 1. 需要と供給の反映（価格調整）
		Market.AdjustPricesBasedOnSupply();

		// 2. 廃棄（NewArrivalsとMarketRowの残りをすべて捨て札へ）
		Market.NewArrivals.Clear();
		Market.MarketRow.Clear();

		// 各種ラウンドフラグのリセット
		foreach (var p in Players)
		{
			p.HasSoldToCollectorThisRound = false;
			p.ResetBidMarkers(); // ローンに拘束されていないマーカーを回収
		}

		// 貴族の使用フラグをリセット
		var noble = GetActiveCollector(20);
		if (noble != null)
		{
			noble.IsUsedThisRound = false;
		}

		Round++;
		Phase = GamePhase.PrepPhase;
		RunPrepPhase();
	}

	/// <summary>
	/// 最終ランキングを取得（ギルダー - 借金 で計算）
	/// </summary>
	public List<(Player player, int score)> GetFinalRanking()
	{
		return Players
			.Select(p => (player: p, score: p.CalculateFinalScore()))
			.OrderByDescending(x => x.score)
			.ToList();
	}
}
