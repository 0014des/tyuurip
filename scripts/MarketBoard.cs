using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 市場ボード - チューリップの価格トラック管理
/// </summary>
public partial class MarketBoard : RefCounted
{
	/// <summary>
	/// 各色の現在のレベル（1～7）
	/// </summary>
	public Dictionary<TulipColor, int> PriceLevels { get; set; }

	/// <summary>
	/// 前ターンの各色のレベル（1〜7、履歴表示用）
	/// </summary>
	public Dictionary<TulipColor, int> PreviousPriceLevels { get; set; }

	/// <summary>
	/// 正確な価格テーブル [Level 1-7, Rank A/B/C] → ギルダー（ルールブック7P相場表より）
	/// </summary>
	private static readonly int[,] PriceTable = new int[,]
	{
		// Rank A, Rank B, Rank C
		{ 9,   3,   1  },   // Level I
		{ 12,  5,   3  },   // Level II
		{ 15,  7,   5  },   // Level III
		{ 20,  10,  7  },   // Level IV
		{ 26,  13,  9  },   // Level V
		{ 33,  16,  11 },   // Level VI
		{ 40,  20,  13 },   // Level VII
	};

	/// <summary>
	/// 市場に並んでいるカード（3つの行）
	/// </summary>
	public List<TulipCard> NextShipment { get; set; }
	public List<TulipCard> NewArrivals { get; set; }
	public List<TulipCard> MarketRow { get; set; }

	/// <summary>
	/// 収集家カードの3つの山札
	/// </summary>
	public List<CollectorCard> CollectorPile10 { get; set; }
	public List<CollectorCard> CollectorPile15 { get; set; }
	public List<CollectorCard> CollectorPile20 { get; set; }

	/// <summary>
	/// チューリップデッキ（山札）
	/// </summary>
	public List<TulipCard> TulipDeck { get; set; }

	/// <summary>
	/// ブラックチューリップカード
	/// </summary>
	public TulipCard BlackTulipCard { get; set; }

	/// <summary>
	/// ブラックチューリップの購入価格
	/// </summary>
	public const int BlackTulipPrice = 120;

	public MarketBoard()
	{
		PriceLevels = new Dictionary<TulipColor, int>
		{
			{ TulipColor.Yellow, 2 },
			{ TulipColor.Red, 3 },
			{ TulipColor.White, 4 }
		};
		PreviousPriceLevels = new Dictionary<TulipColor, int>
		{
			{ TulipColor.Yellow, 2 },
			{ TulipColor.Red, 3 },
			{ TulipColor.White, 4 }
		};
		NextShipment = new List<TulipCard>();
		NewArrivals = new List<TulipCard>();
		MarketRow = new List<TulipCard>();
		TulipDeck = new List<TulipCard>();

		BlackTulipCard = new TulipCard
		{
			IsBlackTulip = true,
			Color = TulipColor.Yellow,
			Rank = TulipRank.A,
			VarietyNumber = 0
		};
	}

	/// <summary>
	/// 現在の価格レベルを前ターンの価格として記録する
	/// </summary>
	public void RecordPreviousPriceLevels()
	{
		foreach (var kvp in PriceLevels)
		{
			PreviousPriceLevels[kvp.Key] = kvp.Value;
		}
	}

	/// <summary>
	/// 初期セットアップ：ランダムにレベルをII,III,IVに配置、デッキ生成、収集家セットアップ
	/// </summary>
	public void Setup(int playerCount)
	{
		// 3色にランダムにLevel II, III, IVを割り当て
		var levels = new List<int> { 2, 3, 4 };
		var colors = new List<TulipColor> { TulipColor.Yellow, TulipColor.Red, TulipColor.White };
		var rng = new Random();

		// レベルをシャッフル
		for (int i = levels.Count - 1; i > 0; i--)
		{
			int j = rng.Next(i + 1);
			(levels[i], levels[j]) = (levels[j], levels[i]);
		}

		for (int i = 0; i < 3; i++)
		{
			PriceLevels[colors[i]] = levels[i];
			PreviousPriceLevels[colors[i]] = levels[i];
		}

		// チューリップデッキを生成・シャッフル
		TulipDeck = TulipCard.CreateDeck();
		TulipCard.ShuffleDeck(TulipDeck);

		// 各行にカードを配置（プレイヤー数 + 2枚）
		int cardsPerRow = playerCount + 2;

		// MarketRow (Just Sold / 販売中) - 初期準備では空のはずですが、下位互換性および初期配置ルールに準拠
		for (int i = 0; i < cardsPerRow && TulipDeck.Count > 0; i++)
		{
			MarketRow.Add(TulipDeck[0]);
			TulipDeck.RemoveAt(0);
		}

		// NewArrivals (新着)
		for (int i = 0; i < cardsPerRow && TulipDeck.Count > 0; i++)
		{
			NewArrivals.Add(TulipDeck[0]);
			TulipDeck.RemoveAt(0);
		}

		// NextShipment (次の入荷)
		for (int i = 0; i < cardsPerRow && TulipDeck.Count > 0; i++)
		{
			NextShipment.Add(TulipDeck[0]);
			TulipDeck.RemoveAt(0);
		}

		// 収集家カードを生成し山札をセットアップ
		var piles = CollectorCard.CreatePiles();
		CollectorPile10 = piles.pile10;
		CollectorPile15 = piles.pile15;
		CollectorPile20 = piles.pile20;
	}

	/// <summary>
	/// 指定したカードの現在の市場価格を取得
	/// </summary>
	public int GetMarketPrice(TulipCard card)
	{
		if (card.IsBlackTulip) return BlackTulipPrice;

		int level = PriceLevels[card.Color];
		int rankIndex = (int)card.Rank;

		// レベルは1始まりなのでインデックスは-1
		int levelIndex = Mathf.Clamp(level - 1, 0, 6);
		return PriceTable[levelIndex, rankIndex];
	}

	/// <summary>
	/// 指定したレベル＆ランクの価格を取得
	/// </summary>
	public static int GetPriceAt(int level, TulipRank rank)
	{
		int levelIndex = Mathf.Clamp(level - 1, 0, 6);
		int rankIndex = (int)rank;
		return PriceTable[levelIndex, rankIndex];
	}

	/// <summary>
	/// 飛び越しルールに基づいて価格マーカーを1段階移動させる
	/// </summary>
	public void MovePriceMarkerOneStep(TulipColor color, bool raise)
	{
		int current = PriceLevels[color];
		int dir = raise ? 1 : -1;
		int target = current + dir;

		if (target < 1 || target > 7)
		{
			// 範囲外なら移動不可
			return;
		}

		// 移動先が他色の価格マーカーで占有されている間、同方向に探し続ける
		while (PriceLevels.Any(kvp => kvp.Key != color && kvp.Value == target))
		{
			target += dir;
			if (target < 1 || target > 7)
			{
				// 飛び越えた先が範囲外に達したら移動不可
				return;
			}
		}

		PriceLevels[color] = target;
	}

	/// <summary>
	/// 価格レベルを上げる（飛び越しルール準拠）
	/// </summary>
	public void RaisePriceLevel(TulipColor color, int amount = 1)
	{
		for (int i = 0; i < amount; i++)
		{
			MovePriceMarkerOneStep(color, true);
		}
	}

	/// <summary>
	/// 価格レベルを下げる（飛び越しルール準拠）
	/// </summary>
	public void LowerPriceLevel(TulipColor color, int amount = 1)
	{
		for (int i = 0; i < amount; i++)
		{
			MovePriceMarkerOneStep(color, false);
		}
	}

	/// <summary>
	/// クリーンアップフェーズ：供給/需要で価格調整
	/// 【入荷予定】【入荷分】【売り場】に残ったカードをカウント
	/// 最も多い色は価格下降、最も少ない色は価格上昇（同時移動はソート順に解決）
	/// </summary>
	public void AdjustPricesBasedOnSupply()
	{
		// 市場に残っているカード（新着、売り場）の色を数える（入荷予定は含めない）
		var allMarketCards = new List<TulipCard>();
		allMarketCards.AddRange(MarketRow);
		allMarketCards.AddRange(NewArrivals);

		var colorCounts = new Dictionary<TulipColor, int>
		{
			{ TulipColor.Yellow, 0 },
			{ TulipColor.Red, 0 },
			{ TulipColor.White, 0 }
		};

		foreach (var card in allMarketCards)
		{
			if (!card.IsBlackTulip)
			{
				colorCounts[card.Color]++;
			}
		}

		// カウント値を昇順ソート
		var sortedColors = colorCounts.OrderBy(kvp => kvp.Value).ToList();
		
		int c0 = sortedColors[0].Value; // 最小
		int c1 = sortedColors[1].Value; // 中間
		int c2 = sortedColors[2].Value; // 最大

		var upColors = new List<TulipColor>();
		var downColors = new List<TulipColor>();

		if (c0 == c1 && c1 == c2)
		{
			// 全員同じ枚数の場合：全員下落 (-1)
			downColors.Add(sortedColors[0].Key);
			downColors.Add(sortedColors[1].Key);
			downColors.Add(sortedColors[2].Key);
		}
		else if (c0 == c1 && c1 < c2)
		{
			// 下2色が同数の場合：同数の2色は上昇 (+1)、多い1色は下落 (-1)
			upColors.Add(sortedColors[0].Key);
			upColors.Add(sortedColors[1].Key);
			downColors.Add(sortedColors[2].Key);
		}
		else if (c0 < c1 && c1 == c2)
		{
			// 上2色が同数の場合：同数の2色は下落 (-1)、少ない1色は上昇 (+1)
			upColors.Add(sortedColors[0].Key);
			downColors.Add(sortedColors[1].Key);
			downColors.Add(sortedColors[2].Key);
		}
		else
		{
			// すべて枚数が異なる場合：最小は上昇 (+1)、中間は変化なし、最大は下落 (-1)
			upColors.Add(sortedColors[0].Key);
			downColors.Add(sortedColors[2].Key);
		}

		// 上げ下げの順序：1番少ない方（上昇対象）から先に上げ、最後に多い方（下落対象）を下げる
		// 上げる色を現在のレベルの降順（高い順）にソートして適用
		upColors = upColors.OrderByDescending(c => PriceLevels[c]).ToList();
		foreach (var color in upColors)
		{
			RaisePriceLevel(color);
		}

		// 下げる色を現在のレベルの昇順（低い順）にソートして適用
		downColors = downColors.OrderBy(c => PriceLevels[c]).ToList();
		foreach (var color in downColors)
		{
			LowerPriceLevel(color);
		}
	}

	/// <summary>
	/// クリーンアップフェーズ：ボードのカードを更新
	/// MarketRowを破棄、NewArrivals→MarketRow、NextShipment→NewArrivals、デッキ→NextShipment
	/// </summary>
	public void RefreshBoard(int playerCount)
	{
		int cardsPerRow = playerCount + 2;

		// MarketRowを破棄
		MarketRow.Clear();

		// NewArrivals → MarketRow
		MarketRow.AddRange(NewArrivals);
		NewArrivals.Clear();

		// NextShipment → NewArrivals
		NewArrivals.AddRange(NextShipment);
		NextShipment.Clear();

		// デッキから NextShipment を補充
		for (int i = 0; i < cardsPerRow && TulipDeck.Count > 0; i++)
		{
			NextShipment.Add(TulipDeck[0]);
			TulipDeck.RemoveAt(0);
		}
	}

	/// <summary>
	/// 購入可能な全カードを取得（MarketRow + NewArrivals）
	/// </summary>
	public List<TulipCard> GetBuyableCards()
	{
		var cards = new List<TulipCard>();
		cards.AddRange(MarketRow);
		cards.AddRange(NewArrivals);
		return cards;
	}

	/// <summary>
	/// カードを市場から除去（購入された場合）
	/// </summary>
	public bool RemoveCardFromMarket(TulipCard card)
	{
		if (MarketRow.Remove(card)) return true;
		if (NewArrivals.Remove(card)) return true;
		return false;
	}
}
