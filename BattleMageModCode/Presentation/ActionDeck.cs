using System;
using System.Collections.Generic;
using Godot;

namespace BattleMageMod.BattleMageModCode.Presentation;

internal sealed class ActionDeck
{
	private readonly string[] _pool;

	private readonly List<string> _bag = new List<string>();

	private readonly Random _rng = new Random();

	private string _lastPlayed;

	public ActionDeck(params string[] pool)
	{
		_pool = pool;
	}

	public string Next(SpriteFrames frames, bool randomize)
	{
		if (frames == null || _pool.Length == 0)
		{
			return null;
		}
		if (!randomize)
		{
			string[] pool = _pool;
			foreach (string text in pool)
			{
				if (frames.HasAnimation(text))
				{
					return text;
				}
			}
			return null;
		}
		if (_bag.Count == 0)
		{
			string[] pool = _pool;
			foreach (string text2 in pool)
			{
				if (frames.HasAnimation(text2))
				{
					_bag.Add(text2);
				}
			}
			if (_bag.Count == 0)
			{
				return null;
			}
			for (int num = _bag.Count - 1; num > 0; num--)
			{
				int num2 = _rng.Next(num + 1);
				List<string> bag = _bag;
				int i = num;
				List<string> bag2 = _bag;
				int index = num2;
				string text3 = _bag[num2];
				string text4 = _bag[num];
				string text5 = (bag[i] = text3);
				text5 = (bag2[index] = text4);
			}
			if (_bag.Count > 1 && _bag[0] == _lastPlayed)
			{
				int num3 = _rng.Next(1, _bag.Count);
				List<string> bag3 = _bag;
				List<string> bag2 = _bag;
				int index = num3;
				string text4 = _bag[num3];
				string text3 = _bag[0];
				string text5 = (bag3[0] = text4);
				text5 = (bag2[index] = text3);
			}
		}
		string text10 = _bag[0];
		_bag.RemoveAt(0);
		_lastPlayed = text10;
		return text10;
	}
}
