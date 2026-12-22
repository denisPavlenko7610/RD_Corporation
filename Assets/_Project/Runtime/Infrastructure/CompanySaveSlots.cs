using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using RD.Foundation;
using RD.Save;
using UnityEngine;

namespace RD.Corporation
{
	public enum CompanySaveSlotStatus
	{
		Empty,
		Ready,
		RecoveryAvailable,
		Missing,
		Corrupt,
		Incompatible,
		MetadataMissing,
		MetadataCorrupt
	}

	public sealed class CompanySaveSlot
	{
		internal CompanySaveSlot(string id, int number, string name, long createdUtcSeconds, long lastOpenedUtcSeconds, CompanySaveSlotStatus status)
		{
			Id = id;
			Number = number;
			Name = name ?? string.Empty;
			CreatedUtcSeconds = createdUtcSeconds;
			LastOpenedUtcSeconds = lastOpenedUtcSeconds;
			Status = status;
		}

		public string Id { get; }
		public int Number { get; }
		public string Name { get; }
		public long CreatedUtcSeconds { get; }
		public long LastOpenedUtcSeconds { get; }
		public CompanySaveSlotStatus Status { get; }
		public bool CanOpen => Status is CompanySaveSlotStatus.Ready or CompanySaveSlotStatus.RecoveryAvailable;
		public bool CanDelete => Status != CompanySaveSlotStatus.Empty;
	}

	public sealed class CompanySaveRecoveryRequiredException : InvalidOperationException
	{
		public CompanySaveRecoveryRequiredException(string slotId)
			: base($"Save slot '{slotId}' requires explicit backup recovery confirmation.")
		{
		}
	}

	public sealed class CompanySaveSlotsFullException : InvalidOperationException
	{
		public CompanySaveSlotsFullException()
			: base("All company save slots are in use.")
		{
		}
	}

	public sealed class CompanySaveSlots
	{
		private const int MetadataSchema = 1;
		private const string MetadataStorageSlot = "slot-metadata";
		private const long MaximumTimestampSeconds = 253402300799;
		public const int MaximumNameLength = 32;
		private static readonly string[] SlotIds = { "slot-1", "slot-2", "slot-3" };

		private readonly string _slotsDirectory;
		private readonly OfficeGridDefinition _officeGrid;
		private readonly ContentRegistry _content;
		private readonly AsyncGate _operationGate = new();
		private readonly UnityJsonSaveSerializer _serializer = new();

		public CompanySaveSlots(
			string profileDirectory,
			OfficeGridDefinition officeGrid = null,
			ContentRegistry content = null
		)
		{
			if (string.IsNullOrWhiteSpace(profileDirectory))
			{
				throw new ArgumentException("A save profile directory is required.", nameof(profileDirectory));
			}

			_slotsDirectory = Path.Combine(Path.GetFullPath(profileDirectory), "Slots");
			_officeGrid = officeGrid ?? OfficeGridDefinition.LegacyAndroid;
			_content = content;
		}

		public async Awaitable<IReadOnlyList<CompanySaveSlot>> ListAsync(CancellationToken token = default)
		{
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					return await ReadSlotsAsync(token);
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		public async Awaitable<CompanySaveSlot> CreateSlotAsync(string name, CompanyState state, long utcSeconds, CancellationToken token = default)
		{
			if (state == null)
			{
				throw new ArgumentNullException(nameof(state));
			}
			if (utcSeconds < 0 || utcSeconds > MaximumTimestampSeconds)
			{
				throw new ArgumentOutOfRangeException(nameof(utcSeconds));
			}

			string normalizedName = ValidateName(name);
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					IReadOnlyList<CompanySaveSlot> slots = await ReadSlotsAsync(token);
					CompanySaveSlot empty = slots.FirstOrDefault(slot => slot.Status == CompanySaveSlotStatus.Empty);
					if (empty == null)
					{
						throw new CompanySaveSlotsFullException();
					}

					string directory = GetSlotDirectory(empty.Id);
					CompanySave save = new(directory, _officeGrid, _content);
					await save.WriteAsync(state, 1, token);

					SlotMetadata metadata = new()
					{
						Schema = MetadataSchema,
						Id = empty.Id,
						Name = normalizedName,
						CreatedUtcSeconds = utcSeconds,
						LastOpenedUtcSeconds = utcSeconds
					};
					await WriteMetadataAsync(directory, metadata, token);
					return new CompanySaveSlot(empty.Id, empty.Number, normalizedName, utcSeconds, utcSeconds, CompanySaveSlotStatus.Ready);
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		public async Awaitable<CompanySave> OpenSlotAsync(string slotId, long utcSeconds, bool confirmBackupRecovery, CancellationToken token = default)
		{
			if (utcSeconds < 0 || utcSeconds > MaximumTimestampSeconds)
			{
				throw new ArgumentOutOfRangeException(nameof(utcSeconds));
			}

			GetSlotIndex(slotId);
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					string directory = GetSlotDirectory(slotId);
					SlotMetadata metadata = await ReadMetadataAsync(directory, slotId, token);
					if (metadata == null)
					{
						throw new FileNotFoundException($"Save slot '{slotId}' is empty.");
					}

					CompanySave save = new(directory, _officeGrid, _content);
					(CompanyState state, bool recovered) = await save.LoadAsync(token);
					if (state == null)
					{
						throw new FileNotFoundException($"Save slot '{slotId}' has no valid company snapshot.");
					}
					if (recovered && !confirmBackupRecovery)
					{
						throw new CompanySaveRecoveryRequiredException(slotId);
					}

					metadata.LastOpenedUtcSeconds = utcSeconds;
					await WriteMetadataAsync(directory, metadata, token);
					return save;
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		public async Awaitable<CompanySaveSlot> GetContinueSlotAsync(CancellationToken token = default)
		{
			IReadOnlyList<CompanySaveSlot> slots = await ListAsync(token);
			return slots
				.Where(slot => slot.CanOpen)
				.OrderByDescending(slot => slot.LastOpenedUtcSeconds)
				.ThenBy(slot => slot.Number)
				.FirstOrDefault();
		}

		public async Awaitable DeleteSlotAsync(string slotId, bool confirmDelete, CancellationToken token = default)
		{
			if (!confirmDelete)
			{
				throw new InvalidOperationException("Deleting a company save slot requires explicit confirmation.");
			}

			GetSlotIndex(slotId);
			try
			{
				using (await _operationGate.EnterAsync(token))
				{
					CompanySaveSlot slot = await InspectSlotAsync(slotId, token);
					if (!slot.CanDelete)
					{
						throw new InvalidOperationException("An empty company save slot cannot be deleted.");
					}

					await Awaitable.BackgroundThreadAsync();
					token.ThrowIfCancellationRequested();
					string directory = GetSlotDirectory(slotId);
					if (Directory.Exists(directory))
					{
						Directory.Delete(directory, recursive: true);
					}
				}
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		private async Awaitable<IReadOnlyList<CompanySaveSlot>> ReadSlotsAsync(CancellationToken token)
		{
			try
			{
				List<CompanySaveSlot> slots = new(SlotIds.Length);
				foreach (string slotId in SlotIds)
					slots.Add(await InspectSlotAsync(slotId, token));

				return slots.AsReadOnly();
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		private async Awaitable<CompanySaveSlot> InspectSlotAsync(string slotId, CancellationToken token)
		{
			int slotIndex = GetSlotIndex(slotId);
			string directory = GetSlotDirectory(slotId);
			SlotMetadata metadata;
			try
			{
				metadata = await ReadMetadataAsync(directory, slotId, token);
			}
			catch (NotSupportedException)
			{
				return new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.Incompatible);
			}
			catch (InvalidSaveDataException)
			{
				return new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.MetadataCorrupt);
			}
			catch (FileNotFoundException)
			{
				return new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.MetadataCorrupt);
			}

			if (metadata == null)
			{
				try
				{
					(CompanyState orphaned, _) = await new CompanySave(directory, _officeGrid, _content).LoadAsync(token);
					return orphaned == null
						? new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.Empty)
						: new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.MetadataMissing);
				}
				catch (NotSupportedException)
				{
					return new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.Incompatible);
				}
				catch (InvalidSaveDataException)
				{
					return new CompanySaveSlot(slotId, slotIndex + 1, null, 0, 0, CompanySaveSlotStatus.MetadataMissing);
				}
			}

			try
			{
				(CompanyState state, bool recovered) = await new CompanySave(directory, _officeGrid, _content).LoadAsync(token);
				CompanySaveSlotStatus status = state == null
					? CompanySaveSlotStatus.Missing
					: recovered ? CompanySaveSlotStatus.RecoveryAvailable : CompanySaveSlotStatus.Ready;
				return ToSlot(metadata, slotIndex, status);
			}
			catch (NotSupportedException)
			{
				return ToSlot(metadata, slotIndex, CompanySaveSlotStatus.Incompatible);
			}
			catch (InvalidSaveDataException)
			{
				return ToSlot(metadata, slotIndex, CompanySaveSlotStatus.Corrupt);
			}
		}

		private async Awaitable<SlotMetadata> ReadMetadataAsync(string directory, string slotId, CancellationToken token)
		{
			FileSaveStorage storage = new(directory);
			if (!await storage.ExistsAsync(MetadataStorageSlot, token))
			{
				return null;
			}

			string payload = await storage.ReadAsync(MetadataStorageSlot, token);
			await Awaitable.MainThreadAsync();
			SlotMetadata metadata = _serializer.Deserialize<SlotMetadata>(payload);
			if (metadata == null)
			{
				throw new InvalidSaveDataException("The company slot metadata is empty.");
			}
			if (metadata.Schema > MetadataSchema)
			{
				throw new NotSupportedException($"Save slot metadata schema {metadata.Schema} requires a newer version of the game.");
			}
			if (metadata.Schema != MetadataSchema || metadata.Id != slotId || !IsValidName(metadata.Name) ||
				metadata.CreatedUtcSeconds < 0 || metadata.CreatedUtcSeconds > MaximumTimestampSeconds ||
				metadata.LastOpenedUtcSeconds < 0 || metadata.LastOpenedUtcSeconds > MaximumTimestampSeconds)
			{
				throw new InvalidSaveDataException("The company slot metadata is invalid.");
			}

			return metadata;
		}

		private async Awaitable WriteMetadataAsync(string directory, SlotMetadata metadata, CancellationToken token)
		{
			try
			{
				FileSaveStorage storage = new(directory);
				string payload = _serializer.Serialize(metadata);
				await storage.WriteAsync(MetadataStorageSlot, payload, token);
			}
			finally
			{
				await Awaitable.MainThreadAsync();
			}
		}

		private string GetSlotDirectory(string slotId)
		{
			GetSlotIndex(slotId);
			return Path.Combine(_slotsDirectory, slotId);
		}

		private static CompanySaveSlot ToSlot(SlotMetadata metadata, int slotIndex, CompanySaveSlotStatus status) =>
			new(metadata.Id, slotIndex + 1, metadata.Name, metadata.CreatedUtcSeconds, metadata.LastOpenedUtcSeconds, status);

		private static int GetSlotIndex(string slotId)
		{
			for (int index = 0; index < SlotIds.Length; index++)
			{
				if (string.Equals(SlotIds[index], slotId, StringComparison.Ordinal))
				{
					return index;
				}
			}

			throw new ArgumentException("The company save slot ID is invalid.", nameof(slotId));
		}

		private static string ValidateName(string name)
		{
			string normalizedName = name?.Trim();
			if (!IsValidName(normalizedName))
			{
				throw new ArgumentException($"Company names must contain 1 to {MaximumNameLength} non-control characters.", nameof(name));
			}

			return normalizedName;
		}

		private static bool IsValidName(string name) =>
			!string.IsNullOrWhiteSpace(name) &&
			name.Length <= MaximumNameLength &&
			!name.Any(char.IsControl);

		[Serializable]
		private sealed class SlotMetadata
		{
			public int Schema;
			public string Id;
			public string Name;
			public long CreatedUtcSeconds;
			public long LastOpenedUtcSeconds;
		}
	}
}