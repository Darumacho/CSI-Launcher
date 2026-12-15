using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;

namespace GameLauncher
{
    class ApiException : Exception
    {
        public HttpStatusCode StatusCode { get; }
        public ApiException(HttpStatusCode statusCode, string message) : base(message)
        {
            StatusCode = statusCode;
        }
    }

    static class ApiService
    {
        private static readonly HttpClient _http = new();
        private const string BaseUrl = "https://csi-world.xyz/api";

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            NumberHandling = System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString
        };

        private static string ExtractErrorMessage(string json, HttpStatusCode statusCode)
        {
            string message = null;
            try { message = JsonSerializer.Deserialize<ErrorResponse>(json, _jsonOptions)?.Error; }
            catch { /* réponse d'erreur non-JSON */ }
            return string.IsNullOrEmpty(message) ? $"Erreur serveur ({(int)statusCode})." : message;
        }

        private static void EnsureSuccess(HttpResponseMessage response, string json)
        {
            if (!response.IsSuccessStatusCode)
                throw new ApiException(response.StatusCode, ExtractErrorMessage(json, response.StatusCode));
        }

        private static HttpRequestMessage AuthenticatedRequest(HttpMethod method, string token, string url, HttpContent content = null)
        {
            var request = new HttpRequestMessage(method, url) { Content = content };
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            return request;
        }

        private static async Task<T> GetAsync<T>(string url)
        {
            var response = await _http.GetAsync(url);
            string json = await response.Content.ReadAsStringAsync();
            EnsureSuccess(response, json);
            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }

        private static async Task<T> GetAuthenticatedAsync<T>(string token, string url)
        {
            var response = await _http.SendAsync(AuthenticatedRequest(HttpMethod.Get, token, url));
            string json = await response.Content.ReadAsStringAsync();
            EnsureSuccess(response, json);
            return JsonSerializer.Deserialize<T>(json, _jsonOptions);
        }

        private static async Task SendAuthenticatedAsync(HttpMethod method, string token, string url, HttpContent content = null)
        {
            var response = await _http.SendAsync(AuthenticatedRequest(method, token, url, content));
            string json = await response.Content.ReadAsStringAsync();
            EnsureSuccess(response, json);
        }

        private static async Task<TResult> PostAsync<TResult>(string url, object body)
        {
            var response = await _http.PostAsJsonAsync(url, body);
            string json = await response.Content.ReadAsStringAsync();
            EnsureSuccess(response, json);
            return JsonSerializer.Deserialize<TResult>(json, _jsonOptions);
        }

        public static Task<List<Skill>>     GetSkillsAsync()          => GetAsync<List<Skill>>($"{BaseUrl}/skills");
        public static Task<Skill>           GetSkillAsync(int id)      => GetAsync<Skill>($"{BaseUrl}/skills/{id}");

        public static Task<List<Item>>      GetItemsAsync()            => GetAsync<List<Item>>($"{BaseUrl}/items");
        public static Task<Item>            GetItemAsync(int id)       => GetAsync<Item>($"{BaseUrl}/items/{id}");

        public static Task<List<Weapon>>    GetWeaponsAsync()          => GetAsync<List<Weapon>>($"{BaseUrl}/weapons");
        public static Task<Weapon>          GetWeaponAsync(int id)     => GetAsync<Weapon>($"{BaseUrl}/weapons/{id}");

        public static Task<List<Armor>>     GetArmorsAsync()           => GetAsync<List<Armor>>($"{BaseUrl}/armors");
        public static Task<Armor>           GetArmorAsync(int id)      => GetAsync<Armor>($"{BaseUrl}/armors/{id}");

        public static Task<List<Character>> GetCharactersAsync()       => GetAsync<List<Character>>($"{BaseUrl}/characters");
        public static Task<Character>       GetCharacterAsync(int id)  => GetAsync<Character>($"{BaseUrl}/characters/{id}");

        public static Task<List<Enemy>>     GetEnemiesAsync()          => GetAsync<List<Enemy>>($"{BaseUrl}/enemies");
        public static Task<Enemy>           GetEnemyAsync(int id)      => GetAsync<Enemy>($"{BaseUrl}/enemies/{id}");

        public static Task<List<Status>>    GetStatusesAsync()         => GetAsync<List<Status>>($"{BaseUrl}/statuses");
        public static Task<Status>          GetStatusAsync(int id)     => GetAsync<Status>($"{BaseUrl}/statuses/{id}");

        public static Task<List<Element>>      GetElementsAsync()          => GetAsync<List<Element>>($"{BaseUrl}/elements");

        public static Task<List<WeaponType>>    GetWeaponTypesAsync()       => GetAsync<List<WeaponType>>($"{BaseUrl}/weapon-types");
        public static Task<List<ArmorType>>     GetArmorTypesAsync()        => GetAsync<List<ArmorType>>($"{BaseUrl}/armor-types");
        public static Task<List<CharacterRole>> GetCharacterRolesAsync()    => GetAsync<List<CharacterRole>>($"{BaseUrl}/character-roles");

        public static Task<RandomIcon>      GetRandomIconAsync(int? gameId = null)
            => GetAsync<RandomIcon>(gameId.HasValue ? $"{BaseUrl}/icons/random?gameId={gameId}" : $"{BaseUrl}/icons/random");

        public static Task<PlayerResponse>  LoginAsync(string username, string password)
            => PostAsync<PlayerResponse>($"{BaseUrl}/player/login", new { username, password });

        public static Task<PlayerResponse>  RegisterAsync(string username, string password)
            => PostAsync<PlayerResponse>($"{BaseUrl}/player/register", new { username, password });

        public static Task<PlayerProfile>  GetPlayerAsync(string username)
            => GetAsync<PlayerProfile>($"{BaseUrl}/player/{username}");

        public static Task<List<AchievementCatalogEntry>> GetAchievementsCatalogAsync(int gameId)
            => GetAsync<List<AchievementCatalogEntry>>($"{BaseUrl}/achievements?gameId={gameId}");

        public static Task<List<Badge>> GetMyBadgesAsync(string token)
            => GetAuthenticatedAsync<List<Badge>>(token, $"{BaseUrl}/player/me/badges");

        public static Task<List<PlayerCharacter>> GetMyCharactersAsync(string token)
            => GetAuthenticatedAsync<List<PlayerCharacter>>(token, $"{BaseUrl}/player/me/characters");

        public static Task<CharacterDetail> GetMyCharacterDetailAsync(string token, int id)
            => GetAuthenticatedAsync<CharacterDetail>(token, $"{BaseUrl}/player/me/characters/{id}");

        public static Task<InventoryResponse> GetMyInventoryAsync(string token)
            => GetAuthenticatedAsync<InventoryResponse>(token, $"{BaseUrl}/player/me/inventory");

        public static Task<NotificationsResponse> GetMyNotificationsAsync(string token)
            => GetAuthenticatedAsync<NotificationsResponse>(token, $"{BaseUrl}/player/me/notifications");

        public static Task MarkNotificationsReadAsync(string token)
            => SendAuthenticatedAsync(HttpMethod.Post, token, $"{BaseUrl}/player/me/notifications/read-all");

        public static Task<List<ConversationPreview>> GetMyMessagesAsync(string token)
            => GetAuthenticatedAsync<List<ConversationPreview>>(token, $"{BaseUrl}/player/me/messages");

        public static Task<List<PlayerSearchResult>> SearchPlayersAsync(string token, string query)
            => GetAuthenticatedAsync<List<PlayerSearchResult>>(token, $"{BaseUrl}/players/search?q={Uri.EscapeDataString(query)}");

        public static Task<ConversationHistory> GetConversationAsync(string token, int otherId)
            => GetAuthenticatedAsync<ConversationHistory>(token, $"{BaseUrl}/player/me/messages/{otherId}");

        public static Task SendMessageAsync(string token, int otherId, string content)
            => SendAuthenticatedAsync(HttpMethod.Post, token, $"{BaseUrl}/player/me/messages/{otherId}", JsonContent.Create(new { content }));

        public static Task<VaultResponse> GetMyVaultAsync(string token)
            => GetAuthenticatedAsync<VaultResponse>(token, $"{BaseUrl}/player/me/vault");

        public static Task<BankResponse> GetMyBankAsync(string token)
            => GetAuthenticatedAsync<BankResponse>(token, $"{BaseUrl}/player/me/bank");

        public static Task<PlayerProfile> GetMyProfileAsync(string token)
            => GetAuthenticatedAsync<PlayerProfile>(token, $"{BaseUrl}/player/me");

        public static Task<SubscriptionInfo> GetMySubscriptionAsync(string token)
            => GetAuthenticatedAsync<SubscriptionInfo>(token, $"{BaseUrl}/player/me/subscription");

        public static Task<UnlockAchievementResponse> UnlockAchievementAsync(string token, int gameId, int achievementId)
            => PostAsync<UnlockAchievementResponse>($"{BaseUrl}/achievements/unlock", new { token, gameId, achievementId });

        public static Task<CloudSavesResponse> GetCloudSavesAsync(string token)
            => GetAuthenticatedAsync<CloudSavesResponse>(token, $"{BaseUrl}/cloud-saves");

        public static async Task UploadCloudSaveAsync(string token, string filePath, string gameSlug, string label)
        {
            using var content = new MultipartFormDataContent();
            var fileBytes = await File.ReadAllBytesAsync(filePath);
            var fileContent = new ByteArrayContent(fileBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
            content.Add(fileContent, "file", Path.GetFileName(filePath));
            content.Add(new StringContent(gameSlug), "gameSlug");
            if (!string.IsNullOrEmpty(label))
                content.Add(new StringContent(label), "label");

            await SendAuthenticatedAsync(HttpMethod.Post, token, $"{BaseUrl}/cloud-saves/upload", content);
        }

        public static async Task<byte[]> DownloadCloudSaveAsync(string token, int id)
        {
            var response = await _http.SendAsync(AuthenticatedRequest(HttpMethod.Get, token, $"{BaseUrl}/cloud-saves/{id}/download"));
            if (!response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync();
                throw new ApiException(response.StatusCode, ExtractErrorMessage(json, response.StatusCode));
            }
            return await response.Content.ReadAsByteArrayAsync();
        }

        public static Task DeleteCloudSaveAsync(string token, int id)
            => SendAuthenticatedAsync(HttpMethod.Delete, token, $"{BaseUrl}/cloud-saves/{id}");
    }
}
