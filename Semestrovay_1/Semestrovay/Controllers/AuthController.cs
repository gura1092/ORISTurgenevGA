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
public sealed class AuthController : WikiControllerBase
{
    public AuthController(IOrmContext? orm) : base(orm) { }

    [Get]
    public IHttpResult LoginPage()
    {
        const string body = """
            <a class="back-link" href="/YesDarkLord/">← Вернуться на главную</a>
            <section class="auth-card"><div class="auth-emblem">☠</div><p class="eyebrow">ВОЗВРАЩЕНИЕ В ЦИТАДЕЛЬ</p><h1>Вход в аккаунт</h1>
              <p class="auth-description">Введите логин или электронную почту и пароль.</p>
              <form class="auth-form" method="post" action="/Wiki/UserLogin">
                <label for="identity">Логин или электронная почта</label><input id="identity" name="identity" required maxlength="254" autocomplete="username" placeholder="Ваш логин или почта">
                <label for="password">Пароль</label><input id="password" name="password" type="password" required minlength="8" autocomplete="current-password" placeholder="Ваш пароль">
                <button class="button button-dark auth-submit" type="submit">Войти <span>→</span></button>
              </form>
              <p class="auth-footnote">Ещё нет аккаунта? <a href="/Wiki/RegisterPage">Зарегистрироваться</a></p>
            </section>
            """;
        return Html(Layout("Вход", body, "auth-page", "auth-main"));
    }

    [Get]
    public IHttpResult RegisterPage()
    {
        const string body = """
            <a class="back-link" href="/YesDarkLord/">← Вернуться на главную</a>
            <section class="auth-card"><div class="auth-emblem">♟</div><p class="eyebrow">НОВЫЙ СЛУГА ЦИТАДЕЛИ</p><h1>Создание аккаунта</h1>
              <p class="auth-description">Заполните три поля, чтобы зарегистрироваться в вики.</p>
              <form class="auth-form" method="post" action="/Wiki/Register" id="register-form">
                <label for="login">Логин</label><input id="login" name="login" required minlength="3" maxlength="24" pattern="[A-Za-zА-Яа-яЁё0-9_-]{3,24}" autocomplete="username" placeholder="От 3 до 24 символов">
                <label for="email">Электронная почта</label><input id="email" name="email" type="email" required maxlength="254" autocomplete="email" placeholder="name@example.com">
                <label for="password">Пароль</label><input id="password" name="password" type="password" required minlength="8" maxlength="128" autocomplete="new-password" placeholder="Не менее 8 символов">
                <button class="button button-dark auth-submit" type="submit">Зарегистрироваться <span>→</span></button>
              </form>
              <p class="auth-footnote">Регистрируясь, вы получаете обычную роль пользователя. Права администратора нельзя выбрать при регистрации.</p>
              <p class="auth-footnote">Уже есть аккаунт? <a href="/Wiki/LoginPage">Войти</a></p>
            </section>
            """;
        return Html(Layout("Регистрация", body, "auth-page", "auth-main"));
    }

    [Get]
    public async Task<IHttpResult> SessionStatus()
    {
        var user = await CurrentUserAsync();
        return Html(user == null ? "anonymous" : "authenticated");
    }

    [Post]
    public async Task<IHttpResult> Register(string login, string email, string password)
    {
        if (_repo == null) return DatabaseRequired();
        login = login.Trim();
        email = email.Trim().ToLowerInvariant();
        if (!Regex.IsMatch(login, @"^[A-Za-zА-Яа-яЁё0-9_-]{3,24}$"))
            return Html(Layout("Проверьте регистрацию", "<section class='auth-card'><h1>Некорректный логин</h1><p>Используйте 3–24 буквы, цифры, дефис или подчёркивание.</p><a href='/Wiki/RegisterPage'>Вернуться</a></section>"), 400);
        if (password.Length < 8 || password.Length > 128)
            return Html(Layout("Проверьте регистрацию", "<section class='auth-card'><h1>Слишком короткий пароль</h1><p>Пароль должен содержать не менее 8 символов.</p><a href='/Wiki/RegisterPage'>Вернуться</a></section>"), 400);
        try { _ = new MailAddress(email); }
        catch { return Html(Layout("Проверьте регистрацию", "<section class='auth-card'><h1>Некорректная почта</h1><p>Укажите действительный адрес электронной почты.</p><a href='/Wiki/RegisterPage'>Вернуться</a></section>"), 400); }

        var users = await _repo.Users();
        if (users.Any(x => x.Login.Equals(login, StringComparison.OrdinalIgnoreCase)))
            return Html(Layout("Логин занят", "<section class='auth-card'><h1>Такой логин уже существует</h1><a href='/Wiki/RegisterPage'>Попробовать снова</a></section>"), 409);
        if (users.Any(x => x.Email.Equals(email, StringComparison.OrdinalIgnoreCase)))
            return Html(Layout("Почта занята", "<section class='auth-card'><h1>Эта почта уже зарегистрирована</h1><a href='/Wiki/LoginPage'>Войти в аккаунт</a></section>"), 409);

        var user = new User { Login = login, Email = email, PasswordHash = PasswordHasher.Hash(password), Role = "User", CreatedAt = DateTime.UtcNow };
        await _repo.AddUser(user);
        // Получаем назначенный PostgreSQL идентификатор для входа.
        var created = (await _repo.Users()).FirstOrDefault(x => x.Login.Equals(login, StringComparison.OrdinalIgnoreCase));
        if (created == null) return Html(Layout("Регистрация", "<section class='auth-card'><h1>Аккаунт создан</h1><a href='/Wiki/LoginPage'>Войти</a></section>"));
        SetUserCookie(created.Id);
        return Html(Layout("Регистрация завершена", $"<section class='logout-card'><div class='auth-emblem'>✓</div><h1>Добро пожаловать, {E(created.Login)}!</h1><p>Аккаунт успешно создан.</p><a class='button button-dark' href='/Wiki/Profile'>Открыть профиль</a></section>"));
    }

    [Post]
    public async Task<IHttpResult> UserLogin(string identity, string password)
    {
        if (_repo == null) return DatabaseRequired();
        var user = (await _repo.Users()).FirstOrDefault(x =>
            x.Login.Equals(identity.Trim(), StringComparison.OrdinalIgnoreCase) ||
            x.Email.Equals(identity.Trim(), StringComparison.OrdinalIgnoreCase));
        if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
            return Html(Layout("Ошибка входа", "<section class='auth-card'><h1>Неверный логин, почта или пароль</h1><a href='/Wiki/LoginPage'>Попробовать снова</a></section>"), 401);
        SetUserCookie(user.Id);
        string destination = user.Role == "Admin" ? "/Wiki/Admin" : "/Wiki/Profile";
        return Html(Layout("Вход выполнен", $"<section class='logout-card'><div class='auth-emblem'>✓</div><h1>Добро пожаловать, {E(user.Login)}!</h1><p>Вы успешно вошли в аккаунт.</p><a class='button button-dark' href='{destination}'>Продолжить</a></section>"));
    }

    [Get]
    public IHttpResult Logout()
    {
        ClearUserCookie();
        return Html(Layout("Выход выполнен", "<section class='logout-card'><div class='auth-emblem'>✓</div><h1>Вы вышли из аккаунта</h1><p>До новых встреч в цитадели!</p><div class='error-actions'><a class='button button-dark' href='/YesDarkLord/'>На главную</a><a class='button button-outline-dark' href='/Wiki/LoginPage'>Войти снова</a></div></section>"));
    }
}
