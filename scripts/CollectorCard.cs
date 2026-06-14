using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// 収集家カードクラス
/// </summary>
public partial class CollectorCard : RefCounted
{
	public string Name { get; set; }
	public int Bonus { get; set; }
	public string DisplayCondition { get; set; }
	
	// 同一ラウンドでの複数回売却を防ぐためのフラグ（特に貴族など）
	public bool IsUsedThisRound { get; set; }

	// 要望判定用のデリゲート
	private Func<List<TulipCard>, bool> _conditionChecker;

	public CollectorCard(string name, int bonus, string conditionText, Func<List<TulipCard>, bool> checker)
	{
		Name = name;
		Bonus = bonus;
		DisplayCondition = conditionText;
		_conditionChecker = checker;
		IsUsedThisRound = false;
	}

	/// <summary>
	/// 提示されたチューリップのセットが収集家の条件を満たしているかチェックする
	/// </summary>
	public bool IsConditionMet(List<TulipCard> cards)
	{
		if (cards == null || cards.Count != 3) return false;
		// ブラックチューリップは収集家には売却できない
		if (cards.Any(c => c.IsBlackTulip)) return false;
		// 抵当に入っているチューリップは直接売却できない（事前に返済が必要）
		if (cards.Any(c => c.IsFinanced)) return false;

		return _conditionChecker(cards);
	}

	/// <summary>
	/// 手札の中から、この収集家の条件を満たす組み合わせ（3枚のカードリスト）の全リストを取得する
	/// </summary>
	public List<List<TulipCard>> FindAllMatchingSets(List<TulipCard> hand)
	{
		var result = new List<List<TulipCard>>();
		if (hand == null || hand.Count < 3) return result;

		// 抵当に入っておらず、ブラックチューリップでもないカードだけを対象にする
		var candidates = hand.Where(c => !c.IsFinanced && !c.IsBlackTulip).ToList();
		if (candidates.Count < 3) return result;

		int n = candidates.Count;
		for (int i = 0; i < n; i++)
		{
			for (int j = i + 1; j < n; j++)
			{
				for (int k = j + 1; k < n; k++)
				{
					var triple = new List<TulipCard> { candidates[i], candidates[j], candidates[k] };
					if (_conditionChecker(triple))
					{
						result.Add(triple);
					}
				}
			}
		}
		return result;
	}

	/// <summary>
	/// 手札の中に、この収集家の条件を満たす組み合わせが1つ以上あるかどうか
	/// </summary>
	public bool CanSellFromHand(List<TulipCard> hand)
	{
		if (hand == null || hand.Count < 3) return false;
		var candidates = hand.Where(c => !c.IsFinanced && !c.IsBlackTulip).ToList();
		if (candidates.Count < 3) return false;

		int n = candidates.Count;
		for (int i = 0; i < n; i++)
		{
			for (int j = i + 1; j < n; j++)
			{
				for (int k = j + 1; k < n; k++)
				{
					var triple = new List<TulipCard> { candidates[i], candidates[j], candidates[k] };
					if (_conditionChecker(triple))
					{
						return true;
					}
				}
			}
		}
		return false;
	}

	/// <summary>
	/// 収集家カードの初期プールを作成して3つの山に分ける
	/// </summary>
	public static (List<CollectorCard> pile10, List<CollectorCard> pile15, List<CollectorCard> pile20) CreatePiles()
	{
		var p10 = new List<CollectorCard>
		{
			new CollectorCard("使用人", 10, "同色のC1, C2, C3を各1枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Color != first.Color)) return false;
				if (cards.Any(c => c.Rank != TulipRank.C)) return false;
				var varieties = cards.Select(c => c.VarietyNumber).Distinct().ToList();
				return varieties.Count == 3 && varieties.Contains(1) && varieties.Contains(2) && varieties.Contains(3);
			}),
			new CollectorCard("学者", 10, "白・黄・赤の同じ等級・品種を各1枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Rank != first.Rank)) return false;
				if (cards.Any(c => c.VarietyNumber != first.VarietyNumber)) return false;
				var colors = cards.Select(c => c.Color).Distinct().ToList();
				return colors.Count == 3;
			}),
			new CollectorCard("若者", 10, "同色の等級Cを計3枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Color != first.Color)) return false;
				return cards.All(c => c.Rank == TulipRank.C);
			}),
			new CollectorCard("酒場の店主", 10, "白・黄・赤の等級Cを各1枚", cards => {
				if (cards.Any(c => c.Rank != TulipRank.C)) return false;
				var colors = cards.Select(c => c.Color).Distinct().ToList();
				return colors.Count == 3;
			})
		};

		var p15 = new List<CollectorCard>
		{
			new CollectorCard("聖職者", 15, "同色の等級Bを計3枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Color != first.Color)) return false;
				return cards.All(c => c.Rank == TulipRank.B);
			}),
			new CollectorCard("貴婦人", 15, "白・黄・赤の等級Bを各1枚", cards => {
				if (cards.Any(c => c.Rank != TulipRank.B)) return false;
				var colors = cards.Select(c => c.Color).Distinct().ToList();
				return colors.Count == 3;
			}),
			new CollectorCard("お嬢様", 15, "同色のB1, B2, C各1枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Color != first.Color)) return false;
				bool hasB1 = cards.Any(c => c.Rank == TulipRank.B && c.VarietyNumber == 1);
				bool hasB2 = cards.Any(c => c.Rank == TulipRank.B && c.VarietyNumber == 2);
				bool hasC = cards.Any(c => c.Rank == TulipRank.C);
				return hasB1 && hasB2 && hasC;
			})
		};

		var p20 = new List<CollectorCard>
		{
			new CollectorCard("貴族", 20, "同色のA, B1, B2を各1枚", cards => {
				var first = cards[0];
				if (cards.Any(c => c.Color != first.Color)) return false;
				bool hasA = cards.Any(c => c.Rank == TulipRank.A);
				bool hasB1 = cards.Any(c => c.Rank == TulipRank.B && c.VarietyNumber == 1);
				bool hasB2 = cards.Any(c => c.Rank == TulipRank.B && c.VarietyNumber == 2);
				return hasA && hasB1 && hasB2;
			})
		};

		// シャッフルする（貴族は1枚なので実質p10とp15のみ）
		var rng = new Random();
		ShuffleList(p10, rng);
		ShuffleList(p15, rng);

		return (p10, p15, p20);
	}

	private static void ShuffleList(List<CollectorCard> list, Random rng)
	{
		int n = list.Count;
		while (n > 1)
		{
			n--;
			int k = rng.Next(n + 1);
			(list[k], list[n]) = (list[n], list[k]);
		}
	}
}
