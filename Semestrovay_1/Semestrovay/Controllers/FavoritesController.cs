using System.Globalization;
using System.Net;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Semestrovay.Framework.Attributes;
using Semestrovay.Framework.Controllers;
using Semestrovay.Framework.Results;
using Semestrovay.Models;
using Semestrovay.ORM;
using Semestrovay.Services;

namespace Semestrovay.Controllers;

[Controller("Wiki")]
public sealed class FavoritesController : WikiControllerBase
{
    public FavoritesController(IOrmContext? orm) : base(orm) { }

    [Get]
    public async Task<IHttpResult> Favorites()
    {
        if (_repo == null) return DatabaseRequired();
        var user = await CurrentUserAsync();
        if (user == null) return Html(Layout("Избранное", "<section class='auth-card'><h1>Войдите, чтобы пользоваться избранным</h1><a class='button button-dark' href='/Wiki/LoginPage'>Войти</a></section>"));
        var favoriteRows = (await _repo.Favorites()).Where(x => x.UserId == user.Id).ToList();
        var cards = (await _repo.Cards()).Where(card => favoriteRows.Any(f => f.GameCardId == card.Id)).ToList();
        string html = string.Join("", cards.Select(FavoriteCardMarkup));
        string body = $"<p class='eyebrow'>ЛИЧНАЯ КОЛЛЕКЦИЯ</p><h1>Избранные карточки</h1><p class='intro'>Здесь собраны карточки, которые вы сохранили.</p><div class='gallery-grid'>{(html.Length == 0 ? "<p>Пока ничего нет. Добавьте карточки в избранное из галереи.</p>" : html)}</div><a class='button button-outline-dark' href='/Wiki/SearchPage'>Вернуться в галерею</a>";
        return Html(Layout("Избранное", body));
    }

    [Post]
    public async Task<IHttpResult> ToggleFavorite(int cardId)
    {
        if (_repo == null) return DatabaseRequired();
        var user = await CurrentUserAsync();
        if (user == null) return Html(Layout("Нужен аккаунт", "<section class='auth-card'><h1>Войдите, чтобы сохранять карточки</h1><a class='button button-dark' href='/Wiki/LoginPage'>Войти</a></section>"));
        if (!(await _repo.Cards()).Any(x => x.Id == cardId)) return Html(Layout("Карточка не найдена", "<p>Такой карточки нет.</p><a href='/Wiki/SearchPage'>В галерею</a>"), 404);
        var existing = (await _repo.Favorites()).FirstOrDefault(x => x.UserId == user.Id && x.GameCardId == cardId);
        if (existing == null)
            await _repo.AddFavorite(new Favorite { UserId = user.Id, GameCardId = cardId, CreatedAt = DateTime.UtcNow });
        else
            await _repo.DeleteFavorite(existing.Id);
        // После добавления/удаления остаёмся на странице, с которой отправили форму.
        // Referer принимается только с того же хоста и порта, чтобы исключить open redirect.
        string destination = "/Wiki/SearchPage";
        string? referer = Context.Request.Headers["Referer"];
        if (Uri.TryCreate(referer, UriKind.Absolute, out var refererUri)
            && Context.Request.Url is Uri requestUri
            && string.Equals(refererUri.Host, requestUri.Host, StringComparison.OrdinalIgnoreCase)
            && refererUri.Port == requestUri.Port
            && (refererUri.AbsolutePath.StartsWith("/Wiki/", StringComparison.OrdinalIgnoreCase)
                || refererUri.AbsolutePath.StartsWith("/YesDarkLord/", StringComparison.OrdinalIgnoreCase)))
        {
            destination = refererUri.PathAndQuery;
        }

        return new RedirectResult(destination);
    }
}
