using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// AIプレイヤーの行動ロジック（公式ルール準拠）
/// </summary>
public static class AIPlayer
{
	/// <summary>
	/// AIの思考と行動を実行する
	/// </summary>
	public static void ExecuteTurn(GameManager gm)
	{
		var player = gm.CurrentPlayer;
		if (player == null || player.IsHuman) return;

		switch (gm.Phase)
		{
			case GamePhase.SellPhase:
				ExecuteSellPhase(gm, player);
				break;

			case GamePhase.BidPhase:
				ExecuteBidPhase(gm, player);
				break;

			case GamePhase.BuyPhase:
				ExecuteBuyPhase(gm, player);
				break;
		}
	}

	/// <summary>
	/// 売却フェイズでのAIの行動
	/// </summary>
	private static void ExecuteSellPhase(GameManager gm, Player player)
	{
		// 0. ローン返済のチェック
		foreach (var card in player.Hand.ToList())
		{
			if (card.IsFinanced && player.Guilders >= card.FinanceDebt)
			{
				gm.RepayFinance(card);
			}
		}

		// 1. 収集家への売却をチェック
		bool soldToCollector = TrySellToCollectors(gm, player);

		// 2. 単品で高騰している色の売却をチェック（市場へ売却）
		if (!soldToCollector)
		{
			var toSell = new List<TulipCard>();
			foreach (var card in player.Hand.ToList())
			{
				if (card.IsBlackTulip) continue; // 黒いチューリップは売却しない

				int level = gm.Market.PriceLevels[card.Color];
				int currentPrice = gm.Market.GetMarketPrice(card);
				int netGain = currentPrice - (card.IsFinanced ? card.FinanceDebt : 0);

				bool shouldSell = false;
				if (level >= 5) shouldSell = true; // 価格レベル5以上なら売り時
				if (card.IsFinanced && netGain > 0 && level >= 3) shouldSell = true; // ローン中で利益が出るなら早めに
				if (level >= 7) shouldSell = true; // 最大価格なら必ず売却

				if (shouldSell)
				{
					gm.SellCardToMarket(card);
				}
			}
		}

		// 手番を終了（パス）
		gm.PassSell();
	}

	/// <summary>
	/// 手札から収集家の条件に合う組み合わせを探して売却を試みる
	/// </summary>
	private static bool TrySellToCollectors(GameManager gm, Player player)
	{
		if (player.HasSoldToCollectorThisRound) return false;

		// 収集家をボーナス額の高い順（20, 15, 10）にチェック
		int[] bonuses = { 20, 15, 10 };
		foreach (int bonus in bonuses)
		{
			var collector = gm.GetActiveCollector(bonus);
			if (collector == null || collector.IsUsedThisRound) continue;

			// 手札の売却可能（ローン中でない・黒くない）カードリストを取得
			var sellableCards = player.Hand.Where(c => !c.IsFinanced && !c.IsBlackTulip).ToList();
			if (sellableCards.Count < 3) continue;

			// 3枚の組み合わせを全探索して条件を満たすものを探す
			var combination = FindMatchingCombination(sellableCards, collector);
			if (combination != null)
			{
				gm.SellToCollector(combination, bonus);
				return true;
			}
		}

		return false;
	}

	/// <summary>
	/// 条件を満たす3枚の組み合わせを全探索する
	/// </summary>
	private static List<TulipCard> FindMatchingCombination(List<TulipCard> cards, CollectorCard collector)
	{
		int n = cards.Count;
		for (int i = 0; i < n; i++)
		{
			for (int j = i + 1; j < n; j++)
			{
				for (int k = j + 1; k < n; k++)
				{
					var combo = new List<TulipCard> { cards[i], cards[j], cards[k] };
					if (collector.IsConditionMet(combo))
					{
						return combo;
					}
				}
			}
		}
		return null;
	}

	/// <summary>
	/// 入札フェイズでのAIの行動
	/// </summary>
	private static void ExecuteBidPhase(GameManager gm, Player player)
	{
		int limit = gm.BidRound == 1 ? 2 : 1;
		
		while (gm.CurrentPlayer == player && gm.CurrentPlacedBidsCount < limit && player.BidMarkersAvailable > 0)
		{
			var buyable = gm.Market.GetBuyableCards();
			var bestCard = FindBestCardToBid(gm, player, buyable);

			if (bestCard != null)
			{
				bool ok = gm.PlaceBid(bestCard);
				if (!ok) break; // エラーが出た場合はループを抜ける
			}
			else
			{
				break; // 置くべきカードがない
			}
		}

		if (gm.CurrentPlayer == player)
		{
			gm.PassBid();
		}
	}

	/// <summary>
	/// AIにとって最も入札魅力度の高いカードを選択する
	/// </summary>
	private static TulipCard FindBestCardToBid(GameManager gm, Player player, List<TulipCard> cards)
	{
		TulipCard best = null;
		float bestScore = float.MinValue;

		foreach (var card in cards)
		{
			// すでに入札しているカードは除外
			if (card.BidPlayers.Contains(player)) continue;

			float score = 0f;

			if (card.IsBlackTulip)
			{
				// 黒いチューリップは即勝利に繋がるため、所持金が多ければ高評価
				score = player.Guilders >= 80 ? 100f : 20f;
			}
			else
			{
				int level = gm.Market.PriceLevels[card.Color];
				int price = gm.Market.GetMarketPrice(card);
				int rankVal = card.Rank == TulipRank.A ? 3 : card.Rank == TulipRank.B ? 2 : 1;

				// 伸びしろ (7 - level) と ランクの価値
				float stretch = 7f - level;
				score = rankVal * stretch * 4.0f / (price + 2.0f);

				// 手札に同じ色のカードがすでにあれば収集家セットコレクションのために評価を上げる
				int sameColorCount = player.Hand.Count(c => !c.IsBlackTulip && c.Color == card.Color);
				if (sameColorCount > 0) score += 2.0f;

				// すでに入札している他プレイヤーがいるカードは、競りになるので少し評価を下げる
				if (card.BidPlayers.Count > 0) score *= 0.8f;
			}

			if (score > bestScore)
			{
				bestScore = score;
				best = card;
			}
		}

		return best;
	}

	/// <summary>
	/// 購入解決フェイズ（および競売中）でのAIの行動
	/// </summary>
	private static void ExecuteBuyPhase(GameManager gm, Player player)
	{
		if (!gm.IsAuctionActive)
		{
			// 単独入札の解決
			var card = gm.CurrentResolvingCard;
			if (card != null && card.BidPlayers.Count == 1 && card.BidPlayers[0] == player)
			{
				int price = gm.Market.GetMarketPrice(card);
				// 現金があれば現金で購入、なければローン
				bool useFinance = player.Guilders < price;
				gm.ResolveSingleBid(useFinance);
			}
		}
		else
		{
			// 競売アクティブ中
			var activeWinner = gm.AuctionHighestBidder;
			var currentAuctionPlayer = gm.AuctionActivePlayers[gm.AuctionCurrentPlayerIndex];

			if (currentAuctionPlayer == player)
			{
				// AIの競り手番
				var card = gm.CurrentAuctionCard;
				int starterPrice = gm.AuctionStarterPrice;
				int currentBid = gm.AuctionHighestBid;

				// AIの許容限界額を計算
				int limitPrice = CalculateAuctionLimit(gm, player, card);

				int minBid = (gm.AuctionHighestBidder == null) ? starterPrice + 1 : currentBid + 1;

				if (minBid <= limitPrice)
				{
					// 限界額以下なら最小の上げ幅で入札
					gm.AuctionBid(minBid);
				}
				else
				{
					// 限界額を超えていたらパス
					gm.AuctionPass();
				}
			}
			else if (gm.AuctionActivePlayers.Count == 1 && gm.AuctionHighestBidder == player)
			{
				// AIが落札決定。支払方法の選択
				int finalBid = gm.AuctionHighestBid;
				bool useFinance = player.Guilders < finalBid;
				gm.CompleteAuction(player, finalBid, false, useFinance);
			}
		}
	}

	/// <summary>
	/// 競売におけるAIのカード許容限界額を計算する
	/// </summary>
	private static int CalculateAuctionLimit(GameManager gm, Player player, TulipCard card)
	{
		if (card.IsBlackTulip)
		{
			// 黒いチューリップは120g固定。競ることは基本ないが念のため
			return MarketBoard.BlackTulipPrice;
		}

		int level = gm.Market.PriceLevels[card.Color];
		int basePrice = gm.Market.GetMarketPrice(card);
		int rankVal = card.Rank == TulipRank.A ? 3 : card.Rank == TulipRank.B ? 2 : 1;

		// 伸びしろに応じた上乗せ許容額
		int stretch = 7 - level;
		int bonusAllowance = rankVal * stretch * 2; // 例: 等級Aでレベル3(伸びしろ4)なら 3*4*2 = 24gの上乗せ許容

		int limit = basePrice + bonusAllowance;

		// 現金があまりにも少ない場合は無茶な競りは避ける（最大でも現金 + 想定借入限度）
		int maxPossible = player.Guilders + 40;
		return Math.Min(limit, maxPossible);
	}
}
