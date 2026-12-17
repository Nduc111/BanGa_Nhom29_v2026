using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using CI.Core.Domain;
using CI.Core.Enemies;
using CI.Core.Session;
using CI.Core.Shared;
using UnityEngine;
using PlayMode = CI.Core.Shared.PlayMode;

namespace CI.Infrastructure
{
    public sealed class InvalidLevelDataException : GameException
    {
        public InvalidLevelDataException(string message, Exception inner = null) : base(message, inner) { }
    }
    public sealed class SaveCorruptedException : GameException
    {
        public SaveCorruptedException(string message, Exception inner = null) : base(message, inner) { }
    }
    public sealed class GameConfig
    {
        public Balance Balance { get; }
        public LevelDefinition[] Levels { get; }
        public EndlessDefinition Endless { get; }
        private GameConfig(Balance balance, LevelDefinition[] levels, EndlessDefinition endless)
        { Balance = balance; Levels = levels; Endless = endless; }

        public IModeRules RulesFor(GameSnapshot snapshot)
        {
            switch (snapshot.mode)
            {
                case PlayMode.Campaign:
                    if (snapshot.levelId < 1 || snapshot.levelId > Levels.Length)
                        throw new SaveCorruptedException("Màn trong ô lưu không khớp cấu hình.");
                    LevelDefinition level = Levels[snapshot.levelId - 1];
                    if (snapshot.wave > level.waves.Length)
                        throw new SaveCorruptedException("Đợt trong ô lưu không khớp cấu hình màn.");
                    return new CampaignMode(level);
                case PlayMode.Endless:
                    return new EndlessMode(new EndlessWaveGenerator(Balance, Endless));
                case PlayMode.BossRush:
                    if (snapshot.wave > 2)
                        throw new SaveCorruptedException("Ô lưu Boss Rush có chỉ số Boss không hợp lệ.");
                    return new BossRushMode();
                default:
                    throw new SaveCorruptedException("Chế độ trong ô lưu không hợp lệ.");
            }
        }

        public static GameConfig Read(string directory)
        {
            try
            {
                Balance balance = ReadJson<Balance>(directory, "balance.json");
                if (balance.maxHp != 100 || balance.lives != 3 || balance.arenaWidth != 16 || balance.arenaHeight != 9 ||
                    !Positive(balance.shipSpeed) || !Positive(balance.invulnerability) || !Positive(balance.comboWindow) ||
                    !Positive(balance.shieldDuration) || !Positive(balance.piercingDuration) || !Positive(balance.rapidDuration) ||
                    !Positive(balance.rapidMultiplier) || !Positive(balance.missileBossRatio) || !Positive(balance.missileStagger) ||
                    balance.missileDamage <= 0 || balance.pityLimit <= 0 ||
                    balance.weapons == null || balance.weapons.Length != 2 ||
                    balance.enemies == null || balance.enemies.Length != 7 ||
                    balance.items == null || balance.items.Length != 7 ||
                    balance.weapons.Any(w => w == null || string.IsNullOrWhiteSpace(w.name) ||
                        !Positive(w.cooldown) || !Positive(w.speed) || w.damage <= 0) ||
                    balance.enemies.Any(e => e == null || string.IsNullOrEmpty(e.name) ||
                        e.hp <= 0 || e.damage <= 0 || e.cost <= 0 || e.score < 0 ||
                        !Positive(e.radius) || !Positive(e.speed) || !Positive(e.fireInterval)) ||
                    balance.items.Any(item => item == null || item.weight < 0 || item.weight > 100000 || string.IsNullOrEmpty(item.name)) ||
                    !balance.items.Any(item => item.rare && item.weight > 0))
                    throw new InvalidLevelDataException("Cấu hình cân bằng bị thiếu hoặc không hợp lệ.");

                var levels = new LevelDefinition[6];
                for (int i = 0; i < levels.Length; i++)
                {
                    LevelDefinition level = ReadJson<LevelDefinition>(directory, $"level_{i + 1:00}.json");
                    if (level.id != i + 1 || string.IsNullOrEmpty(level.name) || string.IsNullOrEmpty(level.description) ||
                        level.difficulty < 1 || level.difficulty > 9 || level.waves == null || level.waves.Length == 0 ||
                        level.waves.Any(w => w == null || string.IsNullOrEmpty(w.name) || w.groups == null ||
                            w.groups.Length == 0 || w.groups.Any(g => g == null || g.count < 1 || g.count > 24 ||
                                !Enum.IsDefined(typeof(EnemyKind), g.kind)) || w.groups.Sum(g => g.count) > 24))
                        throw new InvalidLevelDataException($"Cấu hình màn {i + 1} bị thiếu hoặc không hợp lệ.");
                    levels[i] = level;
                }
                EndlessDefinition endless = ReadJson<EndlessDefinition>(directory, "endless.json");
                int cheapestChicken = balance.enemies.Take((int)EnemyKind.Mother).Min(enemy => enemy.cost);
                if (endless.initialBudget < cheapestChicken || endless.increasePerWave <= 0 ||
                    endless.maxEnemies < 1 || endless.maxEnemies > 24 || endless.bossEvery != 10)
                    throw new InvalidLevelDataException("Cấu hình Endless không hợp lệ.");
                return new GameConfig(balance, levels, endless);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            {
                throw new InvalidLevelDataException("Không thể nạp cấu hình. Kiểm tra thư mục dữ liệu của game.", ex);
            }
        }

        private static bool Positive(float value) => value > 0 && !float.IsInfinity(value);
        private static T ReadJson<T>(string path, string name) where T : class
        {
            string text = File.ReadAllText(Path.Combine(path, name), Encoding.UTF8);
            return JsonUtility.FromJson<T>(text) ?? throw new InvalidLevelDataException("Thiếu dữ liệu cấu hình.");
        }
    }

    internal static class JsonFile
    {
        public static void Write(string path, string data)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string pending = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllText(pending, data, new UTF8Encoding(false));
                if (File.Exists(path)) File.Replace(pending, path, null);
                else File.Move(pending, path);
            }
            finally
            {
                if (File.Exists(pending)) File.Delete(pending);
            }
        }
    }

    public sealed class FileSaveStorage : ISaveStorage
    {
        [Serializable] private sealed class Envelope { public int schema; public string snapshot, checksum; }
        public sealed class SlotInfo
        {
            public int Number { get; }
            public GameSnapshot Snapshot { get; }
            public string Problem => Error?.Message;
            internal SaveCorruptedException Error { get; }

            internal SlotInfo(int number, GameSnapshot snapshot = null, SaveCorruptedException error = null)
            { Number = number; Snapshot = snapshot; Error = error; }
        }

        private readonly string _root;
        public const int SlotCount = 3;
        public FileSaveStorage(string root) { _root = root; }

        public void Write(int slot, GameSnapshot snapshot) => Write(slot, snapshot, updateExisting: false);

        public void Update(int slot, GameSnapshot snapshot) => Write(slot, snapshot, updateExisting: true);

        private void Write(int slot, GameSnapshot snapshot, bool updateExisting)
        {
            string path = Slot(slot);
            Validate(snapshot);
            if (string.IsNullOrEmpty(snapshot.matchId))
            {
                snapshot = snapshot.CopyForSave(snapshot.savedAt);
                snapshot.matchId = LegacyMatchId(snapshot);
            }

            Directory.CreateDirectory(_root);
            using var writeLock = OpenWriteLock();
            SlotInfo[] slots = ScanSlots();
            var primarySlots = PrimarySlots(slots);
            if (primarySlots.TryGetValue(snapshot.matchId, out SlotInfo existing) && existing.Number != slot)
                throw new GameException($"Trận này đã thuộc ô {existing.Number:00}. Hãy cập nhật ô đó.");
            if (updateExisting && existing == null)
                throw new GameException($"Ô {slot:00} đã thay đổi. Hãy chọn lại ô lưu cho trận này.");

            foreach (SlotInfo item in slots)
            {
                if (item.Snapshot == null || primarySlots[item.Snapshot.matchId].Number == item.Number) continue;
                ArchiveSlot(item.Number, "save_duplicate_backups");
            }
            string payload = JsonUtility.ToJson(snapshot);
            var data = new Envelope { schema = 1, snapshot = payload, checksum = Checksum(payload) };
            JsonFile.Write(path, JsonUtility.ToJson(data, true));
        }

        public bool ArchiveCompletedMatch(string matchId)
        {
            if (string.IsNullOrEmpty(matchId) || !Directory.Exists(_root)) return false;

            using var writeLock = OpenWriteLock();
            SlotInfo[] matches = ScanSlots().Where(item => item.Snapshot?.matchId == matchId).ToArray();
            if (matches.Length == 0) return false;

            // Keep the active checkpoint available if archiving one of its legacy copies fails.
            SlotInfo primary = PrimarySlots(matches)[matchId];
            foreach (SlotInfo item in matches)
                if (item.Number != primary.Number) ArchiveSlot(item.Number, "save_completed_backups");
            ArchiveSlot(primary.Number, "save_completed_backups");
            return true;
        }

        private FileStream OpenWriteLock() => new FileStream(Path.Combine(_root, "save_slots.lock"),
            FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);

        private void ArchiveSlot(int slot, string folder)
        {
            string backup = Path.Combine(_root, folder);
            Directory.CreateDirectory(backup);
            File.Move(Slot(slot), Path.Combine(backup, $"slot_{slot:00}_{Guid.NewGuid():N}.json"));
        }

        public IReadOnlyList<SlotInfo> ReadSlots()
        {
            SlotInfo[] slots = ScanSlots();
            var primarySlots = PrimarySlots(slots);
            for (int i = 0; i < slots.Length; i++)
            {
                SlotInfo item = slots[i];
                if (item.Snapshot != null && primarySlots[item.Snapshot.matchId].Number != item.Number)
                    slots[i] = new SlotInfo(item.Number);
            }
            return slots;
        }

        public GameSnapshot Read(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            SlotInfo result = ReadSlots()[slot - 1];
            if (result.Error != null) throw result.Error;
            return result.Snapshot;
        }

        private SlotInfo[] ScanSlots()
        {
            var slots = new SlotInfo[SlotCount];
            for (int i = 0; i < slots.Length; i++)
            {
                int slot = i + 1;
                try { slots[i] = new SlotInfo(slot, ReadFile(slot)); }
                catch (SaveCorruptedException ex) { slots[i] = new SlotInfo(slot, error: ex); }
            }
            return slots;
        }

        private static Dictionary<string, SlotInfo> PrimarySlots(IEnumerable<SlotInfo> slots) =>
            slots.Where(item => item.Snapshot != null)
                .GroupBy(item => item.Snapshot.matchId, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group
                    .OrderByDescending(item => DateTimeOffset.TryParse(item.Snapshot.savedAt, CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTimeOffset time) ? time : DateTimeOffset.MinValue)
                    .ThenByDescending(item => item.Number).First(), StringComparer.Ordinal);

        private GameSnapshot ReadFile(int slot)
        {
            string path = Slot(slot);
            try
            {
                string text = File.ReadAllText(path, Encoding.UTF8);
                Envelope data = JsonUtility.FromJson<Envelope>(text);
                if (data == null || data.schema != 1 || string.IsNullOrEmpty(data.snapshot) ||
                    data.checksum != Checksum(data.snapshot)) throw new SaveCorruptedException("Tệp lưu bị hỏng hoặc sai phiên bản.");
                GameSnapshot snapshot = JsonUtility.FromJson<GameSnapshot>(data.snapshot);
                Validate(snapshot);
                if (string.IsNullOrEmpty(snapshot.matchId)) snapshot.matchId = LegacyMatchId(snapshot);
                return snapshot;
            }
            catch (FileNotFoundException) { return null; }
            catch (DirectoryNotFoundException) { return null; }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException)
            { throw new SaveCorruptedException("Không đọc được tệp lưu.", ex); }
        }

        // Version-one progress can only be linked safely when the entire old snapshot matches.
        private static string LegacyMatchId(GameSnapshot snapshot) =>
            "legacy:" + Checksum(JsonUtility.ToJson(snapshot.CopyForSave(null)));

        private string Slot(int slot)
        {
            if (slot < 1 || slot > SlotCount) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(_root, $"save_slot_{slot}.json");
        }
        private static string Checksum(string text)
        {
            using (SHA256 hash = SHA256.Create())
                return Convert.ToBase64String(hash.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }
        private static bool Finite(float value) => !float.IsInfinity(value) && !float.IsNaN(value);
        private static bool Point(V2 value) => Finite(value.x) && Finite(value.y);
        private static void Validate(GameSnapshot value)
        {
            if (value == null || value.version != 1 || value.wave < 1 || value.levelId < 1 || value.levelId > 6 ||
                value.score < 0 || value.combo < 1 || value.combo > 5 || !Finite(value.elapsed) || value.elapsed < 0 ||
                !Enum.IsDefined(typeof(PlayMode), value.mode) || !Finite(value.accumulator) ||
                value.random == null || value.random.value == 0 || value.ship == null ||
                value.ship.hp < 0 || value.ship.hp > 100 || value.ship.lives < 1 || value.ship.lives > 3 ||
                value.ship.level < 1 || value.ship.level > 5 || value.ship.missiles < 0 || value.ship.missiles > 5 ||
                !Point(value.ship.position) || !Point(value.ship.velocity) ||
                !Enum.IsDefined(typeof(WeaponKind), value.ship.weapon) || !Enum.IsDefined(typeof(ShipState), value.ship.state) ||
                value.enemies == null || value.enemies.Count > 32 ||
                value.enemies.Any(e => e == null || !Enum.IsDefined(typeof(EnemyKind), e.kind) ||
                    !BossPhaseRules.IsValid(e.phase, e.nextPhase) || !Point(e.position) || !Point(e.origin) ||
                    !Point(e.previous) || e.hp <= 0) ||
                value.projectiles == null || value.projectiles.Count > 720 ||
                value.projectiles.Any(p => p == null || p.hitEnemies == null || p.hitsRemaining < 1 ||
                    !Point(p.position) || !Point(p.previous) || !Point(p.velocity)) ||
                value.loot == null || value.loot.Any(l => l == null || !Enum.IsDefined(typeof(ItemKind), l.kind) || !Point(l.position)))
                throw new SaveCorruptedException("Tệp lưu thiếu trạng thái trận đấu bắt buộc.");
        }
    }

    [Serializable] public sealed class PlayerSettingsData
    {
        public float music = .75f, effects = .90f;
        public bool muteMusic, muteEffects;
        public KeyCode[] keys = { KeyCode.W, KeyCode.S, KeyCode.A, KeyCode.D, KeyCode.Space, KeyCode.E, KeyCode.Escape };
    }

    public sealed class PreferencesFile
    {
        private readonly string _path;
        public PreferencesFile(string root) { _path = Path.Combine(root, "settings.json"); }
        public PlayerSettingsData Load()
        {
            if (!File.Exists(_path)) return new PlayerSettingsData();
            var data = JsonUtility.FromJson<PlayerSettingsData>(File.ReadAllText(_path, Encoding.UTF8));
            if (data?.keys == null || data.keys.Length != 7 || data.keys.Distinct().Count() != 7 ||
                data.keys.Any(key => key == KeyCode.None || !Enum.IsDefined(typeof(KeyCode), key)) ||
                float.IsNaN(data.music) || float.IsNaN(data.effects)) throw new IOException("Tệp cài đặt không hợp lệ.");
            data.music = Mathf.Clamp01(data.music);
            data.effects = Mathf.Clamp01(data.effects);
            return data;
        }
        public void Store(PlayerSettingsData data) => JsonFile.Write(_path, JsonUtility.ToJson(data, true));
    }

    public sealed class HighScoreTable
    {
        [Serializable] private sealed class Records { public List<ScoreRecord> items = new List<ScoreRecord>(); }
        private readonly string _path;
        public HighScoreTable(string root) { _path = Path.Combine(root, "leaderboard.json"); }
        public IReadOnlyList<ScoreRecord> Top(PlayMode mode) => Ordered(Read().items, mode).Take(10).ToArray();
        public int Add(ScoreRecord record)
        {
            Records table = Read();
            table.items.Add(record);
            ScoreRecord[] best = Ordered(table.items, record.mode).Take(10).ToArray();
            int index = Array.IndexOf(best, record);
            if (index < 0) return 0;
            table.items.RemoveAll(row => row.mode == record.mode);
            table.items.AddRange(best);
            JsonFile.Write(_path, JsonUtility.ToJson(table, true));
            return index + 1;
        }
        private Records Read()
        {
            if (!File.Exists(_path)) return new Records();
            Records table = JsonUtility.FromJson<Records>(File.ReadAllText(_path, Encoding.UTF8));
            if (table?.items == null || table.items.Any(r => r == null || r.points < 0 || r.waves < 0 ||
                float.IsNaN(r.time) || float.IsInfinity(r.time) || r.time < 0 || r.level < 1 || r.level > 6 ||
                !Enum.IsDefined(typeof(PlayMode), r.mode))) throw new IOException("Tệp bảng xếp hạng không hợp lệ.");
            return table;
        }
        private static IEnumerable<ScoreRecord> Ordered(IEnumerable<ScoreRecord> table, PlayMode mode)
        {
            IEnumerable<ScoreRecord> rows = table.Where(row => row.mode == mode);
            if (mode == PlayMode.BossRush) return rows.OrderBy(row => row.time).ThenByDescending(row => row.points);
            if (mode == PlayMode.Endless) return rows.OrderByDescending(row => row.time).ThenByDescending(row => row.points);
            return rows.OrderByDescending(row => row.points).ThenByDescending(row => row.level);
        }
    }
}
