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
public sealed class CardsController : WikiControllerBase
{
    public CardsController(IOrmContext? orm) : base(orm) { }

    [Get]
    public async Task<IHttpResult> HomePreview()
    {
        if (_repo == null)
            return new JsonResult(new { success = false, message = "База данных недоступна.", cards = Array.Empty<object>() }, 503);

        try
        {
            var cards = (await _repo.Cards())
                .OrderBy(card => card.Id)
                .Take(4)
                .Select(card => new
                {
                    id = card.Id,
                    name = card.Name,
                    type = card.Type,
                    imagePath = ValidImagePath(card.ImagePath) ? card.ImagePath.Replace('\\', '/') : ""
                })
                .ToArray();

            return new JsonResult(new { success = true, cards });
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ОШИБКА ГЛАВНОЙ СТРАНИЦЫ] Не удалось загрузить карточки: {ex}");
            return new JsonResult(new { success = false, message = "Не удалось загрузить карточки из базы данных.", cards = Array.Empty<object>() }, 500);
        }
    }

    [Get]
    public async Task<IHttpResult> SearchPage(string query = "", string type = "")
    {
        if (_repo == null) return DatabaseRequired();
        var cards = (await _repo.Cards()).ToList();
        var user = await CurrentUserAsync();
        var favoriteIds = user == null ? new HashSet<int>() : (await _repo.Favorites()).Where(x => x.UserId == user.Id).Select(x => x.GameCardId).ToHashSet();
        string nameFilter = query.Trim();
        string typeFilter = type.Trim();
        IEnumerable<GameCard> filtered = cards.Where(card =>
            (string.IsNullOrWhiteSpace(nameFilter)
                || card.Name.Contains(nameFilter, StringComparison.OrdinalIgnoreCase)
                || card.Id.ToString().Contains(nameFilter, StringComparison.OrdinalIgnoreCase))
            && (string.IsNullOrWhiteSpace(typeFilter)
                || card.Type.Contains(typeFilter, StringComparison.OrdinalIgnoreCase)));
        filtered = filtered.OrderBy(x => x.Id);
        string cardsHtml = string.Join("", filtered.Select(card => CardMarkup(card, user != null, favoriteIds.Contains(card.Id))));
        string body = $"""
            <p class="eyebrow">КОЛОДА ИГРЫ</p><h1>Галерея карт</h1>
            <form class="card-tools" method="get" action="/Wiki/SearchPage">
              <input name="query" type="search" value="{E(query)}" placeholder="Поиск по названию карты" aria-label="Поиск по названию карты">
              <input name="type" type="search" value="{E(type)}" placeholder="Поиск по типу карты" aria-label="Поиск по типу карты">
              <button type="submit">Найти</button>
            </form>
            <div class="gallery-grid">{(cardsHtml.Length == 0 ? "<p>Карточки не найдены.</p>" : cardsHtml)}</div>
            """;
        return Html(Layout("Галерея карт", body));
    }

    [Post]
    public async Task<IHttpResult> EditCard(int id, string name, string type, string description, string imagePath = "")
    {
        bool isAjax = string.Equals(Context.Request.Headers["X-Requested-With"], "XMLHttpRequest", StringComparison.OrdinalIgnoreCase);
        if (_repo == null)
            return isAjax ? new JsonResult(new { success = false, message = "База данных недоступна." }, 503) : DatabaseRequired();
        if (!await IsAdminAsync())
            return isAjax ? new JsonResult(new { success = false, message = "Недостаточно прав. Войдите под администратором." }, 403) : AdminRequired();
        if (id < 1 || name.Trim().Length is < 2 or > 80 || type.Trim().Length is < 2 or > 40 || description.Trim().Length > 500 || !ValidImagePath(imagePath))
            return isAjax
                ? new JsonResult(new { success = false, message = "Проверьте название, тип, описание и путь к изображению." }, 400)
                : Html(Layout("Ошибка", "<p>Проверьте данные карточки и путь к изображению.</p><a href='/Wiki/Admin#cards'>Назад</a>"), 400);

        await _repo.UpdateCard(id, new GameCard { Name = name.Trim(), Type = type.Trim(), Description = description.Trim(), ImagePath = imagePath.Trim() });
        return isAjax
            ? new JsonResult(new { success = true, message = "Изменения сохранены." })
            : Saved("Карточка обновлена", "cards");
    }

    [Post]
    public async Task<IHttpResult> DeleteCard(int id)
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();
        if (id > 0) await _repo.DeleteCard(id);
        return Saved("Карточка удалена", "cards");
    }
}
