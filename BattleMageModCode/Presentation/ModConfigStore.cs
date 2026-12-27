using System;
using Godot;
using STS2RitsuLib;
using STS2RitsuLib.Data;
using STS2RitsuLib.Utils.Persistence;

namespace BattleMageMod.BattleMageModCode.Presentation;

/// <summary>
/// [R7 #VIS-10] 合规收口：模组配置的持久化统一迁至 RitsuLib ModStorage（ModDataStore）。
/// 不再直接读写散文件，配置写入只经过 ModStorage API。
/// </summary>
internal static class ModConfigStore
{
	private const string ConfigKey = "config";

	private const string ConfigFileName = "battlemagemod_config.json";

	private static ModDataStore? _store;

	private static bool _registered;

	private static bool _unavailable;

	/// <summary>[R7 #VIS-10] 合规收口：向 ModStorage 注册本模组的配置存档槽位。</summary>
	internal static void EnsureRegistered()
	{
		if (_registered || _unavailable)
		{
			return;
		}
		_registered = true;
		try
		{
			using (RitsuLibFramework.BeginModDataRegistration(MainFile.ModId, false))
			{
				ModDataStore store = RitsuLibFramework.GetDataStore(MainFile.ModId);
				store.Register<ModConfig>(
					ConfigKey,
					ConfigFileName,
					SaveScope.Global,
					() => new ModConfig(),
					autoCreateIfMissing: true,
					migrationConfig: null,
					migrations: null);
				_store = store;
			}
			GD.Print("[BattleMageMod] ModStorage 配置槽位已注册");
		}
		catch (Exception ex)
		{
			_unavailable = true;
			GD.PrintErr("[BattleMageMod] ModStorage 注册失败，配置变更将不会被持久化: " + ex.Message);
		}
	}

	/// <summary>[R7 #VIS-10] 合规收口：读取 ModStorage 中的配置存档。</summary>
	internal static ModConfig? Load()
	{
		EnsureRegistered();
		if (_store == null)
		{
			return null;
		}
		try
		{
			return _store.Get<ModConfig>(ConfigKey);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 读取 ModStorage 配置失败: " + ex.Message);
			return null;
		}
	}

	/// <summary>[R7 #VIS-10] 合规收口：把配置写回 ModStorage。</summary>
	internal static void Save(ModConfig config)
	{
		EnsureRegistered();
		if (_store == null || config == null)
		{
			return;
		}
		try
		{
			_store.Modify<ModConfig>(ConfigKey, stored => stored.CopyFrom(config));
			_store.Save(ConfigKey);
		}
		catch (Exception ex)
		{
			GD.PrintErr("[BattleMageMod] 写入 ModStorage 配置失败: " + ex.Message);
		}
	}
}