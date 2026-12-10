using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;
using AF.Backend.Data;
using AF.Shared.Dtos;
using AF.Shared.Enums;
using AF.Shared.Localization;
using AF.Shared.Math;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AF.Backend.Services
{
    public static class BackendJsonOptions
    {
        public static readonly JsonSerializerOptions Default = CreateDefault();

        private static JsonSerializerOptions CreateDefault()
        {
            var opts = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            };
            opts.Converters.Add(new JsonStringEnumConverter());
            return opts;
        }
    }

    public static class RequestLanguageHelper
    {
        public static GameLanguage Resolve(HttpRequest request)
        {
            if (request == null)
            {
                return GameLanguage.Vietnamese;
            }

            if (request.Query.TryGetValue("lang", out var queryLang))
            {
                var raw = queryLang.ToString().Trim();
                if (raw.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                {
                    return GameLanguage.English;
                }

                if (raw.StartsWith("vi", StringComparison.OrdinalIgnoreCase))
                {
                    return GameLanguage.Vietnamese;
                }
            }

            var accept = request.Headers.AcceptLanguage.ToString();
            if (!string.IsNullOrWhiteSpace(accept))
            {
                var firstToken = accept.Split(',')[0].Split(';')[0].Trim();
                if (firstToken.StartsWith("en", StringComparison.OrdinalIgnoreCase))
                {
                    return GameLanguage.English;
                }
            }

            return GameLanguage.Vietnamese;
        }
    }

    public sealed class ServiceResult<T>
    {
        public int StatusCode { get; private set; }
        public T Value { get; private set; }
        public ApiErrorDto Error { get; private set; }
        public bool IsSuccess => StatusCode >= 200 && StatusCode < 300;

        public static ServiceResult<T> Ok(T value) => new() { StatusCode = StatusCodes.Status200OK, Value = value };
        public static ServiceResult<T> Created(T value) => new() { StatusCode = StatusCodes.Status201Created, Value = value };
        public static ServiceResult<T> Fail(int statusCode, string code, string message) =>
            new() { StatusCode = statusCode, Error = new ApiErrorDto { Code = code, Message = message } };

        public IActionResult ToActionResult(HttpRequest request = null)
        {
            if (IsSuccess)
            {
                return new ObjectResult(Value) { StatusCode = StatusCode };
            }

            if (Error != null)
            {
                var lang = RequestLanguageHelper.Resolve(request);
                var localized = LocalizationTable.GetErrorMessage(Error.Code, lang, Error.Message);
                return new ObjectResult(new ApiErrorDto
                {
                    Code = Error.Code,
                    Message = localized
                })
                {
                    StatusCode = StatusCode
                };
            }

            return new ObjectResult(Error) { StatusCode = StatusCode };
        }
    }

    public static class DateTimeUtcHelper
    {
        public static DateTime EnsureUtc(DateTime dt) =>
            dt.Kind == DateTimeKind.Utc ? dt : DateTime.SpecifyKind(dt, DateTimeKind.Utc);

        public static DateTime? EnsureUtc(DateTime? dt) =>
            dt.HasValue ? EnsureUtc(dt.Value) : null;
    }

    public static class ClaimsExtensions
    {
        public static Guid GetPlayerId(this ClaimsPrincipal user)
        {
            var raw = user?.FindFirstValue(ClaimTypes.NameIdentifier) ?? user?.FindFirstValue("sub");
            return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
        }
    }

    public class JwtTokenService
    {
        private readonly IConfiguration _config;
        private readonly TimeProvider _timeProvider;

        public JwtTokenService(IConfiguration config, TimeProvider timeProvider)
        {
            _config = config;
            _timeProvider = timeProvider;
        }

        public (string Token, DateTime ExpiresAtUtc) GenerateToken(PlayerEntity player)
        {
            var secret = _config["Jwt:Secret"] ?? "AF_Dev_SuperSecretKey_ChangeMe_Minimum32Chars!";
            var issuer = _config["Jwt:Issuer"] ?? "AF.Backend";
            var audience = _config["Jwt:Audience"] ?? "AF.Client";

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var now = _timeProvider.GetUtcNow().UtcDateTime;
            var expires = now.AddHours(24);

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, player.Id.ToString()),
                new Claim(ClaimTypes.NameIdentifier, player.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, player.Username),
                new Claim("displayName", player.DisplayName)
            };

            var token = new JwtSecurityToken(
                issuer: issuer,
                audience: audience,
                claims: claims,
                notBefore: now,
                expires: expires,
                signingCredentials: creds);

            return (new JwtSecurityTokenHandler().WriteToken(token), DateTimeUtcHelper.EnsureUtc(expires));
        }
    }

    public static class DbInventoryHelper
    {
        public static bool CanAddItem(List<InventoryStackEntity> stacks, string itemId, int quantity)
        {
            if (quantity <= 0) return false;
            var existing = stacks.FirstOrDefault(s => s.ItemId == itemId);
            return existing == null || (long)existing.Quantity + quantity <= int.MaxValue;
        }

        public static void AddItem(AFDbContext db, List<InventoryStackEntity> stacks, Guid playerId, string itemId, int quantity)
        {
            if (quantity <= 0) return;

            var existing = stacks.FirstOrDefault(s => s.ItemId == itemId);
            if (existing != null)
            {
                long nextQty = (long)existing.Quantity + quantity;
                if (nextQty > int.MaxValue)
                {
                    throw new InvalidOperationException($"Inventory stack overflow for item '{itemId}'.");
                }
                existing.Quantity = (int)nextQty;
            }
            else
            {
                var created = new InventoryStackEntity
                {
                    PlayerId = playerId,
                    ItemId = itemId,
                    Quantity = quantity
                };
                stacks.Add(created);
                db.InventoryStacks.Add(created);
            }
        }

        public static bool TryConsumeItem(List<InventoryStackEntity> stacks, string itemId, int quantity)
        {
            if (quantity <= 0) return false;

            var existing = stacks.FirstOrDefault(s => s.ItemId == itemId);
            if (existing == null || existing.Quantity < quantity)
            {
                return false;
            }

            existing.Quantity -= quantity;
            return true;
        }

        public static bool TryConsumeItemOrQualityVariant(List<InventoryStackEntity> stacks, string itemId, int quantity)
        {
            if (quantity <= 0 || string.IsNullOrEmpty(itemId)) return false;

            if (TryConsumeItem(stacks, itemId, quantity))
            {
                return true;
            }

            if (!AF.Shared.Catalog.GameCatalog.Items.TryGetValue(itemId, out var def) ||
                def.Category != ItemCategory.Crop ||
                def.CropQuality != CropQuality.Normal)
            {
                return false;
            }

            string normalId = itemId;
            string silverId = itemId + "_silver";
            string goldId = itemId + "_gold";

            int totalAvailable = GetItemQuantity(stacks, normalId) + GetItemQuantity(stacks, silverId) + GetItemQuantity(stacks, goldId);
            if (totalAvailable < quantity)
            {
                return false;
            }

            int remaining = quantity;
            foreach (var candidateId in new[] { normalId, silverId, goldId })
            {
                if (remaining <= 0) break;
                var stack = stacks.FirstOrDefault(s => s.ItemId == candidateId);
                if (stack != null && stack.Quantity > 0)
                {
                    int take = Math.Min(remaining, stack.Quantity);
                    stack.Quantity -= take;
                    remaining -= take;
                }
            }

            return remaining == 0;
        }

        public static int GetItemQuantity(List<InventoryStackEntity> stacks, string itemId)
        {
            var stack = stacks.FirstOrDefault(s => s.ItemId == itemId);
            return stack?.Quantity ?? 0;
        }

        public static void AddProfessionXp(PlayerProfessionEntity profession, long xpDelta)
        {
            if (profession == null || xpDelta <= 0) return;
            long nextXp = (long)profession.Xp + xpDelta;
            profession.Xp = nextXp >= int.MaxValue ? int.MaxValue : (int)nextXp;
            profession.Level = ProfessionMath.GetLevelFromXp(profession.Xp);
        }

        public static Task<PlayerEntity> LockPlayerAsync(
            AFDbContext db,
            Guid playerId,
            CancellationToken ct)
        {
            return db.Players
                .FromSqlInterpolated($"SELECT *, xmin FROM \"Players\" WHERE \"Id\" = {playerId} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
        }

        public static async Task<List<PlayerEntity>> LockPlayersInOrderAsync(
            AFDbContext db,
            IEnumerable<Guid> playerIds,
            CancellationToken ct)
        {
            var orderedIds = playerIds.Distinct().OrderBy(id => id).ToList();
            var result = new List<PlayerEntity>(orderedIds.Count);
            foreach (var id in orderedIds)
            {
                var player = await LockPlayerAsync(db, id, ct);
                if (player != null)
                {
                    result.Add(player);
                }
            }

            return result;
        }
    }
}
