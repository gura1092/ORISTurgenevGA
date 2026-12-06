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
public sealed class AdminController : WikiControllerBase
{
    public AdminController(IOrmContext? orm) : base(orm) { }

    [Get]
    public async Task<IHttpResult> Admin()
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();

        try
        {
            var cards = await _repo.Cards();
            var rules = await _repo.Rules();
            var users = await _repo.Users();

            string cardRows = string.Join("", cards.OrderBy(x => x.Id).Select(card => $"""
                <article class="manage-item">
                  <div class="manage-item-heading"><strong>Карточка №{card.Id}</strong><span>{E(card.ImagePath)}</span></div>
                  <form class="manage-form" method="post" action="/Wiki/EditCard" data-ajax-form="card-edit">
                    <input type="hidden" name="id" value="{card.Id}">
                    <label>Название<input name="name" value="{E(card.Name)}" required maxlength="80"></label>
                    <label>Тип<input name="type" value="{E(card.Type)}" required maxlength="40"></label>
                    <label class="wide-field">Описание<textarea name="description" required maxlength="500">{E(card.Description)}</textarea></label>
                    <label class="wide-field">Путь к изображению<input name="imagePath" value="{E(card.ImagePath)}" maxlength="250" placeholder="cards/card_001.jpg"></label>
                    <button class="button button-dark" type="submit">Сохранить изменения</button>
                    <p class="ajax-feedback" aria-live="polite" role="status"></p>
                  </form>
                  <form method="post" action="/Wiki/DeleteCard" class="delete-form" data-confirm="Удалить карточку? Она также исчезнет из избранного пользователей.">
                    <input type="hidden" name="id" value="{card.Id}"><button class="button button-danger" type="submit">Удалить карточку</button>
                  </form>
                </article>
                """));

            string ruleRows = string.Join("", rules.OrderByDescending(x => x.Id).Select(rule => $"""
                <article class="manage-item">
                  <div class="manage-item-heading"><strong>Правило №{rule.Id}</strong></div>
                  <form class="manage-form" method="post" action="/Wiki/EditRule">
                    <input type="hidden" name="id" value="{rule.Id}">
                    <label>Название<input name="title" value="{E(rule.Title)}" required maxlength="100"></label>
                    <label>Категория<input name="category" value="{E(rule.Category)}" required maxlength="50"></label>
                    <label class="wide-field">Текст правила<textarea name="text" required maxlength="1000">{E(rule.Text)}</textarea></label>
                    <button class="button button-dark" type="submit">Сохранить правило</button>
                  </form>
                  <form method="post" action="/Wiki/DeleteRule" class="delete-form" data-confirm="Удалить это правило?">
                    <input type="hidden" name="id" value="{rule.Id}"><button class="button button-danger" type="submit">Удалить</button>
                  </form>
                </article>
                """));

            string userRows = string.Join("", users.OrderBy(x => x.Id).Select(u =>
                $"<article class='manage-item'><div class='manage-item-heading'><strong>{E(u.Login)}</strong><span>{E(u.Role)}</span></div><p>{E(u.Email)} · регистрация: {u.CreatedAt:dd.MM.yyyy}</p></article>"));

            string body = $"""
                <div class="admin-heading"><div><p class="eyebrow">СЛУЖЕБНЫЙ РАЗДЕЛ</p><h1>Управление вики</h1><p>Управление карточками, правилами и зарегистрированными пользователями.</p></div><a class="admin-exit" href="/Wiki/Logout">Выйти</a></div>
                <div class="admin-toolbar"><span>Карточек: <b>{cards.Count}</b> · Правил: <b>{rules.Count}</b> · Пользователей: <b>{users.Count}</b></span><a href="/YesDarkLord/">← Открыть сайт</a></div>
                <section class="admin-section" id="cards"><h2>Карточки игры</h2>
                  <p class="section-hint">Добавляйте изображения, редактируйте названия и описания карточек.</p>
                  <form class="upload-card-form" method="post" action="/Wiki/AdminUploadCard" enctype="multipart/form-data">
                    <label>Изображение карточки<input type="file" name="image" accept="image/jpeg,image/png,image/webp" required></label>
                    <label>Название карточки<input name="name" required minlength="2" maxlength="80" placeholder="Название карточки"></label>
                    <button class="button button-dark" type="submit">Добавить карточку</button>
                  </form>
                  <div class="manage-list">{(cardRows.Length == 0 ? "<p>Карточек пока нет.</p>" : cardRows)}</div>
                </section>
                <section class="admin-section" id="rules"><h2>Правила игры</h2><p class="section-hint">Добавляйте, редактируйте и удаляйте правила.</p>
                  <form class="manage-form create-form" method="post" action="/Wiki/AddRule">
                    <label>Название<input name="title" required maxlength="100"></label><label>Категория<input name="category" required maxlength="50"></label>
                    <label class="wide-field">Текст правила<textarea name="text" required maxlength="1000"></textarea></label><button class="button button-dark" type="submit">Добавить правило</button>
                  </form>
                  <div class="manage-list">{(ruleRows.Length == 0 ? "<p>Правил пока нет.</p>" : ruleRows)}</div>
                </section>
                <section class="admin-section" id="users"><h2>Пользователи</h2><p class="section-hint">Роли назначаются системой. При самостоятельной регистрации пользователь получает роль User.</p>
                  <div class="manage-list">{(userRows.Length == 0 ? "<p>Пользователей пока нет.</p>" : userRows)}</div>
                </section>
                <div class="admin-bottom-links"><a href="/YesDarkLord/">← На главную</a><a href="/Wiki/Logout">Завершить сеанс</a></div>
                """;
            return Html(Layout("Административная панель", body, "admin-page"));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Не удалось открыть административную панель: {ex}");
            return Html(Layout("Ошибка базы данных", "<section class='admin-section'><h1>Не удалось загрузить данные</h1><p>Проверьте, что контейнер PostgreSQL запущен и настройки подключения совпадают.</p><a class='button button-dark' href='/Wiki/Admin'>Повторить</a></section>"), 503);
        }
    }

    // Используется общим JavaScript для обновления навигации на статических страницах.

    [Post]
    public async Task<IHttpResult> AdminUploadCard()
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();
        if (!(Context.Request.ContentType ?? "").StartsWith("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            return Html(Layout("Ошибка загрузки", "<p>Используйте форму добавления карточки.</p><a href='/Wiki/Admin#cards'>Назад</a>"), 415);
        if (Context.Request.ContentLength64 is <= 0 or > 8_000_000)
            return Html(Layout("Ошибка загрузки", "<p>Файл пустой или превышает 8 МБ.</p><a href='/Wiki/Admin#cards'>Назад</a>"), 413);

        string contentType = Context.Request.ContentType!;
        Match boundaryMatch = Regex.Match(contentType, "boundary=(?:\\\"([^\\\"]+)\\\"|([^;]+))", RegexOptions.IgnoreCase);
        if (!boundaryMatch.Success) return Html(Layout("Ошибка загрузки", "<p>Не найден разделитель формы.</p>"), 400);
        string boundary = boundaryMatch.Groups[1].Success ? boundaryMatch.Groups[1].Value : boundaryMatch.Groups[2].Value.Trim();
        using var memory = new MemoryStream();
        await Context.Request.InputStream.CopyToAsync(memory);
        string requestText = Encoding.Latin1.GetString(memory.ToArray());
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        byte[]? imageBytes = null;
        string? extension = null;
        foreach (string rawPart in requestText.Split(new[] { "--" + boundary }, StringSplitOptions.RemoveEmptyEntries))
        {
            string part = rawPart.TrimStart('\r', '\n');
            if (part.StartsWith("--", StringComparison.Ordinal)) continue;
            int headerEnd = part.IndexOf("\r\n\r\n", StringComparison.Ordinal);
            if (headerEnd < 0) continue;
            string headers = part[..headerEnd];
            string body = part[(headerEnd + 4)..];
            if (body.EndsWith("\r\n", StringComparison.Ordinal)) body = body[..^2];
            Match nameMatch = Regex.Match(headers, "name=\\\"([^\\\"]+)\\\"", RegexOptions.IgnoreCase);
            if (!nameMatch.Success) continue;
            string fieldName = nameMatch.Groups[1].Value;
            Match fileMatch = Regex.Match(headers, "filename=\\\"([^\\\"]*)\\\"", RegexOptions.IgnoreCase);
            byte[] valueBytes = Encoding.Latin1.GetBytes(body);
            if (fileMatch.Success && fieldName == "image")
            {
                string ext = Path.GetExtension(fileMatch.Groups[1].Value).ToLowerInvariant();
                if (ext is not (".jpg" or ".jpeg" or ".png" or ".webp")) return Html(Layout("Неверный формат", "<p>Разрешены JPG, PNG и WEBP.</p>"), 400);
                imageBytes = valueBytes;
                extension = ext == ".jpeg" ? ".jpg" : ext;
            }
            else fields[fieldName] = Encoding.UTF8.GetString(valueBytes);
        }
        string name = fields.GetValueOrDefault("name", "").Trim();
        if (imageBytes == null || imageBytes.Length == 0 || name.Length is < 2 or > 80)
            return Html(Layout("Не удалось добавить карточку", "<p>Выберите изображение и укажите название.</p><a href='/Wiki/Admin#cards'>Назад</a>"), 400);

        string folder = Path.Combine(AppContext.BaseDirectory, "static", "YesDarkLord", "cards");
        Directory.CreateDirectory(folder);
        int nextNumber = Directory.GetFiles(folder, "card_*")
            .Select(file => int.TryParse(Regex.Match(Path.GetFileNameWithoutExtension(file), @"\d+").Value, out int n) ? n : 0)
            .DefaultIfEmpty(0).Max() + 1;
        string fileName = $"card_{nextNumber:000}{extension}";
        await File.WriteAllBytesAsync(Path.Combine(folder, fileName), imageBytes);
        await _repo.AddCard(new GameCard { Name = name, Type = "Карта", Description = "", ImagePath = "cards/" + fileName });
        return Html(Layout("Карточка добавлена", $"<section class='logout-card'><h1>Карточка добавлена</h1><p>Файл: {E(fileName)}</p><a class='button button-dark' href='/Wiki/Admin#cards'>Вернуться к управлению</a></section>"));
    }

    [Post]
    public async Task<IHttpResult> AddRule(string title, string category, string text)
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();
        if (title.Trim().Length is < 2 or > 100 || category.Trim().Length is < 2 or > 50 || text.Trim().Length is < 5 or > 1000)
            return Html(Layout("Ошибка", "<p>Проверьте данные правила.</p><a href='/Wiki/Admin#rules'>Назад</a>"), 400);
        await _repo.AddRule(new GameRule { Title = title.Trim(), Category = category.Trim(), Text = text.Trim() });
        return Saved("Правило добавлено", "rules");
    }

    [Post]
    public async Task<IHttpResult> EditRule(int id, string title, string category, string text)
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();
        if (id < 1 || title.Trim().Length is < 2 or > 100 || category.Trim().Length is < 2 or > 50 || text.Trim().Length is < 5 or > 1000)
            return Html(Layout("Ошибка", "<p>Проверьте данные правила.</p><a href='/Wiki/Admin#rules'>Назад</a>"), 400);
        await _repo.UpdateRule(id, new GameRule { Title = title.Trim(), Category = category.Trim(), Text = text.Trim() });
        return Saved("Правило обновлено", "rules");
    }

    [Post]
    public async Task<IHttpResult> DeleteRule(int id)
    {
        if (_repo == null) return DatabaseRequired();
        if (!await IsAdminAsync()) return AdminRequired();
        if (id > 0) await _repo.DeleteRule(id);
        return Saved("Правило удалено", "rules");
    }
}
