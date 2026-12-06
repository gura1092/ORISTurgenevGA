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
public sealed class ProfileController : WikiControllerBase
{
    public ProfileController(IOrmContext? orm) : base(orm) { }

    [Get]
    public async Task<IHttpResult> Profile()
    {
        if (_repo == null) return DatabaseRequired();
        var user = await CurrentUserAsync();
        if (user == null) return Html(Layout("Профиль", "<section class='auth-card'><h1>Войдите в аккаунт</h1><a class='button button-dark' href='/Wiki/LoginPage'>Войти</a></section>"));
        int favoriteCount = (await _repo.Favorites()).Count(x => x.UserId == user.Id);
        string adminLink = user.Role == "Admin" ? "<a class='button button-dark' href='/Wiki/Admin'>Административная панель</a>" : "";
        string body = $"""
            <section class="auth-card profile-card"><div class="auth-emblem">♟</div><p class="eyebrow">ЛИЧНЫЙ КАБИНЕТ</p><h1>{E(user.Login)}</h1>
              <p><strong>Электронная почта:</strong> {E(user.Email)}</p><p><strong>Роль:</strong> {(user.Role == "Admin" ? "Администратор" : "Пользователь")}</p>
              <p><strong>Дата регистрации:</strong> {user.CreatedAt:dd.MM.yyyy}</p><p><strong>Карточек в избранном:</strong> {favoriteCount}</p>
              <div class="error-actions"><a class="button button-dark" href="/Wiki/Favorites">Моё избранное</a>{adminLink}<a class="button button-outline-dark" href="/Wiki/Logout">Выйти</a></div>
            </section>
            """;
        return Html(Layout("Личный кабинет", body));
    }
}
