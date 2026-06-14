using Godot;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// プレイヤーデータクラス
/// </summary>
public partial class Player : RefCounted
{
	public string PlayerName { get; set; }
	public int PlayerIndex { get; set; }
	public int Guilders { get; set; }
	public int BidMarkersAvailable { get; set; }
	public List<TulipCard> Hand { get; set; }
	public bool IsHuman { get; set; }
	public Godot.Color PlayerColor { get; set; }
	public bool HasSoldToCollectorThisRound { get; set; }

	/// <summary>
	/// プレイヤーのカラーテーブル
	/// </summary>
	private static readonly Godot.Color[] PlayerColors = new Godot.Color[]
	{
		new Godot.Color(0.2f, 0.5f, 0.9f),   // 青
		new Godot.Color(0.9f, 0.3f, 0.3f),   // 赤
		new Godot.Color(0.3f, 0.8f, 0.3f),   // 緑
		new Godot.Color(0.9f, 0.7f, 0.1f),   // 黄
		new Godot.Color(0.7f, 0.3f, 0.9f),   // 紫
	};

	public Player()
	{
		PlayerName = "プレイヤー";
		PlayerIndex = 0;
		Guilders = 20;
		BidMarkersAvailable = 3;
		Hand = new List<TulipCard>();
		IsHuman = false;
		PlayerColor = PlayerColors[0];
	}

	/// <summary>
	/// プレイヤーを初期化
	/// </summary>
	public void Initialize(int index, string name, bool isHuman)
	{
		PlayerIndex = index;
		PlayerName = name;
		IsHuman = isHuman;
		Guilders = 20;
		BidMarkersAvailable = 3;
		Hand = new List<TulipCard>();
		PlayerColor = PlayerColors[index % PlayerColors.Length];
		HasSoldToCollectorThisRound = false;
	}

	/// <summary>
	/// ギルダーを支払う（支払えない場合false）
	/// </summary>
	public bool Pay(int amount)
	{
		if (Guilders >= amount)
		{
			Guilders -= amount;
			return true;
		}
		return false;
	}

	/// <summary>
	/// ギルダーを受け取る
	/// </summary>
	public void Receive(int amount)
	{
		Guilders += amount;
	}

	/// <summary>
	/// カードを手札に追加
	/// </summary>
	public void AddCard(TulipCard card)
	{
		Hand.Add(card);
	}

	/// <summary>
	/// カードを手札から除去
	/// </summary>
	public bool RemoveCard(TulipCard card)
	{
		return Hand.Remove(card);
	}

	/// <summary>
	/// 使用可能な最大ビッドマーカー数（初期3個、抵当カードの枚数分減少）
	/// </summary>
	public int MaxBidMarkers => Mathf.Max(0, 3 - Hand.Count(c => c.IsFinanced));

	/// <summary>
	/// ビッドマーカーを使用
	/// </summary>
	public bool UseBidMarker()
	{
		if (BidMarkersAvailable > 0)
		{
			BidMarkersAvailable--;
			return true;
		}
		return false;
	}

	/// <summary>
	/// ビッドマーカーを回収
	/// </summary>
	public void RecoverBidMarker()
	{
		if (BidMarkersAvailable < MaxBidMarkers)
		{
			BidMarkersAvailable++;
		}
	}

	/// <summary>
	/// 全ビッドマーカーをリセット（手元に戻せるものをすべて戻す）
	/// </summary>
	public void ResetBidMarkers()
	{
		BidMarkersAvailable = MaxBidMarkers;
	}

	/// <summary>
	/// ファイナンス中のカードの借金合計を計算
	/// </summary>
	public int GetTotalDebt()
	{
		int debt = 0;
		foreach (var card in Hand)
		{
			if (card.IsFinanced)
			{
				debt += card.FinanceDebt;
			}
		}
		return debt;
	}

	/// <summary>
	/// バブルバースト時のスコアを計算
	/// （ギルダー - 借金 = 最終スコア、手持ちチューリップは無価値）
	/// </summary>
	public int CalculateFinalScore()
	{
		return Guilders - GetTotalDebt();
	}
}
