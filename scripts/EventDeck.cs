using Godot;
using System;
using System.Collections.Generic;

/// <summary>
/// イベントカードの種類
/// </summary>
public enum EventType
{
	Rise,       // 指定色の価格が上がる
	Surge,      // 最安色が大幅上昇
	Crash,      // 最高色が暴落
	Stable,     // 変動なし
	BubbleBust  // バブルバースト（ゲーム終了）
}

/// <summary>
/// イベントカードデータ
/// </summary>
public partial class EventCard : RefCounted
{
	public EventType Type { get; set; }
	public TulipColor TargetColor { get; set; }
	public int PriceChange { get; set; }
	public string Description { get; set; }

	public EventCard()
	{
		Type = EventType.Stable;
		TargetColor = TulipColor.Yellow;
		PriceChange = 0;
		Description = "";
	}
}

/// <summary>
/// イベントデッキ管理
/// </summary>
public partial class EventDeck : RefCounted
{
	public List<EventCard> Deck { get; set; }
	public EventCard CurrentEvent { get; set; }

	public EventDeck()
	{
		Deck = new List<EventCard>();
		CurrentEvent = null;
	}

	/// <summary>
	/// イベントデッキをセットアップ
	/// バブル崩壊を除く10枚から1枚ランダム除外
	/// 残り9枚をシャッフルし、底の2枚を抜き出してバブル崩壊カードと合わせてシャッフルし、底に戻す
	/// </summary>
	public void Setup(int deckSize = 10)
	{
		Deck.Clear();
		var rng = new Random();

		// バブル崩壊を除く10枚を作成
		// Rise系 (各色2枚 = 6枚)
		foreach (TulipColor color in Enum.GetValues(typeof(TulipColor)))
		{
			for (int i = 0; i < 2; i++)
			{
				string colorName = color switch
				{
					TulipColor.Yellow => "黄",
					TulipColor.Red => "赤",
					TulipColor.White => "白",
					_ => "?"
				};
				Deck.Add(new EventCard
				{
					Type = EventType.Rise,
					TargetColor = color,
					PriceChange = 1,
					Description = $"{colorName}チューリップの価格が上昇！"
				});
			}
		}

		// Surge (高騰: 1枚)
		Deck.Add(new EventCard
		{
			Type = EventType.Surge,
			PriceChange = 2,
			Description = "最安のチューリップが急騰！"
		});

		// Crash (暴落: 3枚)
		for (int i = 0; i < 3; i++)
		{
			Deck.Add(new EventCard
			{
				Type = EventType.Crash,
				PriceChange = -2,
				Description = "最高値のチューリップが暴落！"
			});
		}

		// 10枚から (deckSize - 1) 枚になるようにランダムに選ぶ
		int targetCount = deckSize - 1;
		if (targetCount < 2) targetCount = 2;
		if (targetCount > 9) targetCount = 9;

		while (Deck.Count > targetCount)
		{
			int removeIndex = rng.Next(Deck.Count);
			Deck.RemoveAt(removeIndex);
		}

		// シャッフル
		ShuffleDeck();

		// 山札の底 K 枚（min(2, Deck.Count)）を抜き出す
		var bottomCards = new List<EventCard>();
		int kCount = Math.Min(2, Deck.Count);
		for (int i = 0; i < kCount; i++)
		{
			bottomCards.Add(Deck[0]);
		}
		for (int i = 0; i < kCount; i++)
		{
			Deck.RemoveAt(0);
		}

		// バブル崩壊カードを追加
		var bubbleBust = new EventCard
		{
			Type = EventType.BubbleBust,
			PriceChange = 0,
			Description = "バブルバースト！市場が崩壊しました！"
		};
		bottomCards.Add(bubbleBust);

		// 底のカードをシャッフル
		int n = bottomCards.Count;
		while (n > 1)
		{
			n--;
			int k = rng.Next(n + 1);
			(bottomCards[k], bottomCards[n]) = (bottomCards[n], bottomCards[k]);
		}

		// 山札の底（インデックス0の位置）に戻す
		for (int i = 0; i < bottomCards.Count; i++)
		{
			Deck.Insert(i, bottomCards[i]);
		}
	}

	/// <summary>
	/// デッキをシャッフル
	/// </summary>
	private void ShuffleDeck()
	{
		var rng = new Random();
		int n = Deck.Count;
		while (n > 1)
		{
			n--;
			int k = rng.Next(n + 1);
			(Deck[k], Deck[n]) = (Deck[n], Deck[k]);
		}
	}

	/// <summary>
	/// イベントカードを引く
	/// </summary>
	public EventCard DrawEvent()
	{
		if (Deck.Count == 0) return null;

		// デッキの末尾から引く
		var card = Deck[Deck.Count - 1];
		Deck.RemoveAt(Deck.Count - 1);
		CurrentEvent = card;
		return card;
	}

	/// <summary>
	/// イベントを市場に適用
	/// </summary>
	public bool ApplyEvent(EventCard eventCard, MarketBoard market)
	{
		if (eventCard == null) return false;

		switch (eventCard.Type)
		{
			case EventType.Rise:
				market.RaisePriceLevel(eventCard.TargetColor, 1);
				break;

			case EventType.Surge:
				// 最安色を見つけて2レベル上げる
				TulipColor cheapest = FindCheapestColor(market);
				market.RaisePriceLevel(cheapest, 2);
				break;

			case EventType.Crash:
				// 最高色を見つけて2レベル下げる
				TulipColor expensive = FindMostExpensiveColor(market);
				market.LowerPriceLevel(expensive, 2);
				break;

			case EventType.Stable:
				// 何もしない
				break;

			case EventType.BubbleBust:
				// ゲーム終了（GameManagerで処理）
				return true;
		}
		return false;
	}

	/// <summary>
	/// 最安色を取得
	/// </summary>
	private TulipColor FindCheapestColor(MarketBoard market)
	{
		TulipColor cheapest = TulipColor.Yellow;
		int minLevel = int.MaxValue;
		foreach (var kvp in market.PriceLevels)
		{
			if (kvp.Value < minLevel)
			{
				minLevel = kvp.Value;
				cheapest = kvp.Key;
			}
		}
		return cheapest;
	}

	/// <summary>
	/// 最高色を取得
	/// </summary>
	private TulipColor FindMostExpensiveColor(MarketBoard market)
	{
		TulipColor expensive = TulipColor.Yellow;
		int maxLevel = int.MinValue;
		foreach (var kvp in market.PriceLevels)
		{
			if (kvp.Value > maxLevel)
			{
				maxLevel = kvp.Value;
				expensive = kvp.Key;
			}
		}
		return expensive;
	}

	/// <summary>
	/// 残りカード枚数
	/// </summary>
	public int RemainingCards => Deck.Count;
}
