using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Semestrovay.Framework.Controllers;
using Semestrovay.Framework.Results;
using Semestrovay.Framework.Templating;
using Semestrovay.Models;
using Semestrovay.ORM;
using Semestrovay.Services;

namespace Semestrovay.Controllers;

public abstract class WikiControllerBase : BaseController
{
    protected readonly WikiRepository? _repo;
    // Для публичного размещения задайте SESSION_SECRET через переменные окружения.
    protected static readonly string SessionSecret = Environment.GetEnvironmentVariable("SESSION_SECRET")
        ?? "YesDarkLord.Session.Signing.Key.2026.ChangeBeforePublicHosting";

    private const string HeaderTemplate = """
        <header class="topbar">
          <a class="brand" href="/YesDarkLord/"><span class="brand-mark">☠</span><span><strong>ДА, ТЁМНЫЙ ВЛАСТЕЛИН!</strong><small>ВИКИПЕДИЯ ИГРЫ</small></span></a>
          {{#if ShowNavigation}}
          <nav class="top-nav">
            {{#each Links}}<a href="{{Url}}" data-auth-link="{{AuthLink}}"{{#if Hidden}} hidden{{/if}}>{{Text}}</a>{{/each}}
          </nav>
          {{/if}}
        </header>
        """;

    private static readonly string Header = TemplateEngine.Render(HeaderTemplate, new
    {
        ShowNavigation = true,
        Links = new[]
        {
            new { Url = "/YesDarkLord/", Text = "Главная", AuthLink = "", Hidden = false },
            new { Url = "/YesDarkLord/rules.html", Text = "Правила", AuthLink = "", Hidden = false },
            new { Url = "/Wiki/SearchPage", Text = "Карты", AuthLink = "", Hidden = false },
            new { Url = "/Wiki/Favorites", Text = "Избранное", AuthLink = "", Hidden = false },
            new { Url = "/Wiki/Profile", Text = "Профиль", AuthLink = "profile", Hidden = true },
            new { Url = "/Wiki/LoginPage", Text = "Войти", AuthLink = "login", Hidden = false },
            new { Url = "/Wiki/RegisterPage", Text = "Регистрация", AuthLink = "register", Hidden = false }
        }
    });

    protected WikiControllerBase(IOrmContext? orm)
    {
        if (orm != null) _repo = new WikiRepository(orm);
    }

    protected static string E(string? value) => WebUtility.HtmlEncode(value ?? "");

    protected static string Layout(string title, string body, string bodyClass = "", string mainClass = "subpage admin-dashboard")
    {
        const string layoutTemplate = """
            <!doctype html>
            <html lang="ru">
            <head>
              <meta charset="utf-8">
              <meta name="viewport" content="width=device-width, initial-scale=1">
              <title>{{Title}} — Да, Тёмный Властелин!</title>
              <link rel="icon" type="image/png" href="/YesDarkLord/favicon.png">
              <link rel="stylesheet" href="/YesDarkLord/style.css?v=2">
              <script src="/YesDarkLord/admin.js?v=2" defer></script>
              <script src="/YesDarkLord/session-nav.js?v=3" defer></script>
            </head>
            <body{{#if HasBodyClass}} class="{{BodyClass}}"{{/if}}>
            {{{Header}}}
            <main class="{{MainClass}}">
              {{{Body}}}
            </main>
            <footer class="footer"><span>ДА, ТЁМНЫЙ ВЛАСТЕЛИН!</span><span>ООО Тургенев Григорий</span></footer>
            </body>
            </html>
            """;

        return TemplateEngine.Render(layoutTemplate, new
        {
            Title = title,
            Body = body,
            BodyClass = bodyClass,
            MainClass = mainClass,
            HasBodyClass = !string.IsNullOrWhiteSpace(bodyClass),
            Header
        });
    }

    protected static string SessionValue(int userId)
    {
        string payload = userId.ToString(CultureInfo.InvariantCulture);
        byte[] signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(SessionSecret), Encoding.UTF8.GetBytes(payload));
        return payload + "." + Convert.ToHexString(signature);
    }

    protected int? ReadSessionUserId()
    {
        string? value = Context.Request.Cookies["wikiUser"]?.Value;
        if (string.IsNullOrWhiteSpace(value))
        {
            string? rawCookie = Context.Request.Headers["Cookie"];
            string? pair = rawCookie?.Split(';').Select(x => x.Trim())
                .FirstOrDefault(x => x.StartsWith("wikiUser=", StringComparison.OrdinalIgnoreCase));
            if (pair != null) value = pair.Substring("wikiUser=".Length);
        }

        if (string.IsNullOrWhiteSpace(value)) return null;
        string[] parts = value.Split('.', 2);
        if (parts.Length != 2 || !int.TryParse(parts[0], out int userId) || userId < 1) return null;
        try
        {
            byte[] supplied = Convert.FromHexString(parts[1]);
            byte[] expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(SessionSecret), Encoding.UTF8.GetBytes(parts[0]));
            return CryptographicOperations.FixedTimeEquals(supplied, expected) ? userId : null;
        }
        catch { return null; }
    }

    protected async Task<User?> CurrentUserAsync()
    {
        if (_repo == null) return null;
        int? userId = ReadSessionUserId();
        if (userId == null) return null;
        return (await _repo.Users()).FirstOrDefault(x => x.Id == userId.Value);
    }

    protected async Task<bool> IsAdminAsync() => (await CurrentUserAsync())?.Role == "Admin";

    protected void SetUserCookie(int userId)
    {
        string value = SessionValue(userId);
        Context.Response.AppendHeader("Set-Cookie", $"wikiUser={value}; Path=/; HttpOnly; SameSite=Lax; Max-Age=604800");
    }

    protected void ClearUserCookie()
    {
        Context.Response.AppendHeader("Set-Cookie", "wikiUser=; Path=/; HttpOnly; SameSite=Lax; Expires=Thu, 01 Jan 1970 00:00:00 GMT; Max-Age=0");
    }

    protected IHttpResult DatabaseRequired() => Html(Layout("База данных недоступна", "<section class='admin-section'><h1>База данных недоступна</h1><p>Проверьте настройки PostgreSQL и параметр UseDatabase в settings.json.</p></section>"), 503);

    protected IHttpResult AdminRequired() => Html(Layout("Доступ запрещён", "<section class='login-panel'><div class='login-mark'>☠</div><h1>Требуются права администратора</h1><p>Войдите под учётной записью администратора.</p><a class='button button-dark' href='/Wiki/LoginPage'>Перейти ко входу</a></section>"), 403);

    protected IHttpResult Saved(string message, string section) => Html(Layout("Изменения сохранены", $"<section class='logout-card'><div class='auth-emblem'>✓</div><h1>{E(message)}</h1><p>Изменения сохранены в базе данных.</p><a class='button button-dark' href='/Wiki/Admin#{section}'>Вернуться к управлению</a></section>"));

    protected static string FavoriteCardMarkup(GameCard card)
    {
        string image = !string.IsNullOrWhiteSpace(card.ImagePath) && ValidImagePath(card.ImagePath) ? "/YesDarkLord/" + card.ImagePath.Replace('\\', '/') : "";
        string action = $"<form method='post' action='/Wiki/ToggleFavorite' data-confirm='Убрать карточку из избранного?'><input type='hidden' name='cardId' value='{card.Id}'><button class='favorite-button is-favorite' type='submit'>Убрать из избранного</button></form>";
        return $"<article class='gallery-card'><div class='gallery-card-image'>{(image.Length > 0 ? $"<img loading='lazy' decoding='async' src='{E(image)}' alt='{E(card.Name)}'>" : "<span>Изображение не добавлено</span>")}</div><span>{E(card.Name)}</span><small>{E(card.Type)}</small><p>{E(card.Description)}</p>{action}</article>";
    }

    protected static string CardMarkup(GameCard card, bool loggedIn, bool isFavorite = false)
    {
        string image = !string.IsNullOrWhiteSpace(card.ImagePath) && ValidImagePath(card.ImagePath) ? "/YesDarkLord/" + card.ImagePath.Replace('\\', '/') : "";
        string action = !loggedIn
            ? "<small><a href='/Wiki/LoginPage'>Войдите, чтобы добавить в избранное</a></small>"
            : $"<form method='post' action='/Wiki/ToggleFavorite'><input type='hidden' name='cardId' value='{card.Id}'><button class='favorite-button{(isFavorite ? " is-favorite" : "")}' type='submit'>{(isFavorite ? "Убрать из избранного" : "Добавить в избранное")}</button></form>";
        return $"<article class='gallery-card'><div class='gallery-card-image'>{(image.Length > 0 ? $"<img loading='lazy' decoding='async' src='{E(image)}' alt='{E(card.Name)}'>" : "<span>Изображение не добавлено</span>")}</div><span>{E(card.Name)}</span><small>{E(card.Type)}</small><p>{E(card.Description)}</p>{action}</article>";
    }

    protected static bool ValidImagePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return true;
        string normalized = path.Replace('\\', '/');
        return normalized.StartsWith("cards/", StringComparison.OrdinalIgnoreCase)
            && !normalized.Contains("..", StringComparison.Ordinal)
            && Regex.IsMatch(normalized, @"^cards/[A-Za-z0-9_-]+\.(jpg|jpeg|png|webp)$", RegexOptions.IgnoreCase);
    }
}
