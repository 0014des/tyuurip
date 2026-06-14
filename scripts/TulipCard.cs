using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// チューリップの色
/// </summary>
public enum TulipColor
{
	Yellow,
	Red,
	White
}

/// <summary>
/// チューリップのランク（A=最高、C=最低）
/// </summary>
public enum TulipRank
{
	A,
	B,
	C
}

/// <summary>
/// チューリップカードのデータクラス
/// </summary>
public partial class TulipCard : RefCounted
{
	public TulipColor Color { get; set; }
	public TulipRank Rank { get; set; }
	public int VarietyNumber { get; set; }
	public bool IsBlackTulip { get; set; }
	public bool IsFinanced { get; set; }
	public int FinanceDebt { get; set; }
	public List<Player> BidPlayers { get; set; }

	public TulipCard()
	{
		Color = TulipColor.Yellow;
		Rank = TulipRank.C;
		VarietyNumber = 1;
		IsBlackTulip = false;
		IsFinanced = false;
		FinanceDebt = 0;
		BidPlayers = new List<Player>();
	}

	/// <summary>
	/// カードの表示名を取得
	/// </summary>
	public string GetDisplayName()
	{
		if (IsBlackTulip)
		{
			return "ブラックチューリップ";
		}
		string colorName = Color switch
		{
			TulipColor.Yellow => "黄",
			TulipColor.Red => "赤",
			TulipColor.White => "白",
			_ => "?"
		};
		return $"{colorName}{Rank}-{VarietyNumber}";
	}

	/// <summary>
	/// カードの色をGodot Color型で取得
	/// </summary>
	public Godot.Color GetGodotColor()
	{
		if (IsBlackTulip)
		{
			return new Godot.Color(0.1f, 0.1f, 0.1f);
		}
		return Color switch
		{
			TulipColor.Yellow => new Godot.Color(1.0f, 0.85f, 0.0f),
			TulipColor.Red => new Godot.Color(0.9f, 0.15f, 0.15f),
			TulipColor.White => new Godot.Color(0.95f, 0.95f, 0.95f),
			_ => new Godot.Color(0.5f, 0.5f, 0.5f)
		};
	}

	/// <summary>
	/// 標準のチューリップデッキを生成
	/// 各色×各ランクの品種枚数 = 合計51枚
	/// </summary>
	public static List<TulipCard> CreateDeck()
	{
		var deck = new List<TulipCard>();

		// 各色17枚 × 3色 = 51枚
		foreach (TulipColor color in Enum.GetValues(typeof(TulipColor)))
		{
			// 等級A: 1品種 (品種番号1) が2枚
			for (int i = 0; i < 2; i++)
			{
				deck.Add(new TulipCard
				{
					Color = color,
					Rank = TulipRank.A,
					VarietyNumber = 1
				});
			}
			// 等級B: 2品種 (品種番号1, 2) が各3枚 = 6枚
			for (int varNum = 1; varNum <= 2; varNum++)
			{
				for (int i = 0; i < 3; i++)
				{
					deck.Add(new TulipCard
					{
						Color = color,
						Rank = TulipRank.B,
						VarietyNumber = varNum
					});
				}
			}
			// 等級C: 3品種 (品種番号1, 2, 3) が各3枚 = 9枚
			for (int varNum = 1; varNum <= 3; varNum++)
			{
				for (int i = 0; i < 3; i++)
				{
					deck.Add(new TulipCard
					{
						Color = color,
						Rank = TulipRank.C,
						VarietyNumber = varNum
					});
				}
			}
		}

		return deck;
	}

	/// <summary>
	/// リストをシャッフルする
	/// </summary>
	public static void ShuffleDeck(List<TulipCard> deck)
	{
		var rng = new Random();
		int n = deck.Count;
		while (n > 1)
		{
			n--;
			int k = rng.Next(n + 1);
			(deck[k], deck[n]) = (deck[n], deck[k]);
		}
	}
}
