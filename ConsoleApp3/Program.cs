using MusicForMe;
using MusicForMe.AudioManagement;
using System.Text.Json;
namespace MusicForMe.Accounts
{
    public class User
    {
        public int Id { get; set; }
        public string LastName { get; set; }
        public string FirstName { get; set; }
        public string Patronymic { get; set; }
        public List<int> LikeList { get; set; } = new List<int>();
        public List<int> BlackList { get; set; } = new List<int>();
        public List<int> LastListened { get; set; } = new List<int>();
    }
}

namespace MusicForMe.AudioManagement
{
    public class Audio
    {
        public int ID { get; set; }
        public AudioMetadata Metadata { get; set; }
        public AudioProperties Properties { get; set; }

        public Audio(int id, AudioMetadata metadata, AudioProperties properties)
        {
            ID = id;
            Metadata = metadata;
            Properties = properties;
        }
    }

    public class AudioMetadata
    {
        public string Artist { get; set; }
        public string Title { get; set; }
        public string Album { get; set; }
        public string Genre { get; set; }
        public int ReleaseYear { get; set; }
    }

    public class AudioProperties
    {
        public int? BPM { get; set; }
        public string Key { get; set; }
        public double? Acousticness { get; set; }
        public double? Energy { get; set; }
        public double? Instrumentalness { get; set; }
        public double? Speechiness { get; set; }
        public double? Valence { get; set; }
    }
}
public class RecommendedTrack
{
    public int AudioId { get; set; }
    public string Title { get; set; }
    public string ArtistName { get; set; }
    public string GenreName { get; set; }
    public double RelevanceScore { get; set; }
    public string RecommendationReason { get; set; }
}
public class SimpleMusicRecommender
{
    private readonly List<MusicForMe.AudioManagement.Audio> _allAudios;
    private readonly List<MusicForMe.Accounts.User> _allUsers;

    public SimpleMusicRecommender(
        List<MusicForMe.AudioManagement.Audio> allAudios,
        List<MusicForMe.Accounts.User> allUsers)
    {
        _allAudios = allAudios;
        _allUsers = allUsers;
    }

    public List<RecommendedTrack> GetSimpleRecommendations(int userId, int count = 10)
    {
        var user = _allUsers.FirstOrDefault(u => u.Id == userId);
        if (user == null)
        {
            return GetPopularTracks(count, "Пользователь не найден.");
        }

        var listenedAndLikedAudioIds = new HashSet<int>(user.LastListened.Concat(user.LikeList));
        var blacklistedAudioIds = new HashSet<int>(user.BlackList);

        if (listenedAndLikedAudioIds.Count < 5)
        {
            return GetPopularTracks(count, "Недостаточно данных для персонализации.");
        }

        var preferredAudios = _allAudios
            .Where(a => listenedAndLikedAudioIds.Contains(a.ID))
            .ToList();

        var genreCounts = preferredAudios
            .GroupBy(a => a.Metadata.Genre)
            .ToDictionary(g => g.Key, g => g.Count());

        var artistCounts = preferredAudios
            .GroupBy(a => a.Metadata.Artist)
            .ToDictionary(g => g.Key, g => g.Count());

        var candidateRecommendations = new List<RecommendedTrack>();

        foreach (var audio in _allAudios)
        {
            if (listenedAndLikedAudioIds.Contains(audio.ID) || blacklistedAudioIds.Contains(audio.ID))
            {
                continue;
            }

            double score = 0;
            string reason = "";

            if (artistCounts.TryGetValue(audio.Metadata.Artist, out int artistPlays))
            {
                score += artistPlays * 0.2;
                reason += $"От любимого артиста '{audio.Metadata.Artist}'. ";
            }

            if (genreCounts.TryGetValue(audio.Metadata.Genre, out int genrePlays))
            {
                score += genrePlays * 0.1;
                reason += $"В любимом жанре '{audio.Metadata.Genre}'. ";
            }

            if (score > 0)
            {
                candidateRecommendations.Add(new RecommendedTrack
                {
                    AudioId = audio.ID,
                    Title = audio.Metadata.Title,
                    ArtistName = audio.Metadata.Artist,
                    GenreName = audio.Metadata.Genre,
                    RelevanceScore = score,
                    RecommendationReason = reason.Trim()
                });
            }
        }

        var finalRecommendations = candidateRecommendations
            .OrderByDescending(r => r.RelevanceScore)
            .Take(count)
            .ToList();

        if (finalRecommendations.Count < count)
        {
            var popularSupplement = GetPopularTracks(count - finalRecommendations.Count, "Дополнительно популярные треки.")
                .Where(pt => !finalRecommendations.Any(fr => fr.AudioId == pt.AudioId) && !listenedAndLikedAudioIds.Contains(pt.AudioId) && !blacklistedAudioIds.Contains(pt.AudioId))
                .ToList();
            finalRecommendations.AddRange(popularSupplement);
        }

        return finalRecommendations;
    }

    private List<RecommendedTrack> GetPopularTracks(int count, string reason)
    {
        var allListenedTracks = _allUsers.SelectMany(u => u.LastListened).ToList();

        var popularAudioIds = allListenedTracks
            .GroupBy(id => id)
            .OrderByDescending(g => g.Count())
            .Select(g => g.Key)
            .ToList();

        var popularRecommendations = new List<RecommendedTrack>();
        foreach (var audioId in popularAudioIds)
        {
            var audio = _allAudios.FirstOrDefault(a => a.ID == audioId);
            if (audio != null)
            {
                popularRecommendations.Add(new RecommendedTrack
                {
                    AudioId = audio.ID,
                    Title = audio.Metadata.Title,
                    ArtistName = audio.Metadata.Artist,
                    GenreName = audio.Metadata.Genre,
                    RelevanceScore = 0.5,
                    RecommendationReason = reason
                });
                if (popularRecommendations.Count >= count) break;
            }
        }
        return popularRecommendations;
    }
    public static List<MusicForMe.AudioManagement.Audio> LoadAudiosFromJson(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Ошибка: Файл не найден по пути: {filePath}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }

        try
        {
            string jsonString = File.ReadAllText(filePath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var audios = JsonSerializer.Deserialize<List<MusicForMe.AudioManagement.Audio>>(jsonString, options);
            return audios ?? new List<MusicForMe.AudioManagement.Audio>();
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Ошибка десериализации audios.json: {ex.Message}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Произошла непредвиденная ошибка при загрузке JSON: {ex.Message}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }
    }
}

public class Program
{
    public static List<MusicForMe.AudioManagement.Audio> LoadAudiosFromJson(string filePath)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"Ошибка: Файл не найден по пути: {filePath}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }

        try
        {
            string jsonString = File.ReadAllText(filePath);
            var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            var audios = JsonSerializer.Deserialize<List<MusicForMe.AudioManagement.Audio>>(jsonString, options);
            return audios ?? new List<MusicForMe.AudioManagement.Audio>();
        }
        catch (JsonException ex)
        {
            Console.WriteLine($"Ошибка десериализации audios.json: {ex.Message}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Произошла непредвиденная ошибка при загрузке JSON: {ex.Message}");
            return new List<MusicForMe.AudioManagement.Audio>();
        }
    }
    public static void Main(string[] args)
        {
            string audiosFilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "C:\\Users\\kaeka\\source\\repos\\ConsoleApp3\\ConsoleApp3\\audios.json");

            List<MusicForMe.AudioManagement.Audio> audios = LoadAudiosFromJson(audiosFilePath);

            if (audios.Count == 0)
            {
                Console.WriteLine("Не удалось загрузить аудиозаписи. Проверьте файл audios.json и его путь.");
                return; 
            }
            else
            {
                Console.WriteLine($"Загружено {audios.Count} аудиозаписей из {audiosFilePath}");
            }

        var users = new List<MusicForMe.Accounts.User>
        {
            new MusicForMe.Accounts.User { Id = 1, FirstName = "Иван", LikeList = { 1, 2, 11 }, LastListened = { 1, 2, 7, 11, 5 } },
            new MusicForMe.Accounts.User { Id = 2, FirstName = "Мария", LikeList = { 3, 4 }, LastListened = { 3, 4, 9, 10 }, BlackList = { 1 } },
            new MusicForMe.Accounts.User { Id = 3, FirstName = "Новичок", LastListened = { 1 } }
        };

            var recommender = new SimpleMusicRecommender(audios, users);

            Console.WriteLine("\n--- Рекомендации для Пользователя 1 (Иван - много Pop и Artist A) ---");
            var recs1 = recommender.GetSimpleRecommendations(1);
            foreach (var rec in recs1)
            {
                Console.WriteLine($"  - {rec.Title} by {rec.ArtistName} ({rec.GenreName}) [Score: {rec.RelevanceScore:F2}] - {rec.RecommendationReason}");
            }
            Console.WriteLine();

            Console.WriteLine("--- Рекомендации для Пользователя 2 (Мария - много Rock и Artist B, заблокировала Song 1) ---");
            var recs2 = recommender.GetSimpleRecommendations(2);
            foreach (var rec in recs2)
            {
                Console.WriteLine($"  - {rec.Title} by {rec.ArtistName} ({rec.GenreName}) [Score: {rec.RelevanceScore:F2}] - {rec.RecommendationReason}");
            }
            Console.WriteLine();

            Console.WriteLine("--- Рекомендации для Пользователя 3 (Новичок - холодный старт) ---");
            var recs3 = recommender.GetSimpleRecommendations(3);
            foreach (var rec in recs3)
            {
                Console.WriteLine($"  - {rec.Title} by {rec.ArtistName} ({rec.GenreName}) [Score: {rec.RelevanceScore:F2}] - {rec.RecommendationReason}");
            }
        
    }
}